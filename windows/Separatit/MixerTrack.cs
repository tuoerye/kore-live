using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Separatit;

internal sealed class TrackLevel
{
    internal int Volume { get; private set; } = 100;
    internal bool Muted { get; private set; }
    internal bool Solo { get; private set; }
    internal event Action? Changed;
    internal void Set(int volume, bool muted) => Set(volume, muted, Solo);
    internal void Set(int volume, bool muted, bool solo)
    {
        if (volume == Volume && muted == Muted && solo == Solo) return;
        Volume = volume;
        Muted = muted;
        Solo = solo;
        Changed?.Invoke();
    }
    internal void SetSolo(bool solo) => Set(Volume, Muted, solo);
    internal void Reset() => Set(100, false, false);
}

internal sealed class MixerTrack
{
    private readonly MixerWindow window;
    private readonly TrackLevel level;
    private readonly int? index;
    private readonly Slider fader;
    private readonly TextBlock label;
    private readonly TextBlock percentage;
    private readonly Button mute;
    private readonly Button? solo;
    internal Button MuteButton => mute;
    internal Button? SoloButton => solo;
    private bool rendering;
    private bool dimmed;
    private static readonly Brush SoloInk = new SolidColorBrush(Color.FromRgb(0x1C, 0x25, 0x30));

    internal Grid Row { get; }
    internal Border? Divider { get; }
    internal TrackMeter Meter { get; }

    internal MixerTrack(MixerWindow window, string name, int? index, TrackLevel level)
    {
        this.window = window;
        this.level = level;
        this.index = index;
        Row = new Grid { Height = 42 };
        foreach (var width in new[] { new GridLength(150), new GridLength(1, GridUnitType.Star), new GridLength(42), new GridLength(30), new GridLength(30) })
            Row.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        if (index is not null)
        {
            Divider = new Border { Height = 1, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false,
                Visibility = Visibility.Collapsed };
            Divider.SetResourceReference(Border.BackgroundProperty, "RowLine");
            Grid.SetColumnSpan(Divider, 5);
            Row.Children.Add(Divider);
        }

        label = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        if (index is null) label.FontWeight = FontWeights.SemiBold;
        At(label, 0);
        var assembly = new Grid { Height = 37 };
        fader = new Slider { Value = 100, Style = (Style)window.FindResource("GainSlider"), Height = 25, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(fader, name + " volume");
        if (index is null)
        {
            fader.Maximum = 100;
            AutomationProperties.SetAutomationId(fader, "masterVolume");
        }
        fader.SmallChange = 1;
        fader.LargeChange = 10;
        bool dragging = false;
        fader.AddHandler(System.Windows.Controls.Primitives.Thumb.DragStartedEvent, new System.Windows.Controls.Primitives.DragStartedEventHandler((_, _) => dragging = true));
        fader.AddHandler(System.Windows.Controls.Primitives.Thumb.DragCompletedEvent, new System.Windows.Controls.Primitives.DragCompletedEventHandler((_, _) => dragging = false));
        fader.ValueChanged += (_, _) =>
        {
            if (rendering) return;
            int value = dragging && Math.Abs(fader.Value - 100) < 2 ? 100 : (int)Math.Round(fader.Value);
            level.Set(value, level.Muted);
            if (dragging && value == 100 && fader.Value != 100) fader.Value = 100;
        };
        fader.MouseDoubleClick += (_, e) => { fader.Value = 100; e.Handled = true; };
        assembly.Children.Add(fader);
        Meter = new TrackMeter { Height = 4, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };
        if (index is not null) assembly.Children.Add(Meter);
        At(assembly, 1);
        percentage = new TextBlock { FontSize = 12, Width = 34, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        At(percentage, 2);
        mute = new Button { Style = (Style)window.FindResource("MixerKey"), Content = "M" };
        mute.Click += (_, _) => ToggleMute();
        if (index is null) AutomationProperties.SetAutomationId(mute, "masterMute");
        At(mute, 3);
        if (index is not null && index < AudioMixer.StemSlots)
        {
            solo = new Button { Style = (Style)window.FindResource("MixerKey"), Content = "S" };
            solo.Click += (_, _) => ToggleSolo();
            At(solo, 4);
        }
        level.Changed += Render;
        ApplyTheme();
    }

    internal void ApplyTheme()
    {
        Meter.Idle = window.BrushFor("MeterIdle");
        Meter.InvalidateVisual();
        Render();
    }

    internal void Translate(string title)
    {
        label.Text = title;
        label.ToolTip = title;
        fader.ToolTip = window.Text("sliderHelp");
        AutomationProperties.SetName(fader, index is null ? title : window.Text("volume", title));
        Render();
    }

    internal void ToggleMute() => level.Set(level.Volume, !level.Muted, level.Solo);
    internal void ToggleSolo() => level.Set(level.Volume, level.Muted, !level.Solo);
    internal void ClearSolo() => level.SetSolo(false);
    internal void Reset() => level.Reset();

    internal void SetDimmed(bool value)
    {
        if (dimmed == value) return;
        dimmed = value;
        Render();
    }

    internal void ShowDivider(bool show)
    {
        if (Divider is not null) Divider.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Render()
    {
        bool muted = level.Muted, soloed = level.Solo;
        int value = level.Volume;
        rendering = true;
        fader.Value = value;
        rendering = false;
        fader.Tag = muted;
        AutomationProperties.SetHelpText(fader, $"{value}%");
        percentage.Text = $"{value}%";
        percentage.Foreground = window.BrushFor("Secondary");
        label.Foreground = window.BrushFor(muted || dimmed ? "Secondary" : "Ink");
        fader.Foreground = window.BrushFor(muted || dimmed ? "Rail" : "Ink");
        StyleKey(mute, muted, "Record", Brushes.White);
        AutomationProperties.SetName(mute, window.Text(muted ? "unmute" : "mute", label.Text));
        mute.ToolTip = AutomationProperties.GetName(mute) + (index is null ? "" : $" (Ctrl+{index + 1})");
        if (solo is not null)
        {
            StyleKey(solo, soloed, "Solo", SoloInk);
            AutomationProperties.SetName(solo, window.Text(soloed ? "unsolo" : "solo", label.Text));
            solo.ToolTip = AutomationProperties.GetName(solo);
        }
    }

    private void StyleKey(Button button, bool on, string activeKey, Brush activeInk)
    {
        button.Background = window.BrushFor(on ? activeKey : "Circle");
        button.BorderBrush = window.BrushFor(on ? (activeKey == "Solo" ? "SoloEdge" : activeKey) : "PanelEdge");
        button.Foreground = on ? activeInk : window.BrushFor("Secondary");
    }

    private void At(UIElement element, int column) { Grid.SetColumn(element, column); Row.Children.Add(element); }
}

internal sealed class TrackMeter : FrameworkElement
{
    // The quietest level shown. Full scale, 0 dBFS, fills the meter.
    private const double Floor = -48;
    // Falls at 40 dB a second, as on the Mac.
    private const double ReleasePerSecond = 40 / -Floor;

    // A DAW-style meter ramp: green through the working range, warming to lime, yellow and
    // finally red only near full scale.
    private static readonly (double At, byte R, byte G, byte B)[] Ramp =
    [
        (0.00, 0x15, 0x80, 0x3D),
        (0.50, 0x22, 0xC5, 0x5E),
        (0.78, 0x4A, 0xDE, 0x80),
        (0.88, 0xA3, 0xE6, 0x35),
        (0.93, 0xFA, 0xCC, 0x15),
        (0.98, 0xEF, 0x44, 0x44),
    ];

    internal Brush Idle { get; set; } = Brushes.LightGray;
    private double value;
    private long lastUpdate;
    private double brushWidth = -1;
    private Brush[]? brushes;

    private static Color RampColor(double position)
    {
        double at = Math.Clamp(position, 0, 1);
        for (int i = Ramp.Length - 1; i > 0; i--)
        {
            if (at < Ramp[i - 1].At) continue;
            var (a, b) = (Ramp[i - 1], Ramp[i]);
            double t = Math.Clamp((at - a.At) / (b.At - a.At), 0, 1);
            return Color.FromRgb((byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t), (byte)Math.Round(a.B + (b.B - a.B) * t));
        }
        return Color.FromRgb(Ramp[0].R, Ramp[0].G, Ramp[0].B);
    }

    // Each segment keeps the colour of its own place on the bar, so the colour shows the level,
    // not how long the bar happens to be lit.
    private Brush[] SegmentBrushes(double width, int segments)
    {
        if (brushes is not null && brushes.Length == segments && brushWidth == width) return brushes;
        brushWidth = width;
        brushes = new Brush[segments];
        for (int i = 0; i < segments; i++)
        {
            var brush = new SolidColorBrush(RampColor((i * 4 + 1) / width));
            brush.Freeze();
            brushes[i] = brush;
        }
        return brushes;
    }

    // Rises at once and falls at a steady rate in decibels.
    internal void Update(float peak)
    {
        long now = Stopwatch.GetTimestamp();
        double elapsed = lastUpdate == 0 ? 0 : (double)(now - lastUpdate) / Stopwatch.Frequency;
        lastUpdate = now;
        double target = Math.Clamp((20 * Math.Log10(Math.Max(peak, .0001f)) - Floor) / -Floor, 0, 1);
        double next = Math.Max(target, Math.Max(0, value - ReleasePerSecond * elapsed));
        if (Math.Abs(value - next) < .002) return;
        value = next;
        InvalidateVisual();
    }

    internal void Reset()
    {
        lastUpdate = 0;
        if (value == 0) return;
        value = 0;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        int segments = Math.Max(1, (int)((ActualWidth + 2) / 4));
        var ramp = SegmentBrushes(ActualWidth, segments);
        double lit = value * segments;
        for (int i = 0; i < segments; i++)
            context.DrawRoundedRectangle(i < lit ? ramp[i] : Idle, null, new Rect(i * 4, 0, 2, ActualHeight), 1, 1);
    }
}

// A faint green dot that lights when the source has audio.
internal sealed class VolumeLight : FrameworkElement
{
    private const float SignalThreshold = .0003f;
    private const double LitOpacity = .35;

    public VolumeLight() => Opacity = 0;

    internal Brush Lit { get; set; } = Brushes.LimeGreen;

    internal void Update(float peak) => Opacity = float.IsFinite(peak) && peak >= SignalThreshold ? LitOpacity : 0;

    protected override void OnRender(DrawingContext context)
    {
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        double radius = Math.Min(ActualWidth, ActualHeight) / 2;
        context.DrawEllipse(Lit, null, center, radius, radius);
    }
}
