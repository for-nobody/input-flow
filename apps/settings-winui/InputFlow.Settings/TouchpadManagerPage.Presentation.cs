using System.Globalization;
using InputFlow.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;
using static InputFlow_Settings.MainPage;

namespace InputFlow_Settings;

public sealed partial class TouchpadManagerPage
{
    private enum PresentationOperation { Start, Stop, Mouse, Clear, Preset, NumpadStart, NumpadStop, PanelSelect }
    private sealed record BindingEdit(PresentationOperation Operation, string? PresetId, string Label, bool Optional);

    private BindingEdit? _presentationBinding;
    private PresentationDocument? _renderedPresentation;
    private string? _selectedPresentationPreset;
    private bool _refreshingPresentation;
    private IReadOnlyList<PresentationDisplay> _renderedDisplays = [];


    private PresentationDocument? _presentationEdit;
    private PresentationDocument PresentationDraft => _presentationEdit ?? _draft.Draft.Presentation;

    private void RefreshPresentationControls(ConfigDocument formal, ConfigDocument draft)
    {
        PresentationDocument settings = draft.Presentation;
        _refreshingPresentation = true;
        PresentationEnabled.IsOn = settings.Enabled;
        _refreshingPresentation = false;
        PresentationEnabled.IsEnabled = _presentationEdit is null;
        PresentationEdit.Visibility = Visible(_presentationEdit is null);
        PresentationEditor.Visibility = Visible(_presentationEdit is not null);

        string shortcuts = AppResources.Format("Presentation_SummaryFormat",
            RuleRow.TriggerLabel(formal.Presentation.Start), RuleRow.TriggerLabel(formal.Presentation.Stop), formal.Presentation.Presets.Count);
        PresentationStatus? status = _coordinator?.LatestStatus?.Presentation;
        PresentationSummary.Text = shortcuts;
        PresentationState.Text = TouchpadStateText.Summary(formal.Presentation.Enabled,
            _coordinator?.LatestStatus, TouchpadStateText.Pointer(status), _host!.Connected);
        PointerOverviewText.Text = $"{PresentationState.Text}\n{shortcuts}";
        if (_presentationEdit is { } local) RenderPresentationEditor(local, status?.Displays ?? []);
    }

    private void PresentationEnabled_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_refreshingPresentation && !_busy)
            _draft.SetPresentation(_draft.Draft.Presentation with { Enabled = PresentationEnabled.IsOn });
    }

    private void PresentationEdit_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _presentationEdit is not null) return;
        _presentationEdit = _draft.Draft.Presentation;
        _selectedPresentationPreset = _presentationEdit.DefaultPreset;
        _renderedPresentation = null;
        Refresh();
        PresentationPresetName.Focus(FocusState.Programmatic);
    }

    private void SetPresentationEdit(PresentationDocument edited)
    {
        _presentationEdit = edited;
        Refresh();
    }

    private void CommitPresentationEdit()
    {
        if (_presentationEdit is not { } edited) return;
        _presentationEdit = null;
        _draft.SetPresentation(edited with { Enabled = _draft.Draft.Presentation.Enabled });
        Refresh();
        PresentationEdit.Focus(FocusState.Programmatic);
    }

    private void PresentationDone_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy && TryReadPresentationFields()) CommitPresentationEdit();
    }

    private void PresentationDiscard_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _presentationEdit = null;
        Refresh();
        PresentationEdit.Focus(FocusState.Programmatic);
    }

    private void RenderPresentationEditor(PresentationDocument draft, IReadOnlyList<PresentationDisplay> displays)
    {
        if (_renderedPresentation is { } previous
            && (previous with { Presets = draft.Presets }) == draft
            && previous.Presets.SequenceEqual(draft.Presets)
            && displays.SequenceEqual(_renderedDisplays)) return;
        _renderedPresentation = draft;
        _renderedDisplays = displays;
        _refreshingPresentation = true;
        PresentationBindings.Children.Clear();
        foreach (var (operation, title, trigger, optional) in new (PresentationOperation, string, RuleTrigger?, bool)[]
        {
            (PresentationOperation.Start, "Presentation_StartBinding", draft.Start, false),
            (PresentationOperation.Stop, "Presentation_StopBinding", draft.Stop, false),
            (PresentationOperation.Mouse, "Presentation_MouseBinding", draft.TemporaryMouse, true),
            (PresentationOperation.Clear, "Presentation_ClearBinding", draft.Clear, true),
        })
        {
            PresentationBindings.Children.Add(BindingButton(new(operation, null, AppResources.Get(title), optional), trigger));
        }

        PresentationPresetRows.Children.Clear();
        foreach (PresentationPreset preset in draft.Presets)
        {
            var row = new Grid { ColumnSpacing = 7 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var defaultPick = new RadioButton { GroupName = "PresentationDefault", IsChecked = preset.Id == draft.DefaultPreset, MinWidth = 28 };
            AutomationProperties.SetName(defaultPick, AppResources.Format("Presentation_DefaultFormat", preset.Name));
            defaultPick.Checked += (_, _) =>
            {
                if (!_refreshingPresentation && !_busy) SetPresentationEdit(PresentationDraft with { DefaultPreset = preset.Id });
            };
            var miniature = new Border { Width = 44, Height = 32, Child = ShapePreview(preset.Style, 30) };
            Grid.SetColumn(miniature, 1);
            var select = new Button { Content = preset.Name, HorizontalAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(select, AppResources.Format("Presentation_SelectFormat", preset.Name));
            select.Click += (_, _) =>
            {
                _selectedPresentationPreset = preset.Id;
                _renderedPresentation = null;
                Refresh();
                PresentationPresetName.Focus(FocusState.Programmatic);
            };
            Grid.SetColumn(select, 2);
            Button bind = BindingButton(new(PresentationOperation.Preset, preset.Id, preset.Name, true), preset.Binding);
            Grid.SetColumn(bind, 3);
            row.Children.Add(defaultPick);
            row.Children.Add(miniature);
            row.Children.Add(select);
            row.Children.Add(bind);
            PresentationPresetRows.Children.Add(row);
        }
        PresentationPreset? selected = draft.Presets.FirstOrDefault(preset => preset.Id == _selectedPresentationPreset)
            ?? draft.Presets.FirstOrDefault();
        _selectedPresentationPreset = selected?.Id;
        SelectedPresentationPreset.Visibility = selected is null ? Visibility.Collapsed : Visibility.Visible;
        PresentationDeletePresetButton.IsEnabled = selected is not null;
        if (selected is not null) PopulatePreset(selected);
        var choices = new List<LocalizedChoice<string>> { new("", AppResources.Get("Presentation_AutoDisplay")) };
        choices.AddRange(displays.Select((display, index) => new LocalizedChoice<string>(display.Id,
            AppResources.Format("Presentation_DisplayFormat", index + 1, display.Width, display.Height, display.Left, display.Top))));
        if (draft.Display is { } id && !choices.Any(choice => choice.Value == id))
            choices.Add(new(id, AppResources.Format("Presentation_MissingDisplayFormat", id)));
        PresentationDisplayTarget.ItemsSource = choices;
        SelectChoice(PresentationDisplayTarget, draft.Display ?? "");
        PresentationMovement.SelectedIndex = draft.Absolute ? 1 : 0;
        _refreshingPresentation = false;
    }

    private Button BindingButton(BindingEdit slot, RuleTrigger? value)
    {
        string binding = value is null ? AppResources.Get("Presentation_Unbound") : RuleRow.TriggerLabel(value);
        var button = new Button { Content = slot.Operation == PresentationOperation.Preset ? binding : $"{slot.Label} · {binding}" };
        AutomationProperties.SetName(button, AppResources.Format("Presentation_EditBindingFormat", slot.Label, binding));
        button.Click += (_, _) => OpenBindingEditor(slot, value);
        return button;
    }

    private void SavePresentationBinding(RuleTrigger? trigger)
    {
        if (_presentationBinding is not { } slot) return;
        if (slot.Operation == PresentationOperation.PanelSelect)
        {
            if (CurrentPanel is { } panel && panel.Layouts.FirstOrDefault(layout => layout.Id == slot.PresetId) is { } selected)
                SetPanel(panel.Replace(selected with { Select = trigger }));
            return;
        }
        if (slot.Operation is PresentationOperation.NumpadStart or PresentationOperation.NumpadStop)
        {
            if (trigger is not null)
            {
                NumpadDocument numpad = _draft.Draft.Numpad;
                _draft.SetNumpad(slot.Operation == PresentationOperation.NumpadStart
                    ? numpad with { Start = trigger } : numpad with { Stop = trigger });
            }
            return;
        }
        PresentationDocument draft = PresentationDraft;
        SetPresentationEdit(slot.Operation switch
        {
            PresentationOperation.Start when trigger is not null => draft with { Start = trigger },
            PresentationOperation.Stop when trigger is not null => draft with { Stop = trigger },
            PresentationOperation.Mouse => draft with { TemporaryMouse = trigger },
            PresentationOperation.Clear => draft with { Clear = trigger },
            PresentationOperation.Preset => draft with { Presets = draft.Presets.Select(preset => preset.Id == slot.PresetId ? preset with { Binding = trigger } : preset).ToArray() },
            _ => draft,
        });
    }

    private void PresentationAddPreset_Click(object sender, RoutedEventArgs e)
    {
        PresentationDocument draft = PresentationDraft;
        if (draft.Presets.Count >= 32) return;
        var preset = new PresentationPreset(Guid.NewGuid().ToString("N"), AppResources.Get("Presentation_NewPreset"), null,
            new PointerAppearance(PointerStyle.Ring, "#FF3333", 28, 3, 5, null));
        _selectedPresentationPreset = preset.Id;
        SetPresentationEdit(draft with {
            Presets = [.. draft.Presets, preset], DefaultPreset = draft.Presets.Count == 0 ? preset.Id : draft.DefaultPreset,
        });
    }

    private void PresentationDeletePreset_Click(object sender, RoutedEventArgs e)
    {
        PresentationDocument draft = PresentationDraft;
        PresentationPreset[] remaining = draft.Presets.Where(preset => preset.Id != _selectedPresentationPreset).ToArray();
        _selectedPresentationPreset = remaining.FirstOrDefault()?.Id;
        SetPresentationEdit(draft with {
            Presets = remaining,
            DefaultPreset = remaining.Any(preset => preset.Id == draft.DefaultPreset) ? draft.DefaultPreset : _selectedPresentationPreset ?? "",
        });
    }

    private void PresentationMovePreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !int.TryParse(tag, out int delta)) return;
        PresentationDocument draft = PresentationDraft;
        List<PresentationPreset> order = draft.Presets.ToList();
        int from = order.FindIndex(preset => preset.Id == _selectedPresentationPreset);
        int to = from + delta;
        if (from < 0 || to < 0 || to >= order.Count) return;
        (order[from], order[to]) = (order[to], order[from]);
        SetPresentationEdit(draft with { Presets = order });
    }

    private void PopulatePreset(PresentationPreset preset)
    {
        var style = preset.Style;
        PresentationPresetName.Text = preset.Name;
        PresentationShape.SelectedIndex = (int)style.Type;
        PresentationHexColor.Text = style.Color;
        PresentationColorPickerControl.Color = ReadPreviewColor(style.Color);
        PresentationDiameter.Value = style.Diameter;
        PresentationRingWidth.Value = style.Thickness;
        PresentationInkWidth.Value = style.Width;
        PresentationTimedInk.IsOn = style.RetainSeconds.HasValue;
        PresentationRetention.Value = style.RetainSeconds ?? 3;
        PresentationDiameter.Visibility = style.Type != PointerStyle.Ink ? Visibility.Visible : Visibility.Collapsed;
        PresentationRingWidth.Visibility = style.Type == PointerStyle.Ring ? Visibility.Visible : Visibility.Collapsed;
        PresentationTimedInk.Visibility = PresentationInkWidth.Visibility = style.Type == PointerStyle.Ink ? Visibility.Visible : Visibility.Collapsed;
        PresentationRetention.Visibility = style.Type == PointerStyle.Ink && style.RetainSeconds.HasValue ? Visibility.Visible : Visibility.Collapsed;
        if (PresentationSwatches.Children.Count == 0)
        {
            foreach (string color in new[] { "#FF0000", "#FFFF00", "#00FF00", "#00FFFF", "#0000FF", "#FF00FF", "#000000", "#FFFFFF" })
            {
                var swatch = new Button { Width = 26, Height = 26, MinWidth = 0, Padding = new Thickness(0),
                    Background = new SolidColorBrush(ReadPreviewColor(color)) };
                AutomationProperties.SetName(swatch, AppResources.Format("Presentation_SwatchFormat", color));
                swatch.Click += (_, _) => { PresentationHexColor.Text = color; ApplyPresetFields(); };
                PresentationSwatches.Children.Add(swatch);
            }
        }
        RenderLargePreview(style);
    }

    private static Color ReadPreviewColor(string value)
    {
        if (value.Length != 7 || value[0] != '#'
            || !uint.TryParse(value.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint rgb))
            rgb = 0xFF3333;
        return Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }

    private static FrameworkElement ShapePreview(PointerAppearance style, double max)
    {
        var brush = new SolidColorBrush(ReadPreviewColor(style.Color));
        if (style.Type == PointerStyle.Ink)
        {
            return new Microsoft.UI.Xaml.Shapes.Path
            {
                Data = new PathGeometry { Figures = { new PathFigure { StartPoint = new(0, 18),
                    Segments = { new BezierSegment { Point1 = new(12, 1), Point2 = new(22, 31), Point3 = new(36, 10) } } } } },
                Stroke = brush, StrokeThickness = Math.Min(style.Width, max / 2),
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            };
        }
        double diameter = Math.Min(style.Diameter, max);
        return new Ellipse { Width = diameter, Height = diameter,
            Fill = style.Type == PointerStyle.Dot ? brush : null,
            Stroke = style.Type == PointerStyle.Ring ? brush : null,
            StrokeThickness = Math.Min(style.Thickness, diameter / 2),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    private void RenderLargePreview(PointerAppearance style)
    {
        PresentationPreview.Background = new SolidColorBrush(ReadPreviewColor(PresentationPreviewDark.IsOn ? "#202020" : "#F4F4F4"));
        PresentationPreview.Child = ShapePreview(style, 64);
    }

    private void ApplyPresetFields()
    {
        if (!_refreshingPresentation && !_busy && _presentationEdit is not null) TryReadPresentationFields();
    }

    private bool TryReadPresentationFields()
    {
        if (_selectedPresentationPreset is null) return true;
        if (double.IsNaN(PresentationDiameter.Value) || double.IsNaN(PresentationRingWidth.Value)
            || double.IsNaN(PresentationInkWidth.Value) || double.IsNaN(PresentationRetention.Value)
            || PresentationShape.SelectedIndex < 0)
        {
            ShowOperation(AppResources.Get("RuleEditor_ErrorTitle"), AppResources.Get("Manager_InvalidPreset"), InfoBarSeverity.Warning);
            return false;
        }
        PresentationDocument draft = PresentationDraft;
        var style = new PointerAppearance((PointerStyle)PresentationShape.SelectedIndex,
            PresentationHexColor.Text.Trim(), (uint)PresentationDiameter.Value, (uint)PresentationRingWidth.Value,
            (uint)PresentationInkWidth.Value, PresentationTimedInk.IsOn ? (uint)PresentationRetention.Value : null);
        SetPresentationEdit(draft with { Presets = draft.Presets.Select(preset => preset.Id == _selectedPresentationPreset
            ? preset with { Name = PresentationPresetName.Text.Trim(), Style = style } : preset).ToArray() });
        return true;
    }

    private void PresentationShape_Changed(object sender, SelectionChangedEventArgs e) => ApplyPresetFields();
    private void PresentationPresetFields_Changed(object sender, RoutedEventArgs e) => ApplyPresetFields();
    private void PresentationNumber_Changed(NumberBox sender, NumberBoxValueChangedEventArgs args) => ApplyPresetFields();
    private void PresentationTimedInk_Toggled(object sender, RoutedEventArgs e) => ApplyPresetFields();

    private void PresentationColor_Changed(ColorPicker sender, ColorChangedEventArgs args)
    {
        if (_refreshingPresentation) return;
        PresentationHexColor.Text = $"#{args.NewColor.R:X2}{args.NewColor.G:X2}{args.NewColor.B:X2}";
        ApplyPresetFields();
    }

    private void PresentationPreview_Changed(object sender, RoutedEventArgs e)
    {
        if (!_refreshingPresentation && !_busy && _presentationEdit is not null
            && PresentationDraft.Presets.FirstOrDefault(preset => preset.Id == _selectedPresentationPreset) is { } selected)
            RenderLargePreview(selected.Style);
    }

    private void PresentationDisplay_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshingPresentation && !_busy && _presentationEdit is not null && PresentationDisplayTarget.SelectedItem is LocalizedChoice<string> display)
            SetPresentationEdit(PresentationDraft with { Display = display.Value == "" ? null : display.Value });
    }

    private void PresentationMovement_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshingPresentation && !_busy && _presentationEdit is not null && PresentationMovement.SelectedIndex >= 0)
            SetPresentationEdit(PresentationDraft with { Absolute = PresentationMovement.SelectedIndex == 1 });
    }

    private async void PresentationIdentify_Click(object sender, RoutedEventArgs e)
    {
        if (_coordinator?.Connection.ControlConnected != true) return;
        try { await _coordinator.IdentifyDisplaysAsync(_host!.PageToken); }
        catch (Exception error) { ShowOperation(AppResources.Get("Presentation_DisplayStatus"), FriendlyError(error), InfoBarSeverity.Error); }
    }
}
