using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Separatit;

// Small shared pieces for the redesigned About and model-license dialogs.
internal static class DialogUi
{
    // A text label followed by a right arrow that inherits the host button's Foreground.
    internal static StackPanel ArrowLabel(string text, double arrow = 11, double gap = 6)
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        var icon = new Path
        {
            Data = Geometry.Parse("M 1.5,5.5 H 8.5 M 5.5,2.5 8.5,5.5 5.5,8.5"),
            Width = arrow, Height = arrow, Stretch = Stretch.Uniform,
            StrokeThickness = 1.8, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(gap, 1, 0, 0)
        };
        icon.SetBinding(Shape.StrokeProperty, new Binding("Foreground")
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1)
        });
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(label);
        panel.Children.Add(icon);
        return panel;
    }

    // A stroked vector icon on a square canvas, tinted by a dynamic brush.
    internal static Viewbox Glyph(string brushKey, double size, double thickness, double canvas, params string[] paths)
    {
        var surface = new Canvas { Width = canvas, Height = canvas };
        foreach (string data in paths)
        {
            var path = new Path
            {
                Data = Geometry.Parse(data), StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            };
            path.SetResourceReference(Shape.StrokeProperty, brushKey);
            surface.Children.Add(path);
        }
        return new Viewbox { Width = size, Height = size, Child = surface, VerticalAlignment = VerticalAlignment.Center };
    }
}
