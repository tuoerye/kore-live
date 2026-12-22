using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Forms = System.Windows.Forms;

namespace Separatit;

// The spatial audio card: the persisted switch and scene preset, five factory presets that are
// all shown on the same top-down sound field, and temporary per-track adjustments. Dragging a
// disc or moving a slider edits the working copy of the current preset only; moving to another
// preset restores its factory layout, and nothing but the switch and preset name is saved.
public partial class MixerWindow
{
    private sealed class SpatialNode
    {
        internal string Key = "";
        internal string Title = "";
        internal Border Root = null!;
        internal Ellipse Ring = null!;
        internal TextBlock Label = null!;
        internal bool Dragging;
        internal Point Grab;
    }

    private sealed class SpatialSlider
    {
        internal string Key = "";
        internal string Suffix = "";
        internal Slider Slider = null!;
        internal TextBlock Label = null!;
        internal TextBlock Value = null!;
    }

    private bool spatialOn;
    private string spatialPreset = "wide";
    private Dictionary<string, SpatialTrack> spatialBase = new();
    private Dictionary<string, SpatialTrack> spatialWorking = new();
    private bool spatialDirty;
    private int spatialRevision;
    private bool spatialExpanded;
    private bool spatialSyncing;
    private int spatialSelected = -1;
    private readonly List<SpatialNode> spatialNodes = new();
    private readonly List<Button> spatialChips = new();
    private readonly List<SpatialSlider> spatialSliders = new();
    private readonly Dictionary<string, SpatialSlider> spatialSliderByKey = new();

    private const double SpatialDiscCenterY = 14; // root top to the centre of the coloured disc

    private void BuildSpatialUi()
    {
        foreach (var preset in SpatialPresets.All)
            AddSpatialChip(preset.Id);

        AddSpatialSliderRow(("az", -90, 90, "°"), ("depth", 0, 100, ""));
        AddSpatialSliderRow(("height", 0, 100, ""), ("width", 0, 200, "%"), ("space", 0, 100, ""));

        SizeChanged += (_, _) => { if (spatialExpanded) KeepSpatialWindowOnScreen(); };
    }

    private void AddSpatialChip(string id)
    {
        var chip = new Button
        {
            Style = (Style)FindResource("SpatialChip"),
            Tag = id,
            Margin = new Thickness(0, 0, 5, 1),
        };
        chip.Click += SpatialChipClicked;
        spatialChips.Add(chip);
        SpatialChips.Children.Add(chip);
    }

    private void AddSpatialSliderRow(params (string Key, double Min, double Max, string Suffix)[] specs)
    {
        var row = new UniformGrid { Rows = 1, Columns = specs.Length, Margin = new Thickness(0, 0, 0, 0) };
        foreach (var (key, min, max, suffix) in specs)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var label = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            label.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var value = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            value.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            Grid.SetColumn(value, 1);
            header.Children.Add(label);
            header.Children.Add(value);

            var slider = new Slider
            {
                Style = (Style)FindResource("GainSlider"),
                Minimum = min,
                Maximum = max,
                Height = 20,
                SmallChange = 1,
                LargeChange = 5,
                Tag = key,
                VerticalAlignment = VerticalAlignment.Center,
            };
            slider.ValueChanged += SpatialSliderChanged;
            AutomationProperties.SetAutomationId(slider, "spatial_" + key);
            panel.Children.Add(header);
            panel.Children.Add(slider);
            row.Children.Add(panel);

            var item = new SpatialSlider { Key = key, Suffix = suffix, Slider = slider, Label = label, Value = value };
            spatialSliders.Add(item);
            spatialSliderByKey[key] = item;
        }
        SpatialSliders.Children.Add(row);
    }

    // ---- working copy ---------------------------------------------------

    private static string SpatialPresetNameKey(string id) => "spatial.preset." + id;

    private static bool IsPresetKey(string key) => Array.IndexOf(SpatialPresets.Keys, key) >= 0;

    private SpatialTrack BaseTrack(string key) =>
        spatialBase.TryGetValue(key, out var track) ? track : SpatialPresets.Fallback(key);

    private SpatialTrack WorkingTrack(string key) =>
        spatialWorking.TryGetValue(key, out var track) ? track : BaseTrack(key);

    private SpatialTrack DisplayTrack(string key) => WorkingTrack(key);

    // A fresh variation of the current preset. Every click on a preset chip — even the one
    // already selected — and every launch draws a new arrangement inside the preset's seating
    // plan; label sizes are measured so the draw never makes two tracks collide on the field.
    private void GenerateBase()
    {
        var model = ModelCatalog.Current;
        int count = Math.Min(AudioMixer.StemSlots, model.Tracks.Length);
        var visible = new List<(string Key, double NodeWidth)>(count);
        for (int i = 0; i < count; i++)
        {
            string key = model.Tracks[i];
            var probe = new TextBlock { Text = Text(TrackKey(i)), FontSize = 10.5, FontFamily = this.FontFamily };
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            visible.Add((key, Math.Max(26, probe.DesiredSize.Width) + 8));
        }
        double width = SpatialField.ActualWidth > 120 ? SpatialField.ActualWidth : SpatialField.Width;
        double height = SpatialField.ActualHeight > 120 ? SpatialField.ActualHeight : SpatialField.Height;
        spatialBase = SpatialPresets.Randomize(spatialPreset, visible, width, height);
        spatialWorking = new Dictionary<string, SpatialTrack>(spatialBase);
        spatialDirty = false;
        spatialRevision++;
    }

    // Goes back to the variation that was drawn when the preset was chosen (not a new draw).
    private void RestoreBase()
    {
        spatialWorking = new Dictionary<string, SpatialTrack>(spatialBase);
        spatialDirty = false;
    }

    private void RefreshDirty()
    {
        bool dirty = false;
        foreach (var (key, track) in spatialWorking)
        {
            if (!track.Equals(BaseTrack(key))) { dirty = true; break; }
        }
        spatialDirty = dirty;
    }

    private SpatialTrack SelectedTrack()
    {
        if (spatialSelected < 0 || spatialSelected >= spatialNodes.Count) return WorkingTrack("vocals");
        return WorkingTrack(spatialNodes[spatialSelected].Key);
    }

    private SpatialSnapshot BuildSpatialSnapshot()
    {
        var profile = SpatialPresets.Find(spatialPreset);
        var tracks = new Dictionary<string, SpatialTrack>();
        foreach (var key in SpatialPresets.Keys) tracks[key] = WorkingTrack(key);
        var model = ModelCatalog.Current;
        int count = Math.Min(AudioMixer.StemSlots, model.Tracks.Length);
        for (int i = 0; i < count; i++)
        {
            string key = model.Tracks[i];
            if (!tracks.ContainsKey(key)) tracks[key] = WorkingTrack(key);
        }
        return new SpatialSnapshot(spatialOn, tracks, profile.Room, profile.Damp, profile.WetCut, spatialRevision);
    }

    private void UpdateSpatialAudio() => audio.SetSpatial(BuildSpatialSnapshot());

    private void SpatialSwitchChanged(object sender, RoutedEventArgs e)
    {
        if (spatialSyncing) return;
        spatialOn = SpatialSwitch.IsChecked == true;
        SetSpatialExpanded(spatialOn, animate: true);
        UpdateSpatialUi();
        UpdateSpatialAudio();
        SaveSettings();
    }

    private void SpatialFoldChanged(object sender, RoutedEventArgs e)
    {
        if (spatialSyncing) return;
        SetSpatialExpanded(SpatialFoldButton.IsChecked == true, animate: true);
    }

    private void SpatialChipClicked(object sender, RoutedEventArgs e)
    {
        if (sender is not Button chip || chip.Tag is not string id) return;
        spatialPreset = id;
        // Every click draws a new variation, even on the already selected preset; temporary
        // tweaks of the previous layout are dropped. Only the preset name persists.
        GenerateBase();
        if (spatialSelected < 0 && spatialNodes.Count > 0) spatialSelected = 0;
        UpdateSpatialUi();
        UpdateSpatialAudio();
        SaveSettings();
    }

    private void ResetSpatialCustom(object sender, RoutedEventArgs e)
    {
        RestoreBase();
        UpdateSpatialUi();
        UpdateSpatialAudio();
    }

    private void ShowSpatialTracks(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        var menu = Menu(button);
        for (int i = 0; i < spatialNodes.Count; i++)
        {
            int index = i;
            Add(menu, spatialNodes[i].Title, () =>
            {
                spatialSelected = index;
                UpdateSpatialSelectionUi();
                return Task.CompletedTask;
            }, i == spatialSelected);
        }
        menu.IsOpen = true;
    }

    private void SpatialSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (spatialSyncing) return;
        if (sender is not Slider { Tag: string key } slider) return;
        if (spatialSelected < 0 || spatialSelected >= spatialNodes.Count) return;
        string trackKey = spatialNodes[spatialSelected].Key;
        float value = (float)Math.Round(slider.Value);
        var track = WorkingTrack(trackKey);
        track = key switch
        {
            "az" => track with { Az = Math.Clamp(value, -90, 90) },
            "depth" => track with { Depth = Math.Clamp(value, 0, 100) },
            "height" => track with { Height = Math.Clamp(value, 0, 100) },
            "width" => track with { Width = Math.Clamp(value, 0, 200) },
            "space" => track with { Space = Math.Clamp(value, 0, 100) },
            _ => track,
        };
        spatialWorking[trackKey] = track;
        RefreshDirty();
        UpdateSpatialSliderTexts();
        UpdateSpatialStatus();
        LayoutSpatialNodes();
        UpdateSpatialResetButton();
        UpdateSpatialAudio();
    }

    private void SetSpatialExpanded(bool expand, bool animate)
    {
        spatialExpanded = expand;
        spatialSyncing = true;
        try { SpatialFoldButton.IsChecked = expand; } finally { spatialSyncing = false; }
        UpdateSpatialFoldLabel();
        if (!animate)
        {
            SpatialBody.BeginAnimation(MaxHeightProperty, null);
            SpatialBody.BeginAnimation(OpacityProperty, null);
            SpatialBody.MaxHeight = expand ? double.PositiveInfinity : 0;
            SpatialBody.Opacity = expand ? 1 : 0;
            SpatialBody.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
            return;
        }
        if (expand)
        {
            SpatialBody.Visibility = Visibility.Visible;
            SpatialBody.BeginAnimation(MaxHeightProperty, null);
            SpatialBody.MaxHeight = double.PositiveInfinity;
            SpatialBody.UpdateLayout();
            double target = Math.Max(1, SpatialBody.ActualHeight);
            SpatialBody.MaxHeight = 0;
            var grow = new DoubleAnimation(0, target, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            };
            grow.Completed += (_, _) =>
            {
                if (!spatialExpanded) return;
                SpatialBody.BeginAnimation(MaxHeightProperty, null);
                SpatialBody.MaxHeight = double.PositiveInfinity;
                LayoutSpatialNodes();
            };
            SpatialBody.BeginAnimation(MaxHeightProperty, grow);
            SpatialBody.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)));
            Dispatcher.InvokeAsync(LayoutSpatialNodes, System.Windows.Threading.DispatcherPriority.Loaded);
        }
        else
        {
            double from = SpatialBody.ActualHeight;
            SpatialBody.BeginAnimation(MaxHeightProperty, null);
            SpatialBody.MaxHeight = from;
            var shrink = new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
            };
            shrink.Completed += (_, _) =>
            {
                if (spatialExpanded) return;
                SpatialBody.BeginAnimation(MaxHeightProperty, null);
                SpatialBody.Visibility = Visibility.Collapsed;
                SpatialBody.MaxHeight = 0;
            };
            SpatialBody.BeginAnimation(MaxHeightProperty, shrink);
            SpatialBody.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140)));
            KeepSpatialWindowOnScreen();
        }
    }

    private void KeepSpatialWindowOnScreen()
    {
        try
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero) return;
            var dpi = VisualTreeHelper.GetDpi(this);
            var area = Forms.Screen.FromHandle(handle).WorkingArea;
            double left = area.Left / dpi.DpiScaleX, top = area.Top / dpi.DpiScaleY;
            double right = area.Right / dpi.DpiScaleX, bottom = area.Bottom / dpi.DpiScaleY;
            if (ActualHeight >= bottom - top) { if (Top > top) Top = top; return; }
            if (Top + ActualHeight > bottom) Top = bottom - ActualHeight;
            if (Top < top) Top = top;
        }
        catch (Exception) { }
    }

    // ---- labels and state ------------------------------------------------

    private void UpdateSpatialLabels()
    {
        if (SpatialTitle is null) return;
        SpatialTitle.Text = Text("spatial.title");
        SpatialStageLabel.Text = Text("spatial.stage");
        SpatialListenerLabel.Text = Text("spatial.listener");
        SpatialTrackLabel.Text = Text("spatial.track");
        SpatialResetButton.Content = Text("spatial.resetPreset");
        SpatialEditHint.Text = Text("spatial.editHint");
        SpatialSwitch.ToolTip = Text("spatial.title");
        AutomationProperties.SetName(SpatialSwitch, Text("spatial.title"));
        UpdateSpatialFoldLabel();
        double chipWidth = 0;
        foreach (var chip in spatialChips)
        {
            string id = (string)chip.Tag;
            string name = Text(SpatialPresetNameKey(id));
            chip.Content = name;
            chip.ToolTip = Text("spatial.hint." + id);
            AutomationProperties.SetName(chip, name);
            var probe = new TextBlock { Text = name, FontSize = 11.5, FontFamily = this.FontFamily };
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            chipWidth = Math.Max(chipWidth, probe.DesiredSize.Width);
        }
        // Every preset button gets the same width, sized to the longest name of this language.
        chipWidth = Math.Ceiling(chipWidth) + 16;
        foreach (var chip in spatialChips) chip.Width = chipWidth;
        foreach (var item in spatialSliders)
        {
            string label = Text("spatial." + item.Key);
            item.Label.Text = label;
            item.Label.ToolTip = label;
            AutomationProperties.SetName(item.Slider, label);
        }
        UpdateSpatialUi();
    }

    private void UpdateSpatialFoldLabel()
    {
        if (SpatialFoldButton is null) return;
        string tip = Text(spatialExpanded ? "spatial.collapse" : "spatial.expand");
        SpatialFoldButton.ToolTip = tip;
        AutomationProperties.SetName(SpatialFoldButton, tip);
    }

    private void UpdateSpatialStatus()
    {
        if (SpatialStatus is null) return;
        string name = Text(SpatialPresetNameKey(spatialPreset));
        if (spatialDirty) name += " · " + Text("spatial.adjusted");
        string status;
        if (!spatialOn)
        {
            status = Text("spatial.off");
        }
        else
        {
            bool pending = !separate && !audio.SeparationRunning;
            status = pending ? name + " · " + Text("spatial.pending") : name;
        }
        SpatialStatus.Text = status;
        SpatialStatus.ToolTip = status;
    }

    private void UpdateSpatialResetButton()
    {
        if (SpatialResetButton is null) return;
        SpatialResetButton.IsEnabled = spatialDirty;
        SpatialResetButton.Opacity = spatialDirty ? 1 : 0.4;
    }

    private void UpdateSpatialUi()
    {
        if (SpatialSwitch is null) return;
        spatialSyncing = true;
        try
        {
            SpatialSwitch.IsChecked = spatialOn;
            SpatialFoldButton.IsChecked = spatialExpanded;
        }
        finally { spatialSyncing = false; }

        foreach (var chip in spatialChips)
        {
            string id = (string)chip.Tag;
            bool selected = id == spatialPreset;
            chip.Background = BrushFor(selected ? "Ink" : "Circle");
            chip.Foreground = BrushFor(selected ? "Panel" : "Ink");
        }

        UpdateSpatialStatus();
        UpdateSpatialResetButton();
        StyleSpatialNodes();
        LayoutSpatialNodes();
        UpdateSpatialSelectionUi();
        UpdateSpatialAudio();
    }

    private void RefreshSpatialTheme()
    {
        if (SpatialSwitch is null) return;
        foreach (var chip in spatialChips)
        {
            bool selected = (string)chip.Tag == spatialPreset;
            chip.Background = BrushFor(selected ? "Ink" : "Circle");
            chip.Foreground = BrushFor(selected ? "Panel" : "Ink");
        }
        StyleSpatialNodes();
        if (SpatialBackdrop is not null)
            SpatialBackdrop.ApplyTheme(ColorOf("Ink"), ColorOf("Accent"), ColorOf("PanelEdge"));
        SpatialMarks?.ApplyTheme();
    }

    private Color ColorOf(string key) => ((SolidColorBrush)BrushFor(key)).Color;

    private void UpdateSpatialSelectionUi()
    {
        bool hasSelection = spatialSelected >= 0 && spatialSelected < spatialNodes.Count;
        SpatialSliders.IsEnabled = hasSelection;
        SpatialSliders.Opacity = hasSelection ? 1 : 0.45;
        SpatialTrackButton.Content = hasSelection ? spatialNodes[spatialSelected].Title : Text("spatial.track");
        AutomationProperties.SetName(SpatialTrackButton, Text("spatial.track") + (hasSelection ? ": " + spatialNodes[spatialSelected].Title : ""));
        SpatialTrackButton.IsEnabled = spatialNodes.Count > 0;
        spatialSyncing = true;
        try
        {
            var track = SelectedTrack();
            foreach (var item in spatialSliders)
            {
                float value = item.Key switch
                {
                    "az" => track.Az,
                    "depth" => track.Depth,
                    "height" => track.Height,
                    "width" => track.Width,
                    "space" => track.Space,
                    _ => 0,
                };
                item.Slider.Value = Math.Clamp(value, item.Slider.Minimum, item.Slider.Maximum);
            }
        }
        finally { spatialSyncing = false; }
        UpdateSpatialSliderTexts();
        StyleSpatialNodes();
        UpdateSpatialMarks();
    }

    private void UpdateSpatialSliderTexts()
    {
        var track = SelectedTrack();
        foreach (var item in spatialSliders)
        {
            float value = item.Key switch
            {
                "az" => track.Az,
                "depth" => track.Depth,
                "height" => track.Height,
                "width" => track.Width,
                "space" => track.Space,
                _ => 0,
            };
            item.Value.Text = (int)Math.Round(value) + item.Suffix;
        }
    }

    // ---- sound field view ------------------------------------------------

    private void RebuildSpatialNodes()
    {
        if (SpatialField is null) return;
        SpatialField.Children.Clear();
        spatialNodes.Clear();
        var model = ModelCatalog.Current;
        int count = Math.Min(AudioMixer.StemSlots, model.Tracks.Length);
        for (int i = 0; i < count; i++)
        {
            string key = model.Tracks[i];
            string title = Text(TrackKey(i));
            var node = new SpatialNode { Key = key, Title = title };

            var ring = new Ellipse
            {
                Width = 25, Height = 25, Stroke = BrushFor("Accent"), StrokeThickness = 2,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed, IsHitTestVisible = false,
            };
            var body = new Ellipse
            {
                Width = 18, Height = 18, Fill = new SolidColorBrush(SpatialPalette.ColorFor(key)),
                Stroke = new SolidColorBrush(Color.FromArgb(0xB8, 255, 255, 255)), StrokeThickness = 1.4,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Effect = new DropShadowEffect { Color = Colors.Black, Direction = 270, ShadowDepth = 1.6, BlurRadius = 5, Opacity = 0.30 },
            };
            var disc = new Grid { Width = 26, Height = 24, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false };
            disc.Children.Add(body);
            disc.Children.Add(ring);
            node.Ring = ring;

            node.Label = new TextBlock
            {
                Text = title, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 0), IsHitTestVisible = false,
            };
            node.Label.SetResourceReference(TextBlock.ForegroundProperty, "Ink");

            var stack = new StackPanel();
            stack.Children.Add(disc);
            stack.Children.Add(node.Label);
            node.Root = new Border
            {
                Child = stack,
                Padding = new Thickness(4, 2, 4, 1),
                Cursor = Cursors.SizeAll,
                Background = Brushes.Transparent,
                Tag = node,
            };
            node.Root.MouseLeftButtonDown += SpatialNodeMouseDown;
            node.Root.MouseMove += SpatialNodeMouseMove;
            node.Root.MouseLeftButtonUp += SpatialNodeMouseUp;
            node.Root.LostMouseCapture += (_, _) => node.Dragging = false;
            AutomationProperties.SetName(node.Root, title);
            AutomationProperties.SetHelpText(node.Root, Text("spatial.editHint"));
            SpatialField.Children.Add(node.Root);
            spatialNodes.Add(node);
        }
        if (spatialSelected >= spatialNodes.Count || spatialSelected < -1) spatialSelected = spatialNodes.Count > 0 ? 0 : -1;
        if (spatialSelected < 0 && spatialNodes.Count > 0) spatialSelected = 0;
        StyleSpatialNodes();
        LayoutSpatialNodes();
        UpdateSpatialSelectionUi();
    }

    private void LayoutSpatialNodes()
    {
        if (SpatialField is null) return;
        double width = SpatialField.ActualWidth, height = SpatialField.ActualHeight;
        if (width <= 1 || height <= 1) { UpdateSpatialMarks(); return; }
        foreach (var node in spatialNodes)
        {
            if (node.Dragging) continue;
            node.Root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double nodeW = Math.Max(26, node.Root.DesiredSize.Width);
            var p = DisplayTrack(node.Key);
            var (x, y) = SpatialFieldGeometry.Point(p, width, height);
            x = Math.Clamp(x, nodeW / 2 + 2, width - nodeW / 2 - 2);
            y = Math.Clamp(y, SpatialDiscCenterY + 2, SpatialFieldGeometry.NearY(height));
            Canvas.SetLeft(node.Root, x - nodeW / 2);
            Canvas.SetTop(node.Root, y - SpatialDiscCenterY);
        }
        UpdateSpatialMarks();
    }

    private void UpdateSpatialMarks()
    {
        if (SpatialMarks is null) return;
        if (spatialNodes.Count == 0) { SpatialMarks.SetMarks(Array.Empty<SpatialMark>()); return; }
        var marks = new SpatialMark[spatialNodes.Count];
        for (int i = 0; i < spatialNodes.Count; i++)
        {
            var node = spatialNodes[i];
            marks[i] = new SpatialMark(node.Key, DisplayTrack(node.Key), i == spatialSelected);
        }
        SpatialMarks.SetMarks(marks);
    }

    private void StyleSpatialNodes()
    {
        if (SpatialField is null) return;
        for (int i = 0; i < spatialNodes.Count; i++)
        {
            var node = spatialNodes[i];
            bool selected = i == spatialSelected;
            node.Ring.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
            node.Label.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
            Panel.SetZIndex(node.Root, selected ? 2 : 1);
        }
    }

    private void SpatialFieldSizeChanged(object sender, SizeChangedEventArgs e)
    {
        LayoutSpatialNodes();
    }

    private void SpatialFieldClicked(object sender, MouseButtonEventArgs e)
    {
        // A click on the empty field clears the track selection; the discs themselves mark the
        // event handled in MouseDown so they never reach here.
        spatialSelected = -1;
        UpdateSpatialSelectionUi();
    }

    private Point NodeCenter(SpatialNode node)
    {
        double left = Canvas.GetLeft(node.Root), top = Canvas.GetTop(node.Root);
        if (double.IsNaN(left)) left = 0;
        if (double.IsNaN(top)) top = 0;
        return new Point(left + Math.Max(26, node.Root.ActualWidth) / 2, top + SpatialDiscCenterY);
    }

    private void SpatialNodeMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border border || border.Tag is not SpatialNode node) return;
        int index = spatialNodes.IndexOf(node);
        if (index < 0) return;
        if (e.ClickCount == 2)
        {
            ResetSpatialTrack(node.Key);
            e.Handled = true;
            return;
        }
        spatialSelected = index;
        if (e.LeftButton != MouseButtonState.Pressed) return;
        var pos = e.GetPosition(SpatialField);
        var center = NodeCenter(node);
        node.Grab = new Point(pos.X - center.X, pos.Y - center.Y);
        node.Dragging = true;
        border.CaptureMouse();
        UpdateSpatialSelectionUi();
        e.Handled = true;
    }

    private void SpatialNodeMouseMove(object sender, MouseEventArgs e)
    {
        if (sender is not Border border || border.Tag is not SpatialNode node || !node.Dragging) return;
        if (e.LeftButton != MouseButtonState.Pressed) return;
        double width = SpatialField.ActualWidth, height = SpatialField.ActualHeight;
        if (width <= 1 || height <= 1) return;
        double nodeW = Math.Max(26, node.Root.ActualWidth > 0 ? node.Root.ActualWidth : node.Root.DesiredSize.Width);
        var pos = e.GetPosition(SpatialField);
        double cx = Math.Clamp(pos.X - node.Grab.X, nodeW / 2 + 2, width - nodeW / 2 - 2);
        double nearY = SpatialFieldGeometry.NearY(height);
        double cy = Math.Clamp(pos.Y - node.Grab.Y, SpatialDiscCenterY + 2, nearY);
        double innerW = Math.Max(1, width - 2 * SpatialFieldGeometry.SidePad);
        float az = (float)Math.Round(Math.Clamp((cx - width / 2) / (innerW / 2) * 90.0, -90, 90));
        float depth = (float)Math.Round(Math.Clamp((1 - (cy - SpatialFieldGeometry.FarY) / Math.Max(1, nearY - SpatialFieldGeometry.FarY)) * 100.0, 0, 100));
        var track = WorkingTrack(node.Key);
        if (Math.Abs(track.Az - az) < 0.01f && Math.Abs(track.Depth - depth) < 0.01f) return;
        spatialWorking[node.Key] = track with { Az = az, Depth = depth };
        RefreshDirty();
        Canvas.SetLeft(node.Root, cx - nodeW / 2);
        Canvas.SetTop(node.Root, cy - SpatialDiscCenterY);
        UpdateSpatialSliderTexts();
        UpdateSpatialStatus();
        UpdateSpatialResetButton();
        spatialSyncing = true;
        try
        {
            if (spatialSliderByKey.TryGetValue("az", out var azSlider)) azSlider.Slider.Value = az;
            if (spatialSliderByKey.TryGetValue("depth", out var depthSlider)) depthSlider.Slider.Value = depth;
        }
        finally { spatialSyncing = false; }
        UpdateSpatialMarks();
        UpdateSpatialAudio();
        e.Handled = true;
    }

    private void SpatialNodeMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border border || border.Tag is not SpatialNode node) return;
        if (!node.Dragging) return;
        node.Dragging = false;
        if (border.IsMouseCaptured) border.ReleaseMouseCapture();
        LayoutSpatialNodes();
        e.Handled = true;
    }

    private void ResetSpatialTrack(string key)
    {
        spatialWorking[key] = BaseTrack(key);
        RefreshDirty();
        UpdateSpatialSelectionUi();
        UpdateSpatialStatus();
        UpdateSpatialResetButton();
        LayoutSpatialNodes();
        UpdateSpatialAudio();
    }

    // ---- settings ---------------------------------------------------------

    private void LoadSpatialSettings(bool on, string? preset)
    {
        spatialOn = on;
        bool valid = SpatialPresets.All.Any(p => p.Id == preset);
        spatialPreset = valid ? preset! : "wide";
        spatialSelected = -1;
        GenerateBase();
        spatialExpanded = false;
        SetSpatialExpanded(false, animate: false);
        foreach (var chip in spatialChips)
        {
            bool selected = (string)chip.Tag == spatialPreset;
            chip.Background = BrushFor(selected ? "Ink" : "Circle");
            chip.Foreground = BrushFor(selected ? "Panel" : "Ink");
        }
    }
}
