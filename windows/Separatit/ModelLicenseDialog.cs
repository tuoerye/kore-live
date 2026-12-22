using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Separatit;

// The community model license, laid out as a clean reader ("Reader" direction):
// title block, three key-fact cells, a hairline reading progress bar, the formatted
// agreement with a warm-noticed callout, and a footer whose ivory primary button
// unlocks only once the reader has scrolled to the bottom.
internal sealed class ModelLicenseDialog : Window
{
    private readonly bool requireAcceptance;
    private readonly MixerWindow owner;
    private readonly string language;
    private readonly ScrollViewer bodyScroll;
    private readonly ScrollBar vbar;
    private readonly Button agreeButton;
    private readonly Border hintDot;
    private readonly Path hintArrow;
    private readonly TextBlock hintText;
    private readonly Border progressTrack;
    private readonly Border progressFill;
    private ScrollContentPresenter? presenter;
    private bool atEnd;
    private bool syncingBar;

    internal ModelLicenseDialog(MixerWindow owner, bool requireAcceptance, Window? dialogOwner = null)
    {
        this.owner = owner;
        this.requireAcceptance = requireAcceptance;
        this.language = owner.LanguageCode;
        Owner = dialogOwner ?? owner;
        Title = Text("license.title");
        // Never wider than the main mixer window.
        Width = Math.Min(600, owner.Width);
        MaxWidth = owner.Width;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        owner.Themed(this);
        Icon = owner.Icon;
        SetResourceReference(BackgroundProperty, "DlgBgLicense");
        TitleBar.Apply(this, owner.DarkTheme, ((SolidColorBrush)owner.BrushFor("DlgBgLicense")).Color);

        var root = new StackPanel();
        if (language == "ar") root.FlowDirection = FlowDirection.RightToLeft;

        // ---------- title block ----------
        var head = new Grid { Margin = new Thickness(24, 19, 24, 0) };
        head.ColumnDefinitions.Add(new ColumnDefinition());
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titles = new StackPanel();
        var title = new TextBlock { Text = Text("license.title"), FontSize = 17, FontWeight = FontWeights.SemiBold };
        title.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        titles.Children.Add(title);
        var meta = new TextBlock
        {
            Text = Text("license.readerMeta"), FontSize = 11, Margin = new Thickness(0, 4, 12, 0),
            TextWrapping = TextWrapping.Wrap, LineHeight = 17, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        meta.SetResourceReference(TextBlock.ForegroundProperty, "DlgMuted");
        titles.Children.Add(meta);
        head.Children.Add(titles);

        var vpill = new Border
        {
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 3, 8, 4), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(6, 1, 0, 0)
        };
        vpill.SetResourceReference(Border.BackgroundProperty, "DlgWarmTint");
        vpill.SetResourceReference(Border.BorderBrushProperty, "DlgWarmEdge");
        var vtext = new TextBlock { Text = "v" + ModelLicense.Version, FontSize = 11, FontWeight = FontWeights.SemiBold };
        vtext.SetResourceReference(TextBlock.ForegroundProperty, "DlgWarm");
        vpill.Child = vtext;
        Grid.SetColumn(vpill, 1);
        head.Children.Add(vpill);
        root.Children.Add(head);

        // ---------- key facts ----------
        var facts = new Border
        {
            CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(1),
            Margin = new Thickness(24, 14, 24, 0)
        };
        facts.SetResourceReference(Border.BackgroundProperty, "DlgCard");
        facts.SetResourceReference(Border.BorderBrushProperty, "DlgCardEdge");
        var factGrid = new Grid();
        for (int c = 0; c < 3; c++) factGrid.ColumnDefinitions.Add(new ColumnDefinition());
        string[][] cells =
        [
            ["DlgViolet", "license.fact.personal", "license.fact.personalValue"],
            ["DlgWarm", "license.fact.commercial", "license.fact.commercialValue"],
            ["DlgBlue", "license.fact.code", "license.fact.codeValue"]
        ];
        for (int c = 0; c < 3; c++)
        {
            if (c > 0)
            {
                var divider = new Border { Width = 1, HorizontalAlignment = HorizontalAlignment.Left };
                divider.SetResourceReference(Border.BackgroundProperty, "DlgLineSoft");
                Grid.SetColumn(divider, c);
                factGrid.Children.Add(divider);
            }
            var cell = BuildFact(cells[c][0], cells[c][1], cells[c][2]);
            Grid.SetColumn(cell, c);
            factGrid.Children.Add(cell);
        }
        facts.Child = factGrid;
        root.Children.Add(facts);

        // ---------- reading progress hairline ----------
        progressTrack = new Border
        {
            Height = 2, Margin = new Thickness(24, 15, 24, 0), CornerRadius = new CornerRadius(1)
        };
        progressTrack.SetResourceReference(Border.BackgroundProperty, "DlgTrack");
        progressFill = new Border
        {
            Width = 0, HorizontalAlignment = HorizontalAlignment.Left,
            CornerRadius = new CornerRadius(1), Background = ProgressBrush(owner)
        };
        progressTrack.Child = progressFill;
        progressTrack.SizeChanged += (_, _) => UpdateScrollState();
        root.Children.Add(progressTrack);

        // ---------- agreement body ----------
        var bodyGrid = new Grid { Height = 305, Margin = new Thickness(24, 15, 18, 8) };
        bodyGrid.ColumnDefinitions.Add(new ColumnDefinition());
        bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bodyScroll = new ScrollViewer
        {
            Content = BuildDocument(), VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = true,
            FocusVisualStyle = null, Padding = new Thickness(0), CanContentScroll = false,
            Background = Brushes.Transparent, Margin = new Thickness(0, 0, 8, 0)
        };
        AutomationProperties.SetName(bodyScroll, Text("license.title"));
        bodyScroll.PreviewMouseDown += (_, _) => bodyScroll.Focus();
        bodyScroll.PreviewKeyDown += BodyKeyDown;
        bodyScroll.PreviewMouseWheel += (_, _) => Dispatcher.BeginInvoke(UpdateScrollState, DispatcherPriority.Input);
        bodyScroll.SizeChanged += (_, _) => UpdateScrollState();
        bodyGrid.Children.Add(bodyScroll);

        vbar = new ScrollBar
        {
            Orientation = Orientation.Vertical, Width = 6, Minimum = 0, SmallChange = 36,
            LargeChange = 280, Focusable = false, Style = (Style)FindResource("SlimScrollBar"),
            Margin = new Thickness(6, 0, 0, 0), Visibility = Visibility.Collapsed
        };
        AutomationProperties.SetName(vbar, Text("license.title"));
        vbar.ValueChanged += (_, _) =>
        {
            if (syncingBar || presenter is null) return;
            ((IScrollInfo)presenter).SetVerticalOffset(Math.Clamp(vbar.Value, 0, MaxOffset));
            UpdateScrollState();
        };
        Grid.SetColumn(vbar, 1);
        bodyGrid.Children.Add(vbar);
        root.Children.Add(bodyGrid);

        // ---------- footer ----------
        var foot = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(24, 11, 24, 13) };
        foot.SetResourceReference(Border.BorderBrushProperty, "DlgLineSoft");
        var footGrid = new Grid();
        footGrid.ColumnDefinitions.Add(new ColumnDefinition());
        footGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var hint = new StackPanel
        {
            Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center,
            Visibility = requireAcceptance ? Visibility.Visible : Visibility.Collapsed
        };
        hintDot = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1) };
        hintDot.SetResourceReference(Border.BorderBrushProperty, "DlgLine");
        hintArrow = new Path
        {
            Data = Geometry.Parse("M 5,1.8 V 8.4 M 2.1,5.7 5,8.6 7.9,5.7"), StrokeThickness = 1.7,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
            Width = 10, Height = 10, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        hintArrow.SetResourceReference(Shape.StrokeProperty, "DlgSubtle");
        hintDot.Child = hintArrow;
        hint.Children.Add(hintDot);
        hintText = new TextBlock
        {
            Text = requireAcceptance ? Text("license.hint") : Text("license.meta"),
            FontSize = 11.5, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
        };
        hintText.SetResourceReference(TextBlock.ForegroundProperty, "DlgMuted");
        hint.Children.Add(hintText);
        footGrid.Children.Add(hint);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (requireAcceptance)
        {
            var decline = new Button
            {
                Content = Text("license.decline"), Style = (Style)FindResource("DlgGhost"), Margin = new Thickness(0, 0, 4, 0)
            };
            AutomationProperties.SetName(decline, Text("license.decline"));
            decline.Click += (_, _) => Close();
            actions.Children.Add(decline);

            agreeButton = new Button
            {
                Content = DialogUi.ArrowLabel(Text("license.agree"), 11, 7),
                Style = (Style)FindResource("PaperPill"), IsEnabled = false
            };
            AutomationProperties.SetName(agreeButton, Text("license.agree"));
            agreeButton.Click += (_, _) => DialogResult = true;
            actions.Children.Add(agreeButton);
        }
        else
        {
            agreeButton = new Button { Visibility = Visibility.Collapsed };
            var close = new Button { Content = Text("license.close"), Style = (Style)FindResource("DlgGhost") };
            AutomationProperties.SetName(close, Text("license.close"));
            close.Click += (_, _) => Close();
            actions.Children.Add(close);
        }
        Grid.SetColumn(actions, 1);
        footGrid.Children.Add(actions);
        foot.Child = footGrid;
        root.Children.Add(foot);

        MaxHeight = SystemParameters.WorkArea.Height;
        Content = root;

        PreviewKeyDown += (_, e) =>
        {
            if (!requireAcceptance && e.Key == Key.Escape) Close();
        };
        Loaded += (_, _) => Dispatcher.BeginInvoke(InitialiseScroll, DispatcherPriority.ApplicationIdle);
    }

    private string Text(string key) => owner.Text(key);

    private StackPanel BuildFact(string dotKey, string labelKey, string valueKey)
    {
        var stack = new StackPanel { Margin = new Thickness(12, 9, 10, 10) };
        var keyRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var dot = new Ellipse { Width = 4.5, Height = 4.5, Margin = new Thickness(0, 0, 6, 0) };
        dot.SetResourceReference(Shape.FillProperty, dotKey);
        keyRow.Children.Add(dot);
        var label = new TextBlock { Text = Text(labelKey), FontSize = 10.5, FontWeight = FontWeights.SemiBold };
        label.SetResourceReference(TextBlock.ForegroundProperty, "DlgSubtle");
        keyRow.Children.Add(label);
        stack.Children.Add(keyRow);
        var value = new TextBlock
        {
            Text = Text(valueKey), FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap, LineHeight = 17, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        value.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        stack.Children.Add(value);
        return stack;
    }

    private static Brush ProgressBrush(MixerWindow owner)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
        brush.GradientStops.Add(new GradientStop(((SolidColorBrush)owner.BrushFor("DlgWarm")).Color, 0));
        brush.GradientStops.Add(new GradientStop(((SolidColorBrush)owner.BrushFor("DlgWarmSoft")).Color, 1));
        brush.Freeze();
        return brush;
    }

    // ---------- agreement text, parsed from the embedded plain-text license ----------

    private static bool IsRule(string line) =>
        line.Length >= 5 && line.All(c => c == '—' || c == '-' || c == '─' || c == '=');

    private StackPanel BuildDocument()
    {
        var lines = ModelLicense.Text(language).Split('\n').Select(l => l.Trim()).ToList();
        var doc = new StackPanel { Margin = new Thickness(0, 0, 4, 8) };
        if (language == "ar") doc.FlowDirection = FlowDirection.RightToLeft;

        string noticeHeading = Text("license.notice").Trim();
        int i = 0;
        while (i < lines.Count && !string.Equals(lines[i], noticeHeading, StringComparison.OrdinalIgnoreCase)) i++;
        if (i < lines.Count)
        {
            i++;
            var notice = new List<string>();
            while (i < lines.Count && !IsRule(lines[i]))
            {
                if (lines[i].Length > 0) notice.Add(lines[i]);
                i++;
            }
            doc.Children.Add(BuildNotice(notice));
        }
        else i = 0;

        var blocks = new List<List<string>>();
        var current = new List<string>();
        for (; i < lines.Count; i++)
        {
            if (IsRule(lines[i]))
            {
                if (current.Count > 0) { blocks.Add(current); current = new List<string>(); }
                continue;
            }
            if (lines[i].Length > 0) current.Add(lines[i]);
        }
        if (current.Count > 0) blocks.Add(current);

        foreach (var block in blocks) AddSection(doc, block);
        return doc;
    }

    private Border BuildNotice(List<string> lines)
    {
        var outer = new Border
        {
            CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1),
            Padding = new Thickness(13, 11, 14, 10), Margin = new Thickness(0, 0, 0, 6)
        };
        outer.SetResourceReference(Border.BackgroundProperty, "DlgWarmTint");
        outer.SetResourceReference(Border.BorderBrushProperty, "DlgWarmEdge");
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        var accent = new Border { Width = 2, CornerRadius = new CornerRadius(1), Margin = new Thickness(0, 0, 12, 0) };
        accent.SetResourceReference(Border.BackgroundProperty, "DlgWarm");
        grid.Children.Add(accent);
        var copy = new StackPanel();
        Grid.SetColumn(copy, 1);
        grid.Children.Add(copy);

        var heading = new TextBlock
        {
            Text = Text("license.notice"), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 5)
        };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "DlgWarm");
        copy.Children.Add(heading);

        foreach (string raw in lines)
        {
            var p = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap, FontSize = 12, LineHeight = 20.5,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Margin = new Thickness(0, 0, 0, 4)
            };
            p.SetResourceReference(TextBlock.ForegroundProperty, "DlgAsideText");
            AddFormattedRuns(p, Regex.Replace(raw, @"^\d+\.\s*", ""));
            copy.Children.Add(p);
        }
        outer.Child = grid;
        return outer;
    }

    // **double asterisks** in the license text mark the key phrases shown in bold.
    private static void AddFormattedRuns(TextBlock paragraph, string text)
    {
        string[] parts = text.Split("**");
        for (int k = 0; k < parts.Length; k++)
        {
            if (parts[k].Length == 0) continue;
            if ((k & 1) == 1)
            {
                var bold = new Run(parts[k]) { FontWeight = FontWeights.SemiBold };
                bold.SetResourceReference(TextElement.ForegroundProperty, "DlgInk");
                paragraph.Inlines.Add(bold);
            }
            else paragraph.Inlines.Add(new Run(parts[k]));
        }
    }

    private void AddSection(StackPanel doc, List<string> block)
    {
        if (block.Count == 0) return;
        string heading = block[0];
        string number = "";
        string title = heading;
        bool isAppendix = false;
        var numbered = Regex.Match(heading, @"^(\d+)\.\s*(.+)$");
        if (numbered.Success)
        {
            number = int.Parse(numbered.Groups[1].Value).ToString("00");
            title = numbered.Groups[2].Value;
        }
        else
        {
            // Appendix heading in any language: "<Appendix word> A: Title".
            var appendix = Regex.Match(heading, @"^(\S[^:：]{0,23}?)\s+([A-Za-z0-9])\s*[：:]\s*(.+)$");
            if (appendix.Success)
            {
                number = appendix.Groups[1].Value + " " + appendix.Groups[2].Value;
                title = appendix.Groups[3].Value;
                isAppendix = true;
            }
        }

        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 17, 0, 8) };
        if (number.Length > 0)
        {
            var tag = new TextBlock
            {
                Text = number, FontSize = isAppendix ? 10.5 : 11, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 2, 10, 0), VerticalAlignment = VerticalAlignment.Center
            };
            tag.SetResourceReference(TextBlock.ForegroundProperty, "DlgWarm");
            head.Children.Add(tag);
        }
        var caption = new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        caption.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        head.Children.Add(caption);
        doc.Children.Add(head);

        for (int i = 1; i < block.Count; i++)
        {
            string line = block[i];
            if (line.StartsWith("- ") || line.StartsWith("• ") || line.StartsWith("· "))
            {
                var bullet = Paragraph("•  " + line[2..].TrimStart(), 4, 0, 6, 12.5, 22);
                doc.Children.Add(bullet);
                continue;
            }
            var sub = Regex.Match(line, @"^(\d+\.\d+)\s+([^：:]{1,40})([：:])(.*)$");
            if (sub.Success)
            {
                var p = new TextBlock
                {
                    TextWrapping = TextWrapping.Wrap, FontSize = 12.6, LineHeight = 23.5,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Margin = new Thickness(0, 0, 0, 8)
                };
                p.SetResourceReference(TextBlock.ForegroundProperty, "DlgText");
                string colon = sub.Groups[3].Value;
                string leadText = sub.Groups[1].Value + " " + sub.Groups[2].Value + (colon == ":" ? ": " : "：");
                var lead = new Run(leadText) { FontWeight = FontWeights.SemiBold };
                lead.SetResourceReference(TextElement.ForegroundProperty, "DlgInk");
                p.Inlines.Add(lead);
                string rest = sub.Groups[4].Value.TrimStart();
                if (rest.Length > 0) p.Inlines.Add(new Run(rest));
                doc.Children.Add(p);
                continue;
            }
            if (line.Length <= 24 && (line.EndsWith("：") || line.EndsWith(":")))
            {
                var leadIn = Paragraph(line, 0, 4, 4, 12.6, 22);
                leadIn.FontWeight = FontWeights.SemiBold;
                leadIn.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
                doc.Children.Add(leadIn);
                continue;
            }
            var clause = Regex.Match(line, @"^(\d+)\.\s+(.*)$");
            if (clause.Success)
            {
                var p = new TextBlock
                {
                    TextWrapping = TextWrapping.Wrap, FontSize = 12.6, LineHeight = 23.5,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Margin = new Thickness(0, 0, 0, 7)
                };
                p.SetResourceReference(TextBlock.ForegroundProperty, "DlgText");
                p.Inlines.Add(new Run(clause.Groups[1].Value + ". "));
                string body = clause.Groups[2].Value;
                var lead = Regex.Match(body, @"^([^：:]{1,24})([：:])(.*)$");
                if (lead.Success)
                {
                    string colon = lead.Groups[2].Value;
                    var bold = new Run(lead.Groups[1].Value + (colon == ":" ? ": " : "：")) { FontWeight = FontWeights.SemiBold };
                    bold.SetResourceReference(TextElement.ForegroundProperty, "DlgInk");
                    p.Inlines.Add(bold);
                    p.Inlines.Add(new Run(lead.Groups[3].Value.TrimStart()));
                }
                else p.Inlines.Add(new Run(body));
                doc.Children.Add(p);
                continue;
            }
            doc.Children.Add(Paragraph(line, 0, 0, 7, 12.6, 23.5));
        }
    }

    private TextBlock Paragraph(string text, double left, double top, double bottom, double fontSize, double lineHeight)
    {
        var p = new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap, FontSize = fontSize, LineHeight = lineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight, Margin = new Thickness(left, top, 0, bottom)
        };
        p.SetResourceReference(TextBlock.ForegroundProperty, "DlgText");
        return p;
    }

    // ---------- scrolling and the read-to-the-end gate ----------

    private double MaxOffset => presenter is null ? 0 : Math.Max(0, presenter.ExtentHeight - presenter.ViewportHeight);

    private void InitialiseScroll()
    {
        presenter = FindPresenter(bodyScroll);
        if (presenter is null) return;
        ((IScrollInfo)presenter).SetVerticalOffset(0);
        bodyScroll.Focus();
        UpdateScrollState();
    }

    private void BodyKeyDown(object sender, KeyEventArgs e)
    {
        if (presenter is null) return;
        double view = presenter.ViewportHeight;
        double offset = presenter.VerticalOffset;
        switch (e.Key)
        {
            case Key.PageDown: offset += view * 0.9; break;
            case Key.PageUp: offset -= view * 0.9; break;
            case Key.End: offset = MaxOffset; break;
            case Key.Home: offset = 0; break;
            case Key.Down: offset += 36; break;
            case Key.Up: offset -= 36; break;
            case Key.Space when Keyboard.Modifiers == ModifierKeys.None: offset += view * 0.9; break;
            default: return;
        }
        ((IScrollInfo)presenter).SetVerticalOffset(Math.Clamp(offset, 0, MaxOffset));
        UpdateScrollState();
        e.Handled = true;
    }

    private void UpdateScrollState()
    {
        if (presenter is null) return;
        double extent = presenter.ExtentHeight, viewport = presenter.ViewportHeight, offset = presenter.VerticalOffset;
        double max = Math.Max(0, extent - viewport);
        syncingBar = true;
        vbar.Maximum = max;
        vbar.ViewportSize = viewport;
        vbar.LargeChange = Math.Max(1, viewport * 0.9);
        vbar.Value = Math.Clamp(offset, 0, max);
        syncingBar = false;
        vbar.Visibility = max > 0.5 ? Visibility.Visible : Visibility.Collapsed;

        double progress = max <= 0.5 ? 1 : Math.Clamp(offset / max, 0, 1);
        progressFill.Width = Math.Max(0, progressTrack.ActualWidth * progress);

        if (!requireAcceptance || atEnd) return;
        if (extent <= 1 || viewport <= 1) return;
        if (extent > viewport + 1 && offset + viewport < extent - 2) return;
        atEnd = true;
        agreeButton.IsEnabled = true;
        hintText.Text = Text("license.done");
        hintText.SetResourceReference(TextBlock.ForegroundProperty, "DlgWarm");
        hintDot.SetResourceReference(Border.BorderBrushProperty, "DlgWarmEdge");
        hintDot.SetResourceReference(Border.BackgroundProperty, "DlgWarmTint");
        hintArrow.Data = Geometry.Parse("M 2.2,5.2 4.4,7.4 8,3.2");
        hintArrow.SetResourceReference(Shape.StrokeProperty, "DlgWarm");
    }

    private static ScrollContentPresenter? FindPresenter(DependencyObject parent)
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ScrollContentPresenter found) return found;
            if (FindPresenter(child) is { } nested) return nested;
        }
        return null;
    }
}
