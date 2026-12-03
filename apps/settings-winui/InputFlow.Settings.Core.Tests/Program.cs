using System.Text.Json;
using InputFlow.Protocol;
using InputFlow.Settings.Core;

string root = FindRepositoryRoot(AppContext.BaseDirectory);
int passed = 0;

Run("v1/v2/v3/v4 configuration contract", () =>
{
    ConfigDocument v1 = ParseFixture(root, "v1-valid.json");
    ConfigDocument v2 = ParseFixture(root, "v2-valid.json");
    ConfigDocument v3 = ParseFixture(root, "v3-valid.json");
    ConfigDocument v4 = ParseFixture(root, "v4-valid.json");
    Assert(v1.SchemaVersion == 4 && v1.Rules.All(rule => rule.Enabled), "v1 did not migrate enabled=true");
    Assert(v2.SchemaVersion == 4 && v2.Rules.All(rule => rule.Enabled), "v2 did not migrate enabled=true");
    Assert(v3.SchemaVersion == 4 && v3.Rules.All(rule => rule.Enabled), "v3 did not migrate to v4");
    Assert(ConfigCodec.DeepEquals(v2, v3), "v2 migration differs from the v3 golden document");
    ConfigDocument roundTrip = Parse(ConfigCodec.ToJsonElement(v4));
    Assert(ConfigCodec.DeepEquals(roundTrip, v4), "v4 typed round-trip changed the document");
    Assert(v4.Rules.All(rule => rule.Trigger is MouseDirectionTrigger), "v4 direction triggers were not typed");
});

Run("future configuration schema is rejected", () =>
{
    using JsonDocument source = JsonDocument.Parse(File.ReadAllBytes(
        Path.Combine(root, "fixtures", "config", "v4-valid.json")));
    var future = new Dictionary<string, JsonElement>();
    foreach (JsonProperty property in source.RootElement.EnumerateObject())
    {
        future[property.Name] = property.Value.Clone();
    }
    future["schema_version"] = JsonSerializer.SerializeToElement(ConfigDocument.CurrentSchemaVersion + 1);
    using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(future));

    bool rejected = false;
    try
    {
        _ = Parse(document.RootElement);
    }
    catch (FormatException error) when (error.Message.Contains("Unsupported schema_version", StringComparison.Ordinal))
    {
        rejected = true;
    }
    Assert(rejected, "a future schema was accepted by the Settings codec");
});

Run("v5 touchpad survives hidden rule edits and v4 stays compatible", () =>
{
    ConfigDocument v4 = ParseFixture(root, "v4-valid.json");
    Assert(!ConfigCodec.ToJsonElement(v4).TryGetProperty("touchpad", out _), "v4 payload cannot include touchpad fields");
    var session = new DraftSession();
    var enabled = new TouchpadDocument { ExperimentalEnabled = true, ClickEnabled = true, MovementMillimeters = 2.375 };
    session.Load(v4 with { SchemaVersion = ConfigDocument.CurrentSchemaVersion, Touchpad = enabled });
    session.SetTouchpad(enabled with { ExperimentalEnabled = false });
    session.SetRuleEnabled(v4.Rules[0].Id, !v4.Rules[0].Enabled);
    ConfigDocument saved = Parse(ConfigCodec.ToJsonElement(session.Draft));
    Assert(saved.Touchpad == enabled with { ExperimentalEnabled = false }, "hidden Touch Click fields were lost");
    session.AcceptSaved(saved);
    session.SetTouchpad(saved.Touchpad with { ExperimentalEnabled = true });
    Assert(session.Draft.Touchpad == enabled, "reopening experiment did not restore Touch Click");
});

Run("v6 double tap and presentation drafts survive closing the experiment", () =>
{
    ConfigDocument legacy = ParseFixture(root, "v4-valid.json");
    Assert(!ConfigCodec.ToJsonElement(legacy with { SchemaVersion = 5 }).TryGetProperty("presentation", out _), "v5 must remain writable by its Agent");
    var session = new DraftSession();
    session.Load(legacy with { SchemaVersion = ConfigDocument.CurrentSchemaVersion });
    var presentation = PresentationDocument.CreateDefault();
    session.SetPresentation(presentation with { Enabled = true, Absolute = true });
    session.SetTouchpad(session.Draft.Touchpad with { ExperimentalEnabled = false });
    RuleDocument oldRule = session.Draft.Rules[0];
    session.UpsertRule(oldRule with { Trigger = new DoubleTapTrigger(KeyIdentity.Physical(30, false)) }, oldRule.Id);
    ConfigDocument saved = Parse(ConfigCodec.ToJsonElement(session.Draft));
    Assert(saved.Rules[0].Trigger is DoubleTapTrigger tap && tap.Key.ScanCode == 30, "physical double tap did not round trip");
    Assert(saved.Presentation.Enabled && saved.Presentation.Absolute, "hidden presentation config was lost");
    Assert(saved.Presentation.Presets.Select(preset => preset.Id).SequenceEqual(presentation.Presets.Select(preset => preset.Id)), "preset IDs or order changed");
});

Run("draft never mutates formal snapshot", () =>
{
    ConfigDocument formal = ParseFixture(root, "v3-valid.json");
    var session = new DraftSession();
    session.Load(formal);
    ConfigDocument draft = session.Draft;
    draft.Rules[0] = draft.Rules[0] with { Enabled = false };
    session.ReplaceDraft(draft);
    Assert(session.IsDirty, "draft change was not marked dirty");
    Assert(session.FormalSnapshot.Rules[0].Enabled, "formal snapshot was mutated through the draft");
});

Run("v8 diagonal panel and shared concave geometry round-trip", () =>
{
    ConfigDocument config = ParseFixture(root, "v8-panel-diagonal.json");
    VirtualPanelDocument panel = config.Numpad.Panel!;
    Assert(config.SchemaVersion == 8 && panel.DefaultLayout == "diagonal", "default layout is missing");
    PanelGeometry geometry = panel.Layouts.Single().Geometry;
    var surface = new PanelSurface(geometry);
    Assert(surface.Hit(new(.25, .75)).RegionId == "lower" && surface.Hit(new(.75, .25)).RegionId == "upper",
        "diagonal regions disagree with the Agent fixture");
    Assert(surface.Hit(new(.5, .5)).Gap, "diagonal gap is missing");
    var edge = surface.Seams.Single();
    PanelGeometry moved = PanelGeometryEditor.MoveEdge(geometry, edge, new(.22, -.22)).Geometry!;
    Assert(new PanelSurface(moved).Hit(new(.65, .35)).RegionId == "lower", "dragging diagonal did not move old B point into A");
    Assert(moved.Regions[0].Action is PanelKeys keys && keys.Keys.Single().LogicalKey == "A", "action changed while moving edge");
    ConfigDocument readback = ConfigCodec.Parse(ConfigCodec.ToJsonElement(config));
    Assert(ConfigCodec.DeepEquals(config, readback), "panel wire shape changed");
    ConfigDocument empty = config with { Numpad = config.Numpad with { Panel = panel.Remove("diagonal") } };
    ConfigDocument emptyReadback = ConfigCodec.Parse(ConfigCodec.ToJsonElement(empty));
    Assert(emptyReadback.Numpad.Panel is { DefaultLayout: null, Layouts.Count: 0 }, "an empty panel must stay empty");
    using JsonDocument shared = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "fixtures", "config", "panel-geometry.json")));
    PanelGeometry concave = VirtualPanelDocument.ParseGeometry(shared.RootElement, action => new PanelDigit(action.GetInt32()));
    Assert(PanelGeometryEditor.Validate(concave) is null, "shared concave geometry is invalid");
    var lShape = new PanelSurface(concave);
    Assert(lShape.Hit(new(.25, .5)).RegionId == "left" && lShape.Hit(new(.8, .1)).RegionId is null
        && lShape.Hit(new(.5, .25)).Gap && lShape.Hit(new(1, 1)).RegionId == "left", "shared geometry mismatch");
    PanelSeam bottom = lShape.Seams.Single(seam => seam.Edge.Start.Y == .5 && seam.Edge.End.Y == .5);
    PanelGeometry concaveMove = PanelGeometryEditor.MoveEdge(concave, bottom, new(0, .06)).Geometry!;
    Assert(new PanelSurface(concaveMove).Hit(new(.7, .53)).RegionId == "triangle"
        && new PanelSurface(concaveMove).Hit(new(.3, .53)).RegionId == "left", "moving an L-shaped edge moved the other branch");
});

Run("panel draw, swap, fill, move, merge and history preserve outlines and actions", () =>
{
    static PanelRegion Region(string id, PanelAction? action, IReadOnlyList<PanelPoint> face) =>
        new(id, id, action, [face]);
    PanelRegion a = Region("a", new PanelDigit(1), PanelGeometryEditor.Rectangle(.05, .05, .2, .2));
    PanelRegion b = Region("b", new PanelDigit(2), [new(.5, .1), new(.9, .1), new(.7, .45)]);
    PanelRegion empty = Region("empty", null, PanelGeometryEditor.Rectangle(.45, .55, .85, .9));
    PanelGeometry baseGeometry = new(new(.005, .005), [a, b, empty]);
    var surface = new PanelSurface(baseGeometry);
    var history = new PanelHistory(baseGeometry);
    PanelEdit swapped = PanelGeometryEditor.MoveRegion(baseGeometry, surface, "a", new(.1, .1), new(.7, .2), "Blank");
    history.Commit(swapped);
    Assert(history.Current.Regions[0].Action is PanelDigit { Digit: 2 } && history.Current.Regions[1].Action is PanelDigit { Digit: 1 }
        && ReferenceEquals(history.Current.Regions[1].Faces, b.Faces), "swap must adapt content to target outline");
    history.Undo();
    history.Commit(PanelGeometryEditor.MoveRegion(baseGeometry, surface, "a", new(.1, .1), new(1.1, .5), "Blank"));
    Assert(history.CanRedo && !history.IsDirty, "cancelled movement cleared redo or changed geometry");
    history.Redo();
    history.Undo();
    history.Commit(PanelGeometryEditor.MoveRegion(baseGeometry, surface, "a", new(.1, .1), new(.6, .7), "Blank"));
    Assert(!history.CanRedo && history.Current.Regions[0].Action is null &&
        history.Current.Regions[2].Action is PanelDigit { Digit: 1 }, "fill must clear the source content");
    var exactRestore = new PanelHistory(baseGeometry);
    exactRestore.Commit(PanelGeometryEditor.Replace(baseGeometry, a with { Name = "Changed" }));
    exactRestore.Commit(PanelGeometryEditor.Replace(exactRestore.Current, a));
    Assert(!exactRestore.IsDirty && exactRestore.CanUndo, "manually restoring identical content should allow closing without a prompt");
    history.Undo();
    PanelGeometry moved = PanelGeometryEditor.MoveRegion(baseGeometry, surface, "a", new(.1, .1), new(.3, .3), "Blank").Geometry!;
    Assert(new PanelSurface(moved).Hit(new(.3, .3)).RegionId == "a" && new PanelSurface(moved).Hit(new(.1, .1)).RegionId is null,
        "free movement did not leave background");
    Assert(PanelGeometryEditor.MoveRegion(baseGeometry, surface, "a", new(.1, .1), new(.99, .5), "Blank").Error is not null,
        "out-of-bounds drop must be rejected");
    PanelGeometry board = new(new(.005, .005), []);
    PanelGeometry split = PanelGeometryEditor.CutLine(board, new(new(0, 0), new(1, 1)), null, "Blank").Geometry!;
    Assert(split.Regions.Count == 2 && new PanelSurface(split).Seams.Count == 1, "empty board did not cut into two triangles");
    PanelGeometry joined = PanelGeometryEditor.Merge(split, split.Regions.Select(region => region.Id).ToHashSet(), split.Regions[0].Id).Geometry!;
    Assert(new PanelSurface(joined).Seams.Count == 0 && PanelGeometryEditor.Outline(joined.Regions[0]).Count() == 4, "merged seam is still visible");
    PanelGeometry cut = PanelGeometryEditor.CutRectangle(joined, new(.3, .3), new(.6, .6), joined.Regions[0].Id, "Blank").Geometry!;
    Assert(cut.Regions.Count == 2 && PanelGeometryEditor.Validate(cut) is null, "rectangle cut failed to preserve the surrounding region");
});

Run("each free rectangle edge moves on one axis and keeps the opposite edge and binding", () =>
{
    var region = new PanelRegion("a", "A", new PanelKeys([KeyIdentity.Logical("A")]),
        [PanelGeometryEditor.Rectangle(.20, .25, .45, .65)]);
    var geometry = new PanelGeometry(new(.005, .005), [region]);
    var surface = new PanelSurface(geometry);
    Assert(surface.FindEdge(new(.32, .45)) is null, "dragging from the interior must still move the region");
    var cases = new (PanelPoint Midpoint, PanelPoint Target, bool Vertical, IReadOnlyList<PanelPoint> Expected)[]
    {
        (new(.45, .45), new(.60, .51), true, PanelGeometryEditor.Rectangle(.20, .25, .60, .65)),
        (new(.20, .45), new(.10, .51), true, PanelGeometryEditor.Rectangle(.10, .25, .45, .65)),
        (new(.32, .25), new(.39, .15), false, PanelGeometryEditor.Rectangle(.20, .15, .45, .65)),
        (new(.32, .65), new(.39, .80), false, PanelGeometryEditor.Rectangle(.20, .25, .45, .80)),
    };
    foreach (var test in cases)
    {
        var handle = surface.FindEdge(test.Midpoint) as PanelRectangleEdge;
        Assert(handle?.RegionId == region.Id && handle.IsVertical == test.Vertical, $"wrong resize handle at {test.Midpoint}");
        PanelEdit edit = PanelGeometryEditor.ResizeRectangle(geometry, handle!, test.Target - test.Midpoint);
        Assert(edit.Geometry is not null, edit.Error ?? "no resized rectangle");
        PanelRegion result = edit.Geometry!.Regions.Single();
        Assert(result.Id == region.Id && result.Name == region.Name && PanelGeometryEditor.ActionsEqual(result.Action, region.Action),
            "resizing must preserve identity and content");
        Assert(result.Faces.Single().Zip(test.Expected).All(pair => new PanelEdge(pair.First, pair.Second).Length < 1e-9),
            $"the wrong vertices moved at {test.Midpoint}");
    }

    var right = (PanelRectangleEdge)surface.FindEdge(new(.45, .45))!;
    var history = new PanelHistory(geometry);
    var newlyCovered = new PanelPoint(.52, .45);
    Assert(surface.Hit(newlyCovered) == default, "sample starts in the background");
    history.Commit(PanelGeometryEditor.ResizeRectangle(geometry, right, new(.60 - .45, 0)));
    Assert(new PanelSurface(history.Current).Hit(newlyCovered).RegionId == "a", "right resize did not cover sample");
    history.Undo();
    Assert(!history.CanUndo && history.CanRedo && new PanelSurface(history.Current).Hit(newlyCovered) == default,
        "one undo must restore the original outline and hit");
    history.Redo();
    Assert(new PanelSurface(history.Current).Hit(newlyCovered).RegionId == "a", "redo must restore the new hit");
});

Run("invalid rectangle resize keeps geometry and history, and seams keep their shared handle", () =>
{
    var a = new PanelRegion("a", "A", new PanelDigit(1), [PanelGeometryEditor.Rectangle(.20, .25, .45, .65)]);
    var b = new PanelRegion("b", "B", new PanelDigit(2), [PanelGeometryEditor.Rectangle(.60, .25, .80, .65)]);
    var geometry = new PanelGeometry(new(.005, .005), [a, b]);
    var right = (PanelRectangleEdge)new PanelSurface(geometry).FindEdge(new(.45, .45))!;
    var history = new PanelHistory(geometry);
    history.Commit(PanelGeometryEditor.ResizeRectangle(geometry, right, new(.10, 0)));
    history.Undo();
    foreach (double offset in new[] { 1d, -.30, -.25, .20 })
    {
        PanelEdit invalid = PanelGeometryEditor.ResizeRectangle(geometry, right, new(offset, 0));
        Assert(!invalid.Changed && invalid.Error is not null, $"invalid resize accepted for offset {offset}");
        history.Commit(invalid);
        Assert(!history.CanUndo && history.CanRedo && !history.IsDirty, "an invalid drag changed the history");
    }
    history.Commit(PanelGeometryEditor.ResizeRectangle(geometry, right, new(0, .2)));
    Assert(!history.CanUndo && history.CanRedo && !history.IsDirty, "moving parallel to the edge must do nothing");

    var touching = geometry with { Regions = [a, b with { Faces = [PanelGeometryEditor.Rectangle(.45, .35, .80, .55)] }] };
    var touchingSurface = new PanelSurface(touching);
    Assert(touchingSurface.FindEdge(new(.45, .45)) is PanelSeam, "a shared edge must keep the existing seam handle");
    Assert(touchingSurface.FindEdge(new(.45, .30)) is null, "a partly shared side cannot resize as a free side");
    Assert(touchingSurface.FindEdge(new(.20, .45)) is PanelRectangleEdge, "a separate background-facing side should resize");
});

Run("numpad v7 edits survive hiding and v6 keeps its wire shape", () =>
{
    ConfigDocument legacy = ParseFixture(root, "v4-valid.json") with { SchemaVersion = 6 };
    var session = new DraftSession();
    session.Load(legacy);
    session.SetNumpad(NumpadDocument.CreateDefault() with { Enabled = true });
    Assert(!session.IsDirty && !ConfigCodec.ToJsonElement(session.Draft).TryGetProperty("numpad", out _),
        "Settings must not send a v7 field to a v6 Agent");
    var configured = NumpadDocument.CreateDefault() with
    {
        Enabled = true,
        Start = new DoubleTapTrigger(KeyIdentity.Physical(67, false)),
        Guide = NumpadGuide.Always,
    };
    session.Load(legacy with { SchemaVersion = 7, Touchpad = new TouchpadDocument { ExperimentalEnabled = true } });
    session.SetNumpad(configured);
    session.SetTouchpad(session.Draft.Touchpad with { ExperimentalEnabled = false });
    session.SetRuleEnabled(legacy.Rules[0].Id, false);
    var readback = Parse(ConfigCodec.ToJsonElement(session.Draft));
    Assert(readback.Numpad == configured, "hidden numpad configuration was lost");
    Assert(readback.EnabledRuleCount == legacy.EnabledRuleCount - 1, "numpad bindings changed ordinary rule count");
    Assert(!session.FormalSnapshot.Numpad.Enabled, "editing the numpad mutated the formal snapshot");
});

await RunAsync("save validates, applies, and reads back", async () =>
{
    ConfigDocument baseline = ParseFixture(root, "v3-valid.json");
    ConfigDocument draft = baseline.DeepCopy();
    draft.Rules[0] = draft.Rules[0] with { Enabled = false };
    var gateway = new FakeGateway(baseline);
    var service = new ConfigSaveService(gateway);
    SaveResult result = await service.SaveAsync(draft, baseline);
    Assert(result.Kind == SaveResultKind.Applied, result.Message);
    Assert(gateway.ValidateCalls == 1 && gateway.ApplyCalls == 1, "save did not call validate/apply exactly once");
    Assert(result.ConfirmedFormal?.EnabledRuleCount == 0, "disabled rule was counted as enabled");
});

Run("ordinary rule control confirms the same config and tray revision independently of pause", () =>
{
    ConfigDocument formal = ParseFixture(root, "v3-valid.json") with { SchemaVersion = 9, Revision = 31 };
    foreach (bool enabled in new[] { false, true })
    foreach (bool touchpad in new[] { false, true })
    foreach (bool paused in new[] { false, true })
    {
        ConfigDocument config = formal with { InputRulesEnabled = enabled };
        AgentStatus status = ReadyStatus("settled", config.EnabledRuleCount) with
        {
            Suspended = paused,
            Tray = new AgentTrayStatus(31, enabled, touchpad, paused, "ready"),
        };
        Assert(status.ConfirmedInputRulesEnabled(config) == enabled, "global pause or touchpad changed rule preference");
        Assert(status.ConfirmedInputRulesEnabled(config with { Revision = 30 }) is null, "stale revision guessed a preference");
        Assert(status.ConfirmedInputRulesEnabled(config with { InputRulesEnabled = !enabled }) is null, "inconsistent snapshots were accepted");
        Assert(status.ConfirmedInputRulesEnabled(config with { SchemaVersion = 8 }) is null, "old schema accepted the new control");
    }
});

await RunAsync("immediate rule switch saves only the confirmed preference and preserves local edits", async () =>
{
    ConfigDocument formal = ParseFixture(root, "v3-valid.json") with { SchemaVersion = 9, Revision = 31 };
    var draft = new DraftSession();
    draft.Load(formal);
    draft.SetRuleEnabled(formal.Rules[0].Id, false);
    draft.SetTouchpad(draft.Draft.Touchpad with { ExperimentalEnabled = true });
    var gateway = new FakeGateway(formal) { Status = ReadyStatus("settled", formal.EnabledRuleCount) with { Suspended = true } };
    SaveResult result = await new ConfigSaveService(gateway).SetInputRulesEnabledAsync(formal, false);
    Assert(result.IsApplied && gateway.LastExpectedRevision == 31, "rule preference was not confirmed with its revision");
    Assert(ConfigCodec.DeepEquals(gateway.Formal, formal with { InputRulesEnabled = false }), "unrelated edits were written");
    Assert(gateway.Status.Suspended, "rule operation resumed the Agent");
    Assert(draft.TryRebaseInputRulesPreference(gateway.Formal), "the single confirmed field did not rebase");
    Assert(!draft.Draft.InputRulesEnabled && !draft.Draft.Rules[0].Enabled && draft.Draft.Touchpad.ExperimentalEnabled && draft.IsDirty,
        "the draft lost its unrelated edits");
    ConfigDocument external = gateway.Formal with { InputRulesEnabled = true, Touchpad = draft.Draft.Touchpad };
    Assert(!draft.TryRebaseInputRulesPreference(external), "a concurrent unrelated change must remain visible as a conflict");
});

await RunAsync("immediate rule switch never overwrites a later revision or retries a timed-out apply", async () =>
{
    ConfigDocument formal = ParseFixture(root, "v3-valid.json") with { SchemaVersion = 9, Revision = 31 };
    var gateway = new FakeGateway(formal);
    var service = new ConfigSaveService(gateway);
    gateway.BeforeValidate = _ =>
    {
        gateway.Formal = formal with { Revision = 32 };
        return Task.CompletedTask;
    };
    SaveResult change = await service.SetInputRulesEnabledAsync(formal, false);
    Assert(change.Kind == SaveResultKind.ExternalChangeDetected && gateway.ApplyCalls == 0,
        "same contents at another revision were accepted at validation");

    gateway.BeforeValidate = null;
    gateway.ApplyException = new TimeoutException("injected timeout");
    gateway.ReconnectAction = fake =>
    {
        fake.Formal = formal with { Revision = 33, InputRulesEnabled = false };
        fake.Status = ReadyStatus("applied_after_timeout", 0) with { Tray = new(33, false, false, false, "ready") };
    };
    SaveResult timeout = await service.SetInputRulesEnabledAsync(gateway.Formal, false);
    Assert(timeout.IsApplied && gateway.ApplyCalls == 1 && gateway.ReconnectCalls == 1,
        "timed-out rule switch was not reconciled exactly once");
});

await RunAsync("canvas draft survives an in-flight successful formal save", () => CanvasSaveRaceAsync(true));
await RunAsync("canvas draft survives an in-flight failed formal save", () => CanvasSaveRaceAsync(false));
Run("multi-canvas close validates every draft before merging any", () =>
{
    ConfigDocument baseline = ParseFixture(root, "v8-panel-diagonal.json");
    VirtualPanelDocument panel = baseline.Numpad.Panel!;
    PanelLayout first = panel.Layouts.Single();
    PanelLayout second = first.Copy("Second layout");
    var draft = new DraftSession();
    draft.Load(baseline with { Numpad = baseline.Numpad with { Panel = panel.Add(second) } });
    PanelGeometry firstEdit = first.Geometry with { Gap = new(.012, .012) };
    PanelGeometry secondEdit = second.Geometry with { Gap = new(.02, .02) };
    Assert(draft.TryBeginOperation() && !draft.TryBeginOperation(), "closing must reserve the shared workspace");
    string? error = draft.SavePanelCanvases([new(first, firstEdit), new(second with { Id = "missing" }, secondEdit)],
        isBusy: false, out string? failedLayout);
    Assert(error == "Panel_LayoutRemoved" && failedLayout == "missing" && !draft.IsDirty,
        "a failed second canvas must leave the first write uncommitted");
    error = draft.SavePanelCanvases([new(first, firstEdit), new(second, secondEdit)], isBusy: false, out failedLayout);
    draft.EndOperation();
    Assert(error is null && failedLayout is null && draft.IsDirty, "retrying must merge both edits");
    VirtualPanelDocument merged = draft.Draft.Numpad.Panel!;
    Assert(PanelGeometryEditor.ContentEquals(merged.Layouts[0].Geometry, firstEdit) &&
        PanelGeometryEditor.ContentEquals(merged.Layouts[1].Geometry, secondEdit),
        "both geometry changes must be available in the shared draft after closing");
    Assert(!draft.OperationInProgress, "the next window must be able to apply the merged draft");
});

await RunAsync("external change requires an explicit overwrite decision", async () =>
{
    ConfigDocument baseline = ParseFixture(root, "v3-valid.json");
    ConfigDocument external = baseline.DeepCopy();
    external.Rules[0] = external.Rules[0] with { Id = "changed-elsewhere" };
    var gateway = new FakeGateway(external);
    var service = new ConfigSaveService(gateway);
    SaveResult result = await service.SaveAsync(baseline, baseline);
    Assert(result.Kind == SaveResultKind.ExternalChangeDetected, "external edit was not detected");
    Assert(result.ConfirmedFormal is { } read && ConfigCodec.DeepEquals(read, external),
        "a confirmation must refer to the external document actually read");
    Assert(gateway.ApplyCalls == 0, "external edit detection still mutated the agent");
});

await RunAsync("overwrite confirmation protects a further change during validation", async () =>
{
    ConfigDocument baseline = ParseFixture(root, "v8-panel-diagonal.json");
    ConfigDocument draft = baseline with { Touchpad = baseline.Touchpad with { ShortMilliseconds = 210 } };
    ConfigDocument shown = baseline with { Touchpad = baseline.Touchpad with { ShortMilliseconds = 220 } };
    ConfigDocument newer = baseline with { Touchpad = baseline.Touchpad with { ShortMilliseconds = 230 } };
    var gateway = new FakeGateway(shown);
    var save = new ConfigSaveService(gateway);
    SaveResult initial = await save.SaveAsync(draft, baseline);
    Assert(initial.Kind == SaveResultKind.ExternalChangeDetected && initial.ConfirmedFormal is not null,
        "the first conflict did not return the displayed configuration");

    gateway.BeforeValidate = _ =>
    {
        gateway.Formal = newer;
        return Task.CompletedTask;
    };
    SaveResult conflict = await save.SaveAsync(draft, initial.ConfirmedFormal!);
    Assert(conflict.Kind == SaveResultKind.ExternalChangeDetected && gateway.ApplyCalls == 0 &&
        ConfigCodec.DeepEquals(gateway.Formal, newer) && ConfigCodec.DeepEquals(conflict.FrozenDraft, draft),
        "a later change must keep both the newer formal configuration and the pending draft");

    gateway.BeforeValidate = null;
    SaveResult confirmed = await save.SaveAsync(draft, conflict.ConfirmedFormal!);
    Assert(confirmed.IsApplied && gateway.ApplyCalls == 1 && ConfigCodec.DeepEquals(gateway.Formal, draft),
        "a new confirmation must still be able to save the draft exactly once");
});

await RunAsync("validation failure preserves the draft and skips apply", async () =>
{
    ConfigDocument baseline = ParseFixture(root, "v3-valid.json");
    var gateway = new FakeGateway(baseline)
    {
        ValidationResponse = Json(new { valid = false, rule_count = 0, errors = new[] { "rules[0]: conflict" } }),
    };
    var service = new ConfigSaveService(gateway);
    SaveResult result = await service.SaveAsync(baseline, baseline);
    Assert(result.Kind == SaveResultKind.ValidationFailed, "validation error was not surfaced");
    Assert(result.ValidationErrors.Single().Contains("conflict", StringComparison.Ordinal), "validation details missing");
    Assert(gateway.ApplyCalls == 0, "invalid draft was applied");
});

await RunAsync("request timeout reconciles without retrying mutation", async () =>
{
    ConfigDocument baseline = ParseFixture(root, "v3-valid.json");
    ConfigDocument draft = baseline.DeepCopy();
    draft.Rules[0] = draft.Rules[0] with { Enabled = false };
    var gateway = new FakeGateway(baseline)
    {
        ApplyException = new TimeoutException("injected timeout"),
        ReconnectAction = fake =>
        {
            fake.Formal = draft.DeepCopy();
            fake.Status = ReadyStatus("applied_after_timeout", draft.EnabledRuleCount);
        },
    };
    var service = new ConfigSaveService(gateway);
    SaveResult result = await service.SaveAsync(draft, baseline);
    Assert(result.Kind == SaveResultKind.Applied, result.Message);
    Assert(gateway.ApplyCalls == 1, "timed-out mutation was retried");
    Assert(gateway.ReconnectCalls == 1, "timeout did not reconnect for reconciliation");
});

await RunAsync("runtime outcome unknown reports rollback and recovery distinctly", async () =>
{
    ConfigDocument baseline = ParseFixture(root, "v3-valid.json");
    var rollbackGateway = new FakeGateway(baseline)
    {
        ApplyResponse = Apply("runtime_outcome_unknown", recoveryRequired: true),
        Status = ReadyStatus("rolled_back_after_timeout", baseline.EnabledRuleCount),
    };
    SaveResult rolledBack = await new ConfigSaveService(rollbackGateway)
        .SaveAsync(baseline, baseline);
    Assert(rolledBack.Kind == SaveResultKind.RolledBackAfterTimeout, "rollback was not distinguished");

    var recoveryGateway = new FakeGateway(baseline)
    {
        ApplyResponse = Apply("runtime_outcome_unknown", recoveryRequired: true),
        Status = ReadyStatus("recovery_required", baseline.EnabledRuleCount),
    };
    SaveResult recovery = await new ConfigSaveService(recoveryGateway)
        .SaveAsync(baseline, baseline);
    Assert(recovery.Kind == SaveResultKind.RecoveryRequired, "recovery-required state was not distinguished");
});

Run("capture tracker buffers early completion and rejects stale sessions", () =>
{
    var tracker = new CaptureSessionTracker();
    tracker.Begin();
    var early = new CaptureTerminal(4, CaptureTerminalKind.Captured, new CapturedKey("A", 30, false), "ok");
    Assert(!tracker.Observe(early), "completion before begin response was published early");
    Assert(tracker.CompleteBegin(4) == early, "early completion was not delivered after session id arrived");

    tracker.Begin();
    Assert(tracker.CompleteBegin(5) is null, "unexpected buffered completion");
    Assert(tracker.InvalidateForCancel(5), "active capture did not cancel");
    Assert(!tracker.Observe(early with { SessionId = 5 }), "cancelled session result was accepted");
    tracker.Begin();
    tracker.CompleteBegin(6);
    Assert(!tracker.Observe(early with { SessionId = 5 }), "old session overwrote the new capture");
    Assert(tracker.ActiveSession == 6, "old event cleared the active session");
    Assert(tracker.Observe(early with { SessionId = 6 }), "current session result was rejected");

    tracker.Begin();
    Assert(tracker.EventStreamLost("lost") is null, "pending begin had a publishable session id");
    CaptureTerminal? invalidated = tracker.CompleteBegin(7);
    Assert(invalidated?.Kind == CaptureTerminalKind.EventStreamLost, "event loss during begin reactivated capture");
    Assert(tracker.ActiveSession is null, "invalidated begin became active");
});

Run("capture UI intent locks pending begin and carries cancellation to the session id", () =>
{
    var intent = new CaptureUiIntentTracker();
    string? target = null;
    bool StartField(string field)
    {
        if (!intent.TryBegin()) return false;
        target = field;
        return true;
    }

    Assert(StartField("first"), "first field did not acquire the capture-start lock");
    Assert(!StartField("second"), "a second field acquired the lock while begin was pending");
    Assert(target == "first", "a rejected second start replaced the first target field");
    Assert(intent.RequestCancel() is null, "pending begin exposed a session id too early");
    Assert(intent.State == CaptureUiIntentState.CancelPending, "cancel intent was not retained during begin");
    Assert(!intent.TryBegin(), "cancel-pending begin allowed another field to start");

    CaptureBeginDisposition disposition = intent.CompleteBegin(41);
    Assert(disposition == CaptureBeginDisposition.CancelImmediately, "session id did not carry the pending cancel");
    Assert(intent.State == CaptureUiIntentState.Cancelling, "known session did not enter cancelling state");
    Assert(!intent.TryAcceptTerminal(41), "terminal event raced past the user's cancel intent");
    intent.CompleteCancellation(41);
    Assert(!intent.IsInProgress && intent.TryBegin(), "capture lock was not released after cancellation");
});

Run("rule enablement binding ignores initialization and isolates user changes", () =>
{
    var writes = new List<(string Id, bool Enabled)>();
    var first = new RuleEnablementBinding("first", true, (id, enabled) => writes.Add((id, enabled)));
    var second = new RuleEnablementBinding("second", true, (id, enabled) => writes.Add((id, enabled)));

    Assert(first.Enabled && second.Enabled, "initial enabled values were not preserved");
    first.Enabled = true;
    second.Enabled = true;
    Assert(writes.Count == 0, "binding initialization wrote enabled values back to the draft");

    second.Enabled = false;
    Assert(writes.SequenceEqual(new[] { ("second", false) }), "one user change affected the wrong rule or wrote more than once");
    Assert(first.Enabled && !second.Enabled, "one row's change leaked into another row");
});

Run("event id gaps require an authority resync", () =>
{
    var tracker = new EventSequenceTracker();
    Assert(!tracker.Observe(1), "first event was incorrectly a gap");
    Assert(!tracker.Observe(2), "contiguous event was incorrectly a gap");
    Assert(tracker.Observe(5), "dropped events were not detected");
    tracker.Reset();
    Assert(!tracker.Observe(20), "new subscription inherited the previous sequence");
});

Run("UI language preference defaults safely and persists supported values", () =>
{
    string testDirectory = Path.Combine(Path.GetTempPath(), $"InputFlow-language-{Guid.NewGuid():N}");
    string preferencePath = Path.Combine(testDirectory, "ui-preferences.json");
    try
    {
        var store = new UiLanguagePreferenceStore(preferencePath);
        UiLanguagePreferenceLoadResult missing = store.Load();
        Assert(missing.Language == UiLanguagePreference.System && !missing.UsedFallback,
            "missing UI preference did not default to system");

        store.Save(UiLanguagePreference.EnglishUnitedStates);
        UiLanguagePreferenceLoadResult english = store.Load();
        Assert(english.Language == UiLanguagePreference.EnglishUnitedStates && !english.UsedFallback,
            "English UI preference did not round-trip");

        store.Save(UiLanguagePreference.ChineseSimplified);
        UiLanguagePreferenceLoadResult chinese = store.Load();
        Assert(chinese.Language == UiLanguagePreference.ChineseSimplified && !chinese.UsedFallback,
            "Simplified Chinese UI preference did not round-trip");
        Assert(Directory.GetFiles(testDirectory, "*.tmp").Length == 0,
            "atomic preference save left a temporary file behind");
    }
    finally
    {
        if (Directory.Exists(testDirectory)) Directory.Delete(testDirectory, recursive: true);
    }
});

Run("UI language preference rejects corrupt and unsupported values", () =>
{
    string testDirectory = Path.Combine(Path.GetTempPath(), $"InputFlow-language-{Guid.NewGuid():N}");
    string preferencePath = Path.Combine(testDirectory, "ui-preferences.json");
    try
    {
        Directory.CreateDirectory(testDirectory);
        File.WriteAllText(preferencePath, "{not-json");
        UiLanguagePreferenceLoadResult corrupt = new UiLanguagePreferenceStore(preferencePath).Load();
        Assert(corrupt.Language == UiLanguagePreference.System && corrupt.UsedFallback,
            "corrupt UI preference did not use the safe fallback");

        File.WriteAllText(preferencePath, "{\"language\":\"fr-FR\"}");
        UiLanguagePreferenceLoadResult unsupported = new UiLanguagePreferenceStore(preferencePath).Load();
        Assert(unsupported.Language == UiLanguagePreference.System && unsupported.UsedFallback,
            "unsupported UI preference did not use the safe fallback");
    }
    finally
    {
        if (Directory.Exists(testDirectory)) Directory.Delete(testDirectory, recursive: true);
    }
});

Run("Schema v9 master preference and tray precedence", () =>
{
    ConfigDocument legacy = ParseFixture(root, "v4-valid.json");
    Assert(legacy.InputRulesEnabled, "legacy rule behavior changed");
    ConfigDocument disabled = legacy with { SchemaVersion = ConfigDocument.CurrentSchemaVersion, InputRulesEnabled = false };
    ConfigDocument roundTrip = ConfigCodec.Parse(ConfigCodec.ToJsonElement(disabled));
    Assert(!roundTrip.InputRulesEnabled && roundTrip.EnabledRuleCount == 0 &&
        roundTrip.Rules.Select(rule => rule.Enabled).SequenceEqual(legacy.Rules.Select(rule => rule.Enabled)),
        "the master switch changed per-rule preferences");
    Assert(new AgentTrayStatus(1, false, true, false, "ready").Icon == InputFlowIcon.Touchpad,
        "touchpad-only state was not recognized");
    Assert(new AgentTrayStatus(1, true, true, true, "ready").Icon == InputFlowIcon.Paused &&
        new AgentTrayStatus(1, true, true, true, "ipc_unavailable").Icon == InputFlowIcon.Warning &&
        new AgentTrayStatus(1, true, true, true, "hook_stopped").Icon == InputFlowIcon.Error,
        "health and pause precedence is incorrect");
});
Console.WriteLine($"InputFlow.Settings.Core tests passed: {passed}");

if (args.Contains("--live-panel", StringComparer.Ordinal))
{
    await using var gateway = new AgentConnectionCoordinator();
    await gateway.ConnectAsync();
    Assert(gateway.Handshake?.Capabilities.Contains("touchpad_virtual_panel") == true, "isolated Agent must support the v8 panel");
    ConfigDocument baseline = await gateway.GetConfigAsync();
    VirtualPanelDocument panel = baseline.Numpad.Panel!;
    var original = PanelLayout.Blank("Live contract diagonal");
    var line = new PanelEdge(new(0.00042005430297630535, 0), new(1, 0.9954903089067185));
    PanelGeometry geometry = PanelGeometryEditor.CutLine(original.Geometry, line, null, "Unbound").Geometry!;
    geometry = geometry with
    {
        Regions = geometry.Regions.Select((region, i) => region with
        {
            Name = i == 0 ? "A" : "B",
            Action = new PanelKeys([KeyIdentity.Logical(i == 0 ? "A" : "B")]),
        }).ToArray(),
    };
    PanelLayout layout = original with { Geometry = geometry };
    ConfigDocument draft = baseline with { Numpad = baseline.Numpad with { Panel = panel.Add(layout) } };
    var service = new ConfigSaveService(gateway);
    SaveResult result = await service.SaveAsync(draft, baseline);
    Assert(result.IsApplied, $"live fractional panel save did not reconcile: {result.Kind} {result.Message}");
    ConfigDocument formal = await gateway.GetConfigAsync();
    Assert(ConfigCodec.DeepEquals(draft, formal), "live panel geometry or binding changed in round-trip");
    result = await service.SaveAsync(baseline, formal);
    Assert(result.IsApplied && ConfigCodec.DeepEquals(await gateway.GetConfigAsync(), baseline), "failed to restore the isolated baseline");
    Console.WriteLine("PASS live Settings fractional panel draft, Agent apply, readback and baseline restoration");
}

if (args.Contains("--live-closeout", StringComparer.Ordinal))
{
    await using var gateway = new AgentConnectionCoordinator();
    await gateway.ConnectAsync();
    ConfigDocument baseline = await gateway.GetConfigAsync();
    Assert(baseline.SchemaVersion == ConfigDocument.CurrentSchemaVersion && baseline.Rules.Count == 0 && !baseline.Touchpad.ExperimentalEnabled,
        "use a dedicated empty test Agent on the current schema");
    var save = new ConfigSaveService(gateway);
    ConfigDocument draft = baseline with { Touchpad = baseline.Touchpad with { ShortMilliseconds = 210 } };
    ConfigDocument first = baseline with { Touchpad = baseline.Touchpad with { ShortMilliseconds = 220 } };
    ConfigDocument second = baseline with { Touchpad = baseline.Touchpad with { ShortMilliseconds = 230 } };
    await using var external = await InputFlowClient.ConnectAsync();

    async Task ApplyExternalAsync(ConfigDocument config)
    {
        JsonElement result = await external.ApplyConfigAsync(ConfigCodec.ToJsonElement(config));
        Assert(result.GetProperty("outcome").GetString() == "applied", result.ToString());
    }

    try
    {
        await ApplyExternalAsync(first);
        SaveResult conflict = await save.SaveAsync(draft, baseline);
        Assert(conflict.Kind == SaveResultKind.ExternalChangeDetected && conflict.ConfirmedFormal is { } shown &&
            ConfigCodec.DeepEquals(shown, first), "initial conflict did not preserve the observed formal document");

        await ApplyExternalAsync(second);
        SaveResult changedAgain = await save.SaveAsync(draft, conflict.ConfirmedFormal!);
        Assert(changedAgain.Kind == SaveResultKind.ExternalChangeDetected &&
            ConfigCodec.DeepEquals(await gateway.GetConfigAsync(), second), "a stale confirmation overwrote another client");

        SaveResult confirmed = await save.SaveAsync(draft, changedAgain.ConfirmedFormal!);
        Assert(confirmed.IsApplied && ConfigCodec.DeepEquals(await gateway.GetConfigAsync(), draft),
            "a fresh confirmation did not save and read back the draft");
        Console.WriteLine("PASS live M03 consecutive external writes, stale confirmation and fresh confirmation");
    }
    finally
    {
        await ApplyExternalAsync(baseline);
    }

    var captureLost = new TaskCompletionSource<CaptureTerminal>(TaskCreationOptions.RunContinuationsAsynchronously);
    gateway.CaptureCompleted += (_, terminal) => captureLost.TrySetResult(terminal);
    CaptureStarted capture = await gateway.BeginCaptureAsync(20_000);
    await gateway.ReconnectAsync();
    CaptureTerminal ended = await captureLost.Task.WaitAsync(TimeSpan.FromSeconds(3));
    Assert(ended.SessionId == capture.SessionId && ended.Kind == CaptureTerminalKind.EventStreamLost &&
        gateway.ActiveCaptureSession is null && gateway.Connection.EventStreamConnected,
        "reconnection leaked a capture across connection ownership");
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    while ((await gateway.GetStatusAsync(deadline.Token)).CaptureActive)
        await Task.Delay(25, deadline.Token);
    CaptureStarted next = await gateway.BeginCaptureAsync(1_000);
    await gateway.CancelCaptureAsync(next.SessionId);
    Console.WriteLine("PASS live M04 reconnect terminates old capture and accepts a new one");
}

void Run(string name, Action test)
{
    test();
    passed++;
    Console.WriteLine($"PASS {name}");
}

async Task RunAsync(string name, Func<Task> test)
{
    await test();
    passed++;
    Console.WriteLine($"PASS {name}");
}

async Task CanvasSaveRaceAsync(bool succeeds)
{
    ConfigDocument baseline = ParseFixture(root, "v8-panel-diagonal.json");
    VirtualPanelDocument panel = baseline.Numpad.Panel!;
    PanelLayout original = panel.Layouts.Single();
    PanelLayout other = PanelLayout.Blank("Original name");
    baseline = baseline with { Numpad = baseline.Numpad with { Panel = panel.Add(other) } };
    var draft = new DraftSession();
    draft.Load(baseline);
    draft.SetNumpad(baseline.Numpad with { Panel = baseline.Numpad.Panel!.Replace(other with { Name = "New name" }) });
    var history = new PanelHistory(original.Geometry);
    history.Commit(PanelGeometryEditor.MoveEdge(original.Geometry, new PanelSurface(original.Geometry).Seams.Single(), new(.22, -.22)));
    PanelGeometry moved = history.Current;
    Assert(history.IsDirty && history.CanUndo, "canvas fixture did not move the boundary");

    var snapshotTaken = new TaskCompletionSource<ConfigDocument>(TaskCreationOptions.RunContinuationsAsynchronously);
    var completeSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var gateway = new FakeGateway(baseline)
    {
        BeforeValidate = async config =>
        {
            snapshotTaken.SetResult(config);
            await completeSave.Task;
        },
    };
    if (!succeeds)
        gateway.ValidationResponse = Json(new { valid = false, errors = new[] { "controlled failure" } });
    var service = new ConfigSaveService(gateway);
    Assert(draft.TryBeginOperation(), "first window must reserve the workspace before freezing the draft");
    Task<SaveResult> first = service.SaveAsync(draft.Draft, draft.FormalSnapshot);
    ConfigDocument frozen = await snapshotTaken.Task.WaitAsync(TimeSpan.FromSeconds(5));
    string? duringSave;
    bool canvasReachedMainDraft;
    try
    {
        Assert(!draft.TryBeginOperation() && gateway.ValidateCalls == 1,
            "a simultaneous apply from another window must not dispatch");
        duringSave = draft.SavePanelCanvas(original, moved, isBusy: draft.OperationInProgress);
        canvasReachedMainDraft = PanelGeometryEditor.ContentEquals(draft.Draft.Numpad.Panel!.Layouts[0].Geometry, moved);
    }
    finally
    {
        completeSave.SetResult();
    }
    SaveResult result = await first.WaitAsync(TimeSpan.FromSeconds(5));
    if (result.IsApplied) draft.AcceptSaved(result.ConfirmedFormal!);
    draft.EndOperation();
    Assert(duringSave == "Panel_SaveBusy" && !canvasReachedMainDraft,
        $"in-flight canvas submission returned {duringSave ?? "success"} and reached main draft: {canvasReachedMainDraft}");
    Assert(PanelGeometryEditor.ContentEquals(frozen.Numpad.Panel!.Layouts[0].Geometry, original.Geometry)
        && frozen.Numpad.Panel.Layouts[1].Name == "New name", "the first snapshot must include only the rename");
    Assert(PanelGeometryEditor.ContentEquals(history.Current, moved) && history.CanUndo, "the canvas edit or history was lost");
    Assert(result.Kind == (succeeds ? SaveResultKind.Applied : SaveResultKind.ValidationFailed)
        && draft.IsDirty == !succeeds, "the first save did not settle as expected");
    Assert(PanelGeometryEditor.ContentEquals(gateway.Formal.Numpad.Panel!.Layouts[0].Geometry, original.Geometry)
        && gateway.Formal.Numpad.Panel.Layouts[1].Name == (succeeds ? "New name" : other.Name),
        "the first save applied the wrong configuration");

    Assert(draft.SavePanelCanvas(original, moved, isBusy: false) is null && draft.IsDirty,
        "the canvas could not be retried once the main window settled");
    Assert(draft.SavePanelCanvas(original, moved, isBusy: false) == "Panel_LayoutConflict",
        "an older canvas must report a geometry conflict");
    Assert(draft.SavePanelCanvas(other with { Id = "removed" }, moved, isBusy: false) == "Panel_LayoutRemoved",
        "a deleted canvas target must be reported");
    gateway.BeforeValidate = null;
    gateway.ValidationResponse = Json(new { valid = true });
    result = await service.SaveAsync(draft.Draft, draft.FormalSnapshot);
    Assert(result.IsApplied, result.Message);
    draft.AcceptSaved(result.ConfirmedFormal!);
    PanelLayout[] reopened = draft.Draft.Numpad.Panel!.Layouts.ToArray();
    Assert(!draft.IsDirty && reopened[0].Id == original.Id && reopened[1].Name == "New name"
        && PanelGeometryEditor.ContentEquals(reopened[0].Geometry, moved), "the second save did not preserve both edits");
}

static ConfigDocument ParseFixture(string repositoryRoot, string name)
{
    using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(
        Path.Combine(repositoryRoot, "fixtures", "config", name)));
    return ConfigCodec.Parse(document.RootElement);
}

static ConfigDocument Parse(JsonElement element) => ConfigCodec.Parse(element);

static JsonElement Json<T>(T value) => JsonSerializer.SerializeToElement(value, new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
});

static JsonElement Apply(string outcome, bool recoveryRequired) => Json(new
{
    outcome,
    rule_count = 1,
    validation_errors = Array.Empty<string>(),
    save = (object?)null,
    runtime = (object?)null,
    rollback = (object?)null,
    runtime_request_id = 42,
    error = "injected pending apply",
    recovery_required = recoveryRequired,
});

static AgentStatus ReadyStatus(string reconciliation, int ruleCount) => new(
    "ready",
    false,
    false,
    ruleCount,
    "F12",
    1,
    reconciliation,
    reconciliation == "settled" ? null : 42,
    null);

static string FindRepositoryRoot(string start)
{
    var directory = new DirectoryInfo(start);
    while (directory is not null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "Cargo.toml")) &&
            Directory.Exists(Path.Combine(directory.FullName, "fixtures")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException("Could not locate the InputFlow repository root");
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

sealed class FakeGateway : IAgentGateway
{
    public FakeGateway(ConfigDocument formal)
    {
        Formal = formal.DeepCopy();
        Status = TestHelpers.ReadyStatus("settled", formal.EnabledRuleCount);
    }

    public ConfigDocument Formal { get; set; }

    public AgentStatus Status { get; set; }

    public JsonElement ValidationResponse { get; set; } = TestHelpers.Json(new
    {
        valid = true,
        rule_count = 1,
        errors = Array.Empty<string>(),
    });

    public JsonElement? ApplyResponse { get; set; }

    public Func<ConfigDocument, Task>? BeforeValidate { get; set; }

    public Exception? ApplyException { get; set; }

    public Action<FakeGateway>? ReconnectAction { get; set; }

    public int ValidateCalls { get; private set; }

    public int ApplyCalls { get; private set; }

    public int ReconnectCalls { get; private set; }

    public ulong? LastExpectedRevision { get; private set; }

    public Task<ConfigDocument> GetConfigAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Formal.DeepCopy());

    public Task<AgentStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Status);

    public async Task<JsonElement> ValidateConfigAsync(
        ConfigDocument config,
        CancellationToken cancellationToken = default)
    {
        ValidateCalls++;
        if (BeforeValidate is { } before) await before(config);
        return ValidationResponse;
    }

    public Task<JsonElement> ApplyConfigAsync(
        ConfigDocument config,
        CancellationToken cancellationToken = default,
        ulong? expectedRevision = null)
    {
        ApplyCalls++;
        LastExpectedRevision = expectedRevision;
        if (ApplyException is not null)
        {
            return Task.FromException<JsonElement>(ApplyException);
        }

        if (ApplyResponse is JsonElement response)
        {
            return Task.FromResult(response);
        }

        Formal = config.DeepCopy() with { Revision = Formal.Revision + 1 };
        Status = TestHelpers.ReadyStatus("settled", config.EnabledRuleCount) with
        {
            Suspended = Status.Suspended,
            Tray = Formal.Revision is { } revision
                ? new(revision, config.InputRulesEnabled, config.Touchpad.ExperimentalEnabled, Status.Suspended, "ready")
                : null,
        };
        return Task.FromResult(TestHelpers.Json(new
        {
            outcome = "applied",
            rule_count = config.EnabledRuleCount,
            validation_errors = Array.Empty<string>(),
            save = new { committed = true, backup_created = false, cleanup_warnings = Array.Empty<string>() },
            runtime = (object?)null,
            rollback = (object?)null,
            runtime_request_id = (ulong?)null,
            error = (string?)null,
            recovery_required = false,
        }));
    }

    public Task ReconnectAsync(CancellationToken cancellationToken = default)
    {
        ReconnectCalls++;
        ReconnectAction?.Invoke(this);
        return Task.CompletedTask;
    }
}

static class TestHelpers
{
    public static JsonElement Json<T>(T value) => JsonSerializer.SerializeToElement(value, new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    });

    public static AgentStatus ReadyStatus(string reconciliation, int ruleCount) => new(
        "ready",
        false,
        false,
        ruleCount,
        "F12",
        1,
        reconciliation,
        reconciliation == "settled" ? null : 42,
        null);
}
