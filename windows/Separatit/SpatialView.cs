using System.Windows;
using System.Windows.Media;

namespace Separatit;

// Shared geometry of the top-down sound field: the stage sits across the top, the listener at
// the bottom centre, and every track maps its azimuth to X and its depth to Y (near is low).
internal static class SpatialFieldGeometry
{
    internal const double StageTop = 8;
    internal const double StageHeight = 20;
    internal const double FarY = SpatialField.FarY;
    internal const double NearGap = SpatialField.NearGap;
    internal const double SidePad = SpatialField.SidePad;
    internal const double ListenerRise = SpatialField.ListenerRise;

    internal static double NearY(double height) => height - NearGap;

    internal static (double X, double Y) Point(SpatialTrack p, double width, double height) =>
        SpatialField.Point(p, width, height);

    internal static Point Listener(double width, double height) => new(width / 2, height - ListenerRise);
}

internal static class SpatialPalette
{
    internal static Color ColorFor(string key) => key switch
    {
        "vocals" => Color.FromRgb(0x14, 0xB8, 0x5A),
        "bass" => Color.FromRgb(0x8B, 0x7C, 0xFF),
        "drums" => Color.FromRgb(0xF2, 0xA8, 0x0A),
        "other" => Color.FromRgb(0x80, 0x9F, 0xB2),
        "electric_guitar" => Color.FromRgb(0xE1, 0x5B, 0x64),
        "acoustic_guitar" => Color.FromRgb(0x2B, 0xB6, 0xC9),
        "piano" => Color.FromRgb(0xB7, 0x79, 0x1F),
        "instrument" => Color.FromRgb(0x8B, 0x7C, 0xFF),
        "backing" => Color.FromRgb(0x80, 0x9F, 0xB2),
        _ => Color.FromRgb(0x80, 0x9F, 0xB2),
    };

    internal static Color WithAlpha(Color c, double a) =>
        Color.FromArgb((byte)Math.Clamp(a * 255.0, 0, 255), c.R, c.G, c.B);
}

// The quiet backdrop of the map: a stage bar at the top, depth arcs radiating from the listener
// at the bottom centre, and the listener mark itself.
internal sealed class SpatialBackdrop : FrameworkElement
{
    private Color ink = Color.FromRgb(0x1C, 0x25, 0x30);
    private Color accent = Color.FromRgb(0x14, 0xB8, 0x5A);
    private Color edge = Color.FromRgb(0xDC, 0xE2, 0xE8);

    internal void ApplyTheme(Color inkColor, Color accentColor, Color edgeColor)
    {
        ink = inkColor; accent = accentColor; edge = edgeColor;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 80 || h < 120) return;

        // Stage bar across the top.
        double stageW = Math.Min(w - 60, 300);
        double sx = (w - stageW) / 2;
        var stage = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
        stage.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(ink, 0.07), 0));
        stage.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(ink, 0.17), 0.5));
        stage.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(ink, 0.07), 1));
        stage.Freeze();
        var stagePen = new Pen(new SolidColorBrush(SpatialPalette.WithAlpha(ink, 0.26)), 1);
        stagePen.Freeze();
        dc.DrawRoundedRectangle(stage, stagePen,
            new Rect(sx, SpatialFieldGeometry.StageTop, stageW, SpatialFieldGeometry.StageHeight), 10, 10);

        var listener = SpatialFieldGeometry.Listener(w, h);

        // Depth rings centred on the listener.
        var ringPen = new Pen(new SolidColorBrush(SpatialPalette.WithAlpha(ink, 0.13)), 1) { DashStyle = new DashStyle([1.5, 3.5], 0) };
        ringPen.Freeze();
        double near = SpatialFieldGeometry.NearY(h);
        foreach (double y in new[] { near, (near + SpatialFieldGeometry.FarY) / 2, SpatialFieldGeometry.FarY + 6 })
        {
            double r = listener.Y - y;
            if (r < 30 || r > Math.Max(w, h)) continue;
            dc.DrawGeometry(null, ringPen, Arc(listener, r, 194, 346));
        }

        // Centre line from the listener to the stage.
        var axisPen = new Pen(new SolidColorBrush(SpatialPalette.WithAlpha(ink, 0.16)), 1) { DashStyle = new DashStyle([2, 4], 0) };
        axisPen.Freeze();
        dc.DrawLine(axisPen, new Point(listener.X, SpatialFieldGeometry.StageTop + SpatialFieldGeometry.StageHeight + 4),
            new Point(listener.X, listener.Y - 34));

        // Listener mark: shoulders, head, and two sound arcs opening toward the stage.
        var shoulders = new SolidColorBrush(SpatialPalette.WithAlpha(ink, 0.26));
        shoulders.Freeze();
        dc.DrawEllipse(shoulders, null, new Point(listener.X, listener.Y + 4), 15, 8);
        var head = new SolidColorBrush(SpatialPalette.WithAlpha(ink, 0.9));
        head.Freeze();
        dc.DrawEllipse(head, null, new Point(listener.X, listener.Y - 2), 6.2, 6.2);

        var wavePen = new Pen(new SolidColorBrush(SpatialPalette.WithAlpha(accent, 0.55)), 1.5)
        { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        wavePen.Freeze();
        var waveCentre = new Point(listener.X, listener.Y - 2);
        dc.DrawGeometry(null, wavePen, Arc(waveCentre, 25, 238, 302));
        dc.DrawGeometry(null, wavePen, Arc(waveCentre, 35, 244, 296));
    }

    internal static StreamGeometry Arc(Point centre, double radius, double startDeg, double endDeg)
    {
        double a0 = startDeg * Math.PI / 180, a1 = endDeg * Math.PI / 180;
        var start = new Point(centre.X + radius * Math.Cos(a0), centre.Y + radius * Math.Sin(a0));
        var end = new Point(centre.X + radius * Math.Cos(a1), centre.Y + radius * Math.Sin(a1));
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(start, false, false);
            ctx.ArcTo(end, new Size(radius, radius), 0, Math.Abs(endDeg - startDeg) > 180, SweepDirection.Clockwise, true, false);
        }
        geo.Freeze();
        return geo;
    }
}

internal readonly record struct SpatialMark(string Key, SpatialTrack Track, bool Selected);

// Draws the per-track overlays under the draggable discs. Each disc stays a plain circle so the
// map reads at a glance; the three continuous controls are shown around it:
//   width - a horizontal span with end ticks that opens out to both sides;
//   height - a vertical stem with a cap rising from the disc;
//   space - a soft halo with an expanding ripple ring.
internal sealed class SpatialMarks : FrameworkElement
{
    private IReadOnlyList<SpatialMark> marks = Array.Empty<SpatialMark>();

    internal void SetMarks(IReadOnlyList<SpatialMark> next)
    {
        marks = next;
        InvalidateVisual();
    }

    internal void ApplyTheme() => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 80 || h < 120) return;

        foreach (var mark in marks)
        {
            var p = mark.Track;
            var (x, y) = SpatialFieldGeometry.Point(p, w, h);
            Color c = SpatialPalette.ColorFor(mark.Key);
            double depth = Math.Clamp(p.Depth, 0f, 100f) / 100.0;
            double height = Math.Clamp(p.Height, 0f, 100f) / 100.0;
            double width = Math.Clamp(p.Width, 0f, 200f) / 100.0;
            double space = Math.Clamp(p.Space, 0f, 100f) / 100.0;
            double scale = 1.0 - 0.10 * depth;
            double fade = 1.0 - 0.16 * depth;
            double boost = mark.Selected ? 1.35 : 1.0;

            // Space: soft halo plus a ripple ring that opens with the amount.
            if (space > 0.01)
            {
                double glowR = (15 + 30 * space) * scale;
                var glow = new RadialGradientBrush { GradientOrigin = new Point(0.5, 0.5), Center = new Point(0.5, 0.5), RadiusX = 0.5, RadiusY = 0.5 };
                double a0 = Math.Min(0.6, (0.10 + 0.34 * space) * fade * boost);
                glow.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(c, a0), 0.0));
                glow.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(c, a0 * 0.42), 0.55));
                glow.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(c, 0), 1.0));
                glow.Freeze();
                dc.DrawEllipse(glow, null, new Point(x, y), glowR, glowR);
                if (space > 0.05)
                {
                    double rr = (12.5 + 22 * space) * scale;
                    var ringPen = new Pen(new SolidColorBrush(SpatialPalette.WithAlpha(c, Math.Min(0.7, (0.15 + 0.36 * space) * fade * boost))), 1.1);
                    ringPen.Freeze();
                    dc.DrawEllipse(null, ringPen, new Point(x, y), rr, rr);
                }
            }

            // Width: horizontal span, fading out at both tips with small end ticks.
            double half = width * 26.0 * scale * (mark.Selected ? 1.06 : 1.0);
            if (width > 0.02 && half > 10.5)
            {
                var brush = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
                double a = Math.Min(0.78, 0.44 * fade * boost);
                brush.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(c, 0.0), 0.0));
                brush.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(c, a), 0.20));
                brush.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(c, a), 0.80));
                brush.GradientStops.Add(new GradientStop(SpatialPalette.WithAlpha(c, 0.0), 1.0));
                brush.Freeze();
                var wingPen = new Pen(brush, 3.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                wingPen.Freeze();
                dc.DrawLine(wingPen, new Point(x - half, y), new Point(x + half, y));

                var tickPen = new Pen(new SolidColorBrush(SpatialPalette.WithAlpha(c, Math.Min(0.9, 0.62 * fade * boost))), 1.5)
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                tickPen.Freeze();
                dc.DrawLine(tickPen, new Point(x - half, y - 3.6), new Point(x - half, y + 3.6));
                dc.DrawLine(tickPen, new Point(x + half, y - 3.6), new Point(x + half, y + 3.6));
            }

            // Height: vertical stem with a cap, lifting off the disc.
            if (height > 0.01)
            {
                double lift = 24.0 * height * scale * (mark.Selected ? 1.08 : 1.0);
                var stemBrush = new SolidColorBrush(SpatialPalette.WithAlpha(c, Math.Min(0.95, 0.82 * fade * boost)));
                stemBrush.Freeze();
                var stemPen = new Pen(stemBrush, 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                stemPen.Freeze();
                double y0 = y - 10.5 * scale;
                double y1 = Math.Max(SpatialFieldGeometry.StageTop + SpatialFieldGeometry.StageHeight + 2, y0 - lift);
                dc.DrawLine(stemPen, new Point(x, y0), new Point(x, y1));
                dc.DrawEllipse(stemBrush, null, new Point(x, y1), 3.0, 3.0);
            }
        }
    }
}
