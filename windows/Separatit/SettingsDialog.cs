using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Separatit;

internal sealed class SettingsDialog : Window
{
    internal SettingsDialog(MixerWindow owner, string appearance, string language, bool tray)
    {
        Owner = owner;
        Title = owner.Text("settings");
        Width = 486;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        owner.Themed(this);
        Icon = owner.Icon;
        PreviewKeyDown += (_, args) => { if (args.Key == Key.Escape) Close(); };
        Build(owner, appearance, language, tray);
    }

    private void Build(MixerWindow owner, string appearance, string language, bool tray)
    {
        Title = owner.Text("settings");
        var body = new StackPanel { Margin = new Thickness(16, 4, 16, 14) };

        // ---------- performance card ----------
        var performanceCard = Card();
        performanceCard.Margin = new Thickness(0, 0, 0, 10);
        body.Children.Add(performanceCard);
        var perfStack = new StackPanel();
        performanceCard.Child = perfStack;

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(IconChip(GaugeIcon(), "AccentTint"));
        titleRow.Children.Add(new TextBlock
        {
            Text = owner.Text("performance"), FontSize = 13, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 0, 0)
        });
        perfStack.Children.Add(titleRow);

        EngineMode[] engineModes = [EngineMode.Automatic, EngineMode.Cpu, EngineMode.Gpu];
        int EngineIndex() => Math.Clamp((int)owner.Engine, 0, engineModes.Length - 1);
        var engine = new ComboBox
        {
            ItemsSource = new[] { owner.Text("automaticEngine"), "CPU", "GPU" },
            SelectedIndex = EngineIndex(),
            Style = (Style)owner.FindResource("SettingsSelect"),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetAutomationId(engine, "engineMode");
        AutomationProperties.SetName(engine, owner.Text("separationEngine"));

        // One quiet switch instead of four latency tiers: off picks the best tier for this machine,
        // on keeps the lighter power-saving tier.
        var powerRow = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        powerRow.ColumnDefinitions.Add(new ColumnDefinition());
        powerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var powerCopy = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
        string powerTitle = owner.Text("powerSavingMode");
        powerCopy.Children.Add(new TextBlock { Text = powerTitle, FontSize = 13, FontWeight = FontWeights.SemiBold });
        var powerNote = new TextBlock
        {
            Text = owner.Text("powerSavingNote"), FontSize = 11.5, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0), LineHeight = 17, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        powerNote.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
        powerCopy.Children.Add(powerNote);
        powerRow.Children.Add(powerCopy);
        var powerSwitch = new ToggleButton
        {
            Style = (Style)owner.FindResource("SpatialSwitch"),
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 0, 0)
        };
        AutomationProperties.SetName(powerSwitch, powerTitle);
        AutomationProperties.SetHelpText(powerSwitch, owner.Text("powerSavingNote"));
        Grid.SetColumn(powerSwitch, 1);
        powerRow.Children.Add(powerSwitch);
        perfStack.Children.Add(powerRow);

        perfStack.Children.Add(Rule(new Thickness(0, 13, 0, 11)));

        var engineRow = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(engine, Dock.Right);
        engineRow.Children.Add(engine);
        engineRow.Children.Add(new TextBlock
        {
            Text = owner.Text("separationEngine"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center
        });
        perfStack.Children.Add(engineRow);
        var engineHint = new TextBlock
        {
            Text = owner.Text("engineHint"), FontSize = 11.5, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0), LineHeight = 17, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        engineHint.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
        perfStack.Children.Add(engineHint);

        // CPU runs one fixed schedule, so the power switch stays greyed and off.
        void ApplyEngineState()
        {
            bool available = engine.SelectedIndex != (int)EngineMode.Cpu;
            powerCopy.Opacity = available ? 1 : 0.45;
            powerSwitch.IsEnabled = available;
            powerSwitch.IsChecked = available && owner.Tier == SeparationTier.PowerSaving;
        }

        powerSwitch.Click += async (_, _) =>
        {
            if (!powerSwitch.IsEnabled) return;
            var target = powerSwitch.IsChecked == true ? SeparationTier.PowerSaving : SeparationTier.Automatic;
            if (owner.Tier == target) return;
            powerSwitch.IsEnabled = false;
            engine.IsEnabled = false;
            try { await owner.SetTier(target); }
            finally { engine.IsEnabled = true; ApplyEngineState(); }
        };

        engine.SelectionChanged += async (_, _) =>
        {
            if (!engine.IsEnabled || engine.SelectedIndex < 0) return;
            engine.IsEnabled = false;
            powerSwitch.IsEnabled = false;
            try
            {
                await owner.SetEngine(engineModes[Math.Clamp(engine.SelectedIndex, 0, engineModes.Length - 1)]);
                engine.SelectedIndex = EngineIndex();
            }
            finally
            {
                engine.IsEnabled = true;
                ApplyEngineState();
            }
        };
        ApplyEngineState();

        // ---------- tray card ----------
        var trayCard = Card();
        trayCard.Margin = new Thickness(0, 0, 0, 10);
        body.Children.Add(trayCard);
        var trayGrid = new Grid();
        trayGrid.ColumnDefinitions.Add(new ColumnDefinition());
        trayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        trayGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        trayGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        trayGrid.Children.Add(new TextBlock
        {
            Text = owner.Text("tray"), FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center
        });
        var trayNote = new TextBlock
        {
            Text = owner.Text("trayNote"), FontSize = 11.5, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0), LineHeight = 17, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        trayNote.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
        Grid.SetRow(trayNote, 1);
        Grid.SetColumnSpan(trayNote, 2);
        trayGrid.Children.Add(trayNote);
        var traySwitch = new ToggleButton
        {
            Style = (Style)owner.FindResource("SpatialSwitch"), IsChecked = tray, VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(traySwitch, owner.Text("tray"));
        AutomationProperties.SetHelpText(traySwitch, owner.Text("trayNote"));
        Grid.SetColumn(traySwitch, 1);
        trayGrid.Children.Add(traySwitch);
        trayCard.Child = trayGrid;
        traySwitch.Click += (_, _) => owner.SetTray(tray = traySwitch.IsChecked == true);

        // ---------- audio routing and model license rows ----------
        var actions = Card();
        actions.Padding = new Thickness(0);
        actions.Margin = new Thickness(0, 0, 0, 4);
        body.Children.Add(actions);
        var actionsStack = new StackPanel();
        actions.Child = actionsStack;
        var routing = ActionRow(owner, RouteIcon(), owner.Text("audioRouting").TrimEnd('…', '.', ' '), null);
        routing.Click += async (_, _) => { Close(); await owner.PickIsolation(); };
        actionsStack.Children.Add(routing);
        actionsStack.Children.Add(Rule(new Thickness(16, 0, 16, 0)));
        var license = ActionRow(owner, LicenseIcon(), owner.Text("license.title"), null, "v" + ModelLicense.Version);
        license.Click += (_, _) => { Close(); owner.ShowModelLicense(); };
        actionsStack.Children.Add(license);

        // ---------- mobile apps and official website ----------
        var visit = new Button
        {
            Style = (Style)owner.FindResource("SettingsPromo"), Margin = new Thickness(0, 1, 0, 6),
            ToolTip = AboutDialog.WebsiteUrl
        };
        AutomationProperties.SetName(visit, owner.Text("about.mobile") + " www.korepocket.com");
        AutomationProperties.SetHelpText(visit, owner.Text("about.visitShort"));
        var visitGrid = new Grid();
        visitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        visitGrid.ColumnDefinitions.Add(new ColumnDefinition());
        visitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var phoneChip = new Border
        {
            Width = 32, Height = 32, CornerRadius = new CornerRadius(9), Child = PhoneIcon(),
            VerticalAlignment = VerticalAlignment.Center
        };
        phoneChip.SetResourceReference(Border.BackgroundProperty, "AccentTint");
        visitGrid.Children.Add(phoneChip);
        var visitCopy = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 10, 0) };
        var visitLine = new TextBlock
        {
            Text = owner.Text("about.mobile"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap,
            LineHeight = 18, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        visitLine.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
        visitCopy.Children.Add(visitLine);
        var visitDomain = new TextBlock
        {
            Text = "www.korepocket.com", FontSize = 12.5, FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 4, 0, 0)
        };
        visitDomain.SetResourceReference(TextBlock.ForegroundProperty, "AccentInk");
        visitCopy.Children.Add(visitDomain);
        Grid.SetColumn(visitCopy, 1);
        visitGrid.Children.Add(visitCopy);
        var visitGo = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var visitGoText = new TextBlock
        {
            Text = owner.Text("about.visitShort"), FontSize = 11.5, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };
        visitGoText.SetResourceReference(TextBlock.ForegroundProperty, "AccentInk");
        visitGo.Children.Add(visitGoText);
        var visitArrow = Stroke("AccentInk", 1.4, "M 2,10 L 10,2 M 3.5,2 H 10 V 8.5");
        visitArrow.Width = visitArrow.Height = 11;
        visitArrow.Stretch = Stretch.Uniform;
        visitArrow.VerticalAlignment = VerticalAlignment.Center;
        visitArrow.Margin = new Thickness(5, 0, 0, 0);
        visitGo.Children.Add(visitArrow);
        Grid.SetColumn(visitGo, 2);
        visitGrid.Children.Add(visitGo);
        visit.Content = visitGrid;
        visit.Click += async (_, _) => await owner.OpenLink(AboutDialog.WebsiteUrl);
        body.Children.Add(visit);

        // ---------- footer ----------
        var version = typeof(SettingsDialog).Assembly.GetName().Version;
        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 6, 0, 2)
        };
        footer.Children.Add(Logo(20));
        footer.Children.Add(new TextBlock
        {
            Text = "Kore Live", FontSize = 12.5, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0)
        });
        var versionText = new TextBlock
        {
            Text = owner.Text("settings.version") + " " + (version?.ToString(3) ?? ""),
            FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(7, 0, 0, 0)
        };
        versionText.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
        footer.Children.Add(versionText);
        body.Children.Add(footer);

        MaxHeight = SystemParameters.WorkArea.Height;
        Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    // ---------- building blocks shared with the routing dialog ----------

    internal static Border Card()
    {
        var card = new Border
        {
            CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 14, 16, 15),
            BorderThickness = new Thickness(1)
        };
        card.SetResourceReference(Border.BackgroundProperty, "Panel");
        card.SetResourceReference(Border.BorderBrushProperty, "PanelEdge");
        return card;
    }

    internal static Border Rule(Thickness margin)
    {
        var rule = new Border { Height = 1, Margin = margin };
        rule.SetResourceReference(Border.BackgroundProperty, "RowLine");
        return rule;
    }

    internal static Border IconChip(FrameworkElement icon, string backgroundKey, double size = 26)
    {
        var chip = new Border
        {
            Width = size, Height = size, CornerRadius = new CornerRadius(8), Child = icon,
            VerticalAlignment = VerticalAlignment.Center
        };
        chip.SetResourceReference(Border.BackgroundProperty, backgroundKey);
        return chip;
    }

    internal static Path Stroke(string brushKey, double thickness, string data)
    {
        var path = new Path
        {
            Data = Geometry.Parse(data), StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
        };
        path.SetResourceReference(Shape.StrokeProperty, brushKey);
        return path;
    }

    // Splits the numbered routing instructions into (number, text) pairs, keeping the translation intact.
    internal static IEnumerable<(string Number, string Text)> Steps(string instructions)
    {
        int index = 0;
        foreach (var raw in instructions.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            index++;
            string number = index.ToString();
            string text = raw;
            int dot = raw.IndexOf('.');
            if (dot is > 0 and <= 2 && int.TryParse(raw[..dot], out _))
            {
                number = raw[..dot];
                text = raw[(dot + 1)..].TrimStart();
            }
            yield return (number, text);
        }
    }

    // ---------- settings-only pieces ----------

    private Button ActionRow(MixerWindow owner, FrameworkElement icon, string title, string? key, string? trailing = null)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(IconChip(icon, "ActionIconBg"));
        var label = new TextBlock
        {
            Text = title, FontSize = 13, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0)
        };
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);
        var tail = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (trailing is not null)
        {
            var note = new TextBlock { Text = trailing, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 9, 0) };
            note.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            tail.Children.Add(note);
        }
        if (key is not null)
        {
            var cap = Keycap(key);
            cap.Margin = new Thickness(0, 0, 9, 0);
            tail.Children.Add(cap);
        }
        var chevron = new Path
        {
            Data = Geometry.Parse("M 0,0 L 3.6,4.2 L 0,8.4"), StrokeThickness = 1.5,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
            VerticalAlignment = VerticalAlignment.Center
        };
        chevron.SetResourceReference(Shape.StrokeProperty, "Secondary");
        tail.Children.Add(chevron);
        Grid.SetColumn(tail, 2);
        grid.Children.Add(tail);
        var button = new Button { Style = (Style)owner.FindResource("SettingsAction"), Content = grid };
        AutomationProperties.SetName(button, title);
        return button;
    }

    private static Border Keycap(string text)
    {
        var label = new TextBlock { Text = text, FontSize = 10.5, FontWeight = FontWeights.SemiBold, FontFamily = new FontFamily("Segoe UI") };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
        var cap = new Border
        {
            Child = label, CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 2, 6, 3),
            BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center
        };
        cap.SetResourceReference(Border.BackgroundProperty, "ChipBg");
        cap.SetResourceReference(Border.BorderBrushProperty, "ChipEdge");
        return cap;
    }

    // ---------- vector icons ----------

    private static Viewbox GaugeIcon()
    {
        var arc = Stroke("AccentInk", 1.7, "M 3.6,13.8 A 6.8,6.8 0 1 1 16.4,13.8");
        var needle = Stroke("AccentInk", 1.7, "M 10,11.5 L 13.2,7.4");
        var pivot = new Ellipse { Width = 3, Height = 3 };
        pivot.SetResourceReference(Shape.FillProperty, "AccentInk");
        Canvas.SetLeft(pivot, 8.5);
        Canvas.SetTop(pivot, 10);
        var canvas = new Canvas { Width = 20, Height = 20 };
        canvas.Children.Add(arc);
        canvas.Children.Add(needle);
        canvas.Children.Add(pivot);
        return new Viewbox { Width = 16, Height = 16, Child = canvas };
    }

    private static Viewbox RouteIcon()
    {
        var canvas = new Canvas { Width = 20, Height = 20 };
        canvas.Children.Add(Stroke("ActionIconInk", 1.6, "M 4,8 V 7 A 2,2 0 0 1 6,5 H 12"));
        canvas.Children.Add(Stroke("ActionIconInk", 1.6, "M 10.2,3.1 L 12.5,5 L 10.2,6.9"));
        canvas.Children.Add(Stroke("ActionIconInk", 1.6, "M 16,12 V 13 A 2,2 0 0 1 14,15 H 8"));
        canvas.Children.Add(Stroke("ActionIconInk", 1.6, "M 9.8,13.1 L 7.5,15 L 9.8,16.9"));
        return new Viewbox { Width = 15, Height = 15, Child = canvas };
    }

    private static Viewbox PhoneIcon()
    {
        var canvas = new Canvas { Width = 20, Height = 20 };
        canvas.Children.Add(Stroke("AccentInk", 1.6, "M 6.2,2.5 H 13.8 A 1.6,1.6 0 0 1 15.4,4.1 V 15.9 A 1.6,1.6 0 0 1 13.8,17.5 H 6.2 A 1.6,1.6 0 0 1 4.6,15.9 V 4.1 A 1.6,1.6 0 0 1 6.2,2.5 Z"));
        canvas.Children.Add(Stroke("AccentInk", 1.5, "M 8.5,14.8 H 11.5"));
        return new Viewbox { Width = 16, Height = 16, Child = canvas };
    }

    private static Viewbox LicenseIcon()
    {
        var canvas = new Canvas { Width = 20, Height = 20 };
        canvas.Children.Add(Stroke("ActionIconInk", 1.6, "M 5,2.5 H 12 L 15.5,6 V 17.5 H 5 Z"));
        canvas.Children.Add(Stroke("ActionIconInk", 1.6, "M 12,2.5 V 6 H 15.5"));
        canvas.Children.Add(Stroke("ActionIconInk", 1.4, "M 7.5,9 H 13"));
        canvas.Children.Add(Stroke("ActionIconInk", 1.4, "M 7.5,12 H 13"));
        canvas.Children.Add(Stroke("ActionIconInk", 1.4, "M 7.5,15 H 11"));
        return new Viewbox { Width = 15, Height = 15, Child = canvas };
    }

    // The mark used by the mobile apps (108-unit launcher viewport): a purple stem, the warm
    // upper arm for vocals and the cool lower arm for the backing track.
    internal static Viewbox Logo(double size)
    {
        var canvas = new Canvas { Width = 108, Height = 108 };
        canvas.Children.Add(new Border
        {
            Width = 108, Height = 108, CornerRadius = new CornerRadius(27),
            Background = new SolidColorBrush(Color.FromRgb(0x17, 0x14, 0x26))
        });
        canvas.Children.Add(MarkStroke("#8B7CFF", "M 36.75,26 L 36.75,82"));
        canvas.Children.Add(MarkStroke("#E1AB70", "M 41.25,54 L 74,26"));
        canvas.Children.Add(MarkStroke("#809FB2", "M 41.25,54 L 74,82"));
        return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
    }

    private static Path MarkStroke(string color, string data)
    {
        return new Path
        {
            Data = Geometry.Parse(data), StrokeThickness = 10,
            Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)),
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
        };
    }
}
