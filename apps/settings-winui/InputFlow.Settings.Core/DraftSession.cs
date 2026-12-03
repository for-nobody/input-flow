namespace InputFlow.Settings.Core;

public sealed record PanelCanvasDraft(PanelLayout Original, PanelGeometry Geometry);

public sealed class DraftSession
{
    private ConfigDocument? _formalSnapshot;
    private ConfigDocument? _draft;

    public event EventHandler? Changed;

    public bool IsLoaded => _formalSnapshot is not null && _draft is not null;

    public bool IsDirty => IsLoaded && !ConfigCodec.DeepEquals(_formalSnapshot!, _draft!);

    // All Settings windows use the same dispatcher and reserve the operation
    // before awaiting a dialog, an Agent reply or a readback.
    public bool OperationInProgress { get; private set; }

    public bool TryBeginOperation()
    {
        if (OperationInProgress) return false;
        OperationInProgress = true;
        return true;
    }

    public void EndOperation() => OperationInProgress = false;

    public ConfigDocument FormalSnapshot => _formalSnapshot?.DeepCopy()
        ?? throw new InvalidOperationException("No formal configuration has been loaded");

    public ConfigDocument Draft => _draft?.DeepCopy()
        ?? throw new InvalidOperationException("No draft configuration has been loaded");

    public void Load(ConfigDocument formal)
    {
        ArgumentNullException.ThrowIfNull(formal);
        _formalSnapshot = formal.DeepCopy();
        _draft = formal.DeepCopy();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void AcceptSaved(ConfigDocument formal)
    {
        Load(formal);
    }

    public bool TryRebaseInputRulesPreference(ConfigDocument formal)
    {
        if (_formalSnapshot is not { SchemaVersion: >= 9 } previous || _draft is not { } draft ||
            formal.InputRulesEnabled == previous.InputRulesEnabled ||
            !ConfigCodec.DeepEquals(formal, previous with { InputRulesEnabled = formal.InputRulesEnabled }))
        {
            return false;
        }

        // The only formal change is this boolean. A staged change to it already
        // agrees with the new formal value, and all other draft edits stay local.
        _formalSnapshot = formal.DeepCopy();
        _draft = draft with { InputRulesEnabled = formal.InputRulesEnabled, Revision = formal.Revision };
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void ReplaceDraft(ConfigDocument draft)
    {
        EnsureLoaded();
        _draft = draft.DeepCopy();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void UpsertRule(RuleDocument rule, string? originalId = null)
    {
        EnsureLoaded();
        ArgumentNullException.ThrowIfNull(rule);
        int index = originalId is null
            ? -1
            : _draft!.Rules.FindIndex(candidate => candidate.Id == originalId);
        if (index >= 0)
        {
            _draft!.Rules[index] = rule.DeepCopy();
        }
        else
        {
            _draft!.Rules.Add(rule.DeepCopy());
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public bool RemoveRule(string id)
    {
        EnsureLoaded();
        int removed = _draft!.Rules.RemoveAll(rule => rule.Id == id);
        if (removed > 0)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return removed > 0;
    }

    public bool SetRuleEnabled(string id, bool enabled)
    {
        EnsureLoaded();
        int index = _draft!.Rules.FindIndex(rule => rule.Id == id);
        if (index < 0 || _draft.Rules[index].Enabled == enabled)
        {
            return false;
        }

        _draft.Rules[index] = _draft.Rules[index] with { Enabled = enabled };
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void SetEmergencyKey(KeyIdentity key)
    {
        EnsureLoaded();
        if (key.Mode != KeyMatchMode.Logical)
        {
            throw new ArgumentException("The emergency bypass key must be logical", nameof(key));
        }

        _draft = _draft! with { EmergencyBypassKey = key };
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetInputRulesEnabled(bool enabled)
    {
        EnsureLoaded();
        if (_draft!.SchemaVersion >= 9 && _draft.InputRulesEnabled != enabled)
        {
            _draft = _draft with { InputRulesEnabled = enabled };
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetTouchpad(TouchpadDocument touchpad)
    {
        EnsureLoaded();
        if (_draft!.SchemaVersion < 5 || _draft.Touchpad == touchpad)
        {
            return;
        }

        _draft = _draft with { Touchpad = touchpad };
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetPresentation(PresentationDocument presentation)
    {
        EnsureLoaded();
        if (_draft!.SchemaVersion >= 6)
        {
            _draft = _draft with { Presentation = presentation.DeepCopy() };
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetNumpad(NumpadDocument numpad)
    {
        EnsureLoaded();
        if (_draft!.SchemaVersion >= 7 && _draft.Numpad != numpad)
        {
            _draft = _draft with { Numpad = numpad };
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public string? SavePanelCanvas(PanelLayout original, PanelGeometry geometry, bool isBusy) =>
        SavePanelCanvases([new(original, geometry)], isBusy, out _);

    public string? SavePanelCanvases(
        IReadOnlyList<PanelCanvasDraft> edits, bool isBusy, out string? failedLayout)
    {
        failedLayout = null;
        if (isBusy) return "Panel_SaveBusy";
        if (edits.Count == 0) return null;

        VirtualPanelDocument? panel = _draft is { SchemaVersion: >= 8 } ? _draft.Numpad.Panel : null;
        VirtualPanelDocument? initial = panel;
        foreach (PanelCanvasDraft edit in edits)
        {
            failedLayout = edit.Original.Id;
            if (PanelGeometryEditor.Validate(edit.Geometry) is { } error) return error;
            if (panel is null || panel.Layouts.FirstOrDefault(layout => layout.Id == edit.Original.Id) is not { } target)
                return "Panel_LayoutRemoved";
            if (!PanelGeometryEditor.ContentEquals(edit.Original.Geometry, target.Geometry))
                return "Panel_LayoutConflict";
            if (!PanelGeometryEditor.ContentEquals(target.Geometry, edit.Geometry))
                panel = panel.Replace(target with { Geometry = edit.Geometry });
        }
        failedLayout = null;
        if (panel != initial) SetNumpad(_draft!.Numpad with { Panel = panel });
        return null;
    }

    private void EnsureLoaded()
    {
        if (!IsLoaded)
        {
            throw new InvalidOperationException("No configuration draft has been loaded");
        }
    }
}
