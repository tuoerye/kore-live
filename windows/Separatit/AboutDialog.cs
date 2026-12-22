using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Separatit;

// Brand page behind the top-left lock-up. Upper half follows the centred "Nocturne" layout
// (mark, wordmark, slogan between warm rules, version pill). On a fresh install it becomes
// the one-time consent page: the model agreement is a checkbox followed by a paper button.
internal sealed class AboutDialog : Window
{
    internal const string WebsiteUrl = "https://www.korepocket.com/";
    private const string WebsiteLabel = "www.korepocket.com";

    private readonly MixerWindow owner;
    private readonly bool requireConsent;
    private CheckBox? agreeCheck;
    private Button? agreeButton;
    private Grid? declineOverlay;
    private Button? declineBack;
    private bool allowClose;

    internal bool Consented { get; private set; }

    internal AboutDialog(MixerWindow owner) : this(owner, false) { }

    internal AboutDialog(MixerWindow owner, bool requireConsent)
    {
        this.owner = owner;
        this.requireConsent = requireConsent;
        Owner = owner;
        Title = owner.Text("about.title");
        Width = requireConsent ? 420 : 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        owner.Themed(this);
        Icon = owner.Icon;
        SetResourceReference(BackgroundProperty, "DlgBgAbout");
        TitleBar.Apply(this, owner.DarkTheme, ((SolidColorBrush)owner.BrushFor("DlgBgAbout")).Color);
        MaxHeight = SystemParameters.WorkArea.Height;
        Content = requireConsent ? BuildConsentPage() : BuildClassicPage();
        if (requireConsent)
        {
            PreviewKeyDown += ConsentKeyDown;
            Closing += ConsentClosing;
        }
        else PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    // ---------- classic About page (opened from the brand lock-up) ----------

    private FrameworkElement BuildClassicPage()
    {
        var body = new StackPanel { Margin = new Thickness(26, 28, 26, 26), Focusable = true, FocusVisualStyle = null };
        body.Children.Add(Hero(86, 16, 10, 14));

        // Lower half: one quiet card — the mobile pointer plus the clickable domain.
        var visit = new Button
        {
            Style = (Style)owner.FindResource("DlgGlassRow"),
            MinHeight = 72, Margin = new Thickness(0, 26, 0, 0), ToolTip = WebsiteUrl
        };
        AutomationProperties.SetName(visit, owner.Text("about.mobile") + " " + WebsiteLabel);
        var visitCopy = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var pointer = new TextBlock
        {
            Text = owner.Text("about.mobile"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, LineHeight = 19, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        pointer.SetResourceReference(TextBlock.ForegroundProperty, "DlgText");
        visitCopy.Children.Add(pointer);
        var domainText = new TextBlock
        {
            Text = WebsiteLabel, FontSize = 14.5, FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0)
        };
        domainText.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        visitCopy.Children.Add(domainText);
        visit.Content = visitCopy;
        visit.Click += (_, _) => OpenSite(owner);
        body.Children.Add(visit);
        Loaded += (_, _) => body.Focus();
        return body;
    }

    // ---------- first-run consent page ----------

    private FrameworkElement BuildConsentPage()
    {
        var root = new Grid { Focusable = true, FocusVisualStyle = null };
        var body = new StackPanel { Margin = new Thickness(26, 4, 26, 22), Focusable = true, FocusVisualStyle = null };
        root.Children.Add(body);
        body.Children.Add(Hero(68, 12, 9, 11));

        var licenseLabel = owner.Text("license.title") + " " + ModelLicense.Version;
        var consent = new Border
        {
            Margin = new Thickness(0, 17, 0, 0), Padding = new Thickness(13, 13, 13, 12),
            CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1)
        };
        consent.SetResourceReference(Border.BackgroundProperty, "DlgCard");
        consent.SetResourceReference(Border.BorderBrushProperty, "DlgCardEdge");
        var card = new StackPanel();
        consent.Child = card;
        body.Children.Add(consent);

        // Agreement title row — opens the full license reader.
        var document = new Button
        {
            Style = (Style)owner.FindResource("ConsentDocRow"), ToolTip = licenseLabel
        };
        AutomationProperties.SetName(document, licenseLabel);
        document.Click += (_, _) => OpenLicense();
        var documentGrid = new Grid();
        documentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        documentGrid.ColumnDefinitions.Add(new ColumnDefinition());
        documentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var documentIcon = new Border
        {
            Width = 31, Height = 31, CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1),
            Child = GlyphIcon("M4 1.8h5.1L12.5 5v9.2H4z M9.1 1.8V5h3.4 M6 8.2h4.3 M6 10.6h3.1", "DlgWarmSoft", 16, 1.1)
        };
        documentIcon.SetResourceReference(Border.BackgroundProperty, "DlgWarmTint");
        documentIcon.SetResourceReference(Border.BorderBrushProperty, "DlgWarmEdge");
        documentGrid.Children.Add(documentIcon);

        var documentName = new TextBlock
        {
            Text = licenseLabel, FontSize = 12.3, FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(10, 0, 0, 0)
        };
        documentName.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        Grid.SetColumn(documentName, 1);
        documentGrid.Children.Add(documentName);

        var openCopy = new StackPanel
        {
            Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        var openText = new TextBlock { Text = owner.Text("about.readFull"), FontSize = 10.5, FontWeight = FontWeights.Medium };
        openText.SetResourceReference(TextBlock.ForegroundProperty, "DlgWarm");
        openCopy.Children.Add(openText);
        openCopy.Children.Add(GlyphIcon("M4.2 2.5 7.8 6 4.2 9.5", "DlgWarm", 11, 1.4));
        Grid.SetColumn(openCopy, 2);
        documentGrid.Children.Add(openCopy);
        document.Content = documentGrid;
        card.Children.Add(document);

        // Consent checkbox and clickable agreement name.
        var agreeRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 11, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        agreeCheck = new CheckBox
        {
            Style = (Style)owner.FindResource("ConsentCheck"), Content = owner.Text("about.consentPrefix"),
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(agreeCheck, owner.Text("about.consentPrefix"));
        agreeCheck.Checked += (_, _) => UpdateConsentState();
        agreeCheck.Unchecked += (_, _) => UpdateConsentState();
        agreeRow.Children.Add(agreeCheck);

        var licenseLink = new Button
        {
            Style = (Style)owner.FindResource("TextButton"), Margin = new Thickness(2, 0, 0, 0),
            Padding = new Thickness(0), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center,
            Content = new TextBlock
            {
                Text = owner.Text("about.consentLinkFormat", licenseLabel), FontSize = 11.6,
                TextDecorations = TextDecorations.Underline
            }
        };
        licenseLink.SetResourceReference(Control.ForegroundProperty, "DlgWarmSoft");
        if (licenseLink.Content is TextBlock linkText)
        {
            linkText.SetBinding(TextBlock.ForegroundProperty, new Binding("Foreground")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1)
            });
        }
        licenseLink.Click += (_, _) => OpenLicense();
        agreeRow.Children.Add(licenseLink);
        card.Children.Add(agreeRow);

        // Mobile apps and official website pointer.
        var visit = new Button
        {
            Style = (Style)owner.FindResource("DlgGlassRow"), MinHeight = 50,
            Margin = new Thickness(0, 10, 0, 0), ToolTip = WebsiteUrl
        };
        AutomationProperties.SetName(visit, owner.Text("about.mobile") + " " + WebsiteLabel);
        var visitGrid = new Grid();
        visitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        visitGrid.ColumnDefinitions.Add(new ColumnDefinition());
        visitGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var phone = GlyphIcon("M5.8 1.8h8.4a2 2 0 0 1 2 2v12.4a2 2 0 0 1-2 2H5.8a2 2 0 0 1-2-2V3.8a2 2 0 0 1 2-2z M8.6 15.6h2.8", "DlgMuted", 20, 1.15);
        phone.VerticalAlignment = VerticalAlignment.Center;
        visitGrid.Children.Add(phone);
        var visitCopy = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        var pointer = new TextBlock
        {
            Text = owner.Text("about.mobile"), FontSize = 11.4, TextWrapping = TextWrapping.Wrap,
            LineHeight = 16, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        pointer.SetResourceReference(TextBlock.ForegroundProperty, "DlgText");
        visitCopy.Children.Add(pointer);
        var domainText = new TextBlock { Text = WebsiteLabel, FontSize = 11, FontWeight = FontWeights.Medium, Margin = new Thickness(0, 1, 0, 0) };
        domainText.SetResourceReference(TextBlock.ForegroundProperty, "DlgWarm");
        visitCopy.Children.Add(domainText);
        Grid.SetColumn(visitCopy, 1);
        visitGrid.Children.Add(visitCopy);
        var chevron = GlyphIcon("M4.2 2.5 7.8 6 4.2 9.5", "DlgSubtle", 12, 1.4);
        chevron.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(chevron, 2);
        visitGrid.Children.Add(chevron);
        visit.Content = visitGrid;
        visit.Click += (_, _) => OpenSite(owner);
        body.Children.Add(visit);

        // Decline first, then the paper consent action (disabled until the checkbox is checked).
        var actions = new Grid { Margin = new Thickness(0, 13, 0, 0) };
        actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        actions.ColumnDefinitions.Add(new ColumnDefinition());
        var decline = new Button
        {
            Style = (Style)owner.FindResource("DlgGhost"), Height = 38, Padding = new Thickness(15, 0, 15, 0),
            FontSize = 12.5, Content = owner.Text("about.notNow"), Margin = new Thickness(0, 0, 8, 0)
        };
        decline.Click += (_, _) => ShowDecline();
        actions.Children.Add(decline);
        agreeButton = new Button
        {
            Style = (Style)owner.FindResource("PaperPill"), Height = 38, FontSize = 12.5,
            Content = owner.Text("license.agree"), IsEnabled = false
        };
        agreeButton.Click += (_, _) => AcceptConsent();
        Grid.SetColumn(agreeButton, 1);
        actions.Children.Add(agreeButton);
        body.Children.Add(actions);

        // In-window confirmation overlay for declining or closing the gate.
        declineOverlay = new Grid
        {
            Visibility = Visibility.Collapsed,
            Background = new SolidColorBrush(Color.FromArgb(0xB3, 0x0A, 0x0B, 0x0D))
        };
        var confirm = new Border
        {
            Width = 330, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1), Padding = new Thickness(20, 18, 20, 16),
            Effect = new DropShadowEffect { Color = Colors.Black, Direction = 270, ShadowDepth = 8, BlurRadius = 36, Opacity = .45 }
        };
        confirm.SetResourceReference(Border.BackgroundProperty, "DlgCard");
        confirm.SetResourceReference(Border.BorderBrushProperty, "DlgCardEdge");
        var panel = new StackPanel();
        confirm.Child = panel;
        var title = new TextBlock { Text = owner.Text("about.decline.title"), FontSize = 15, FontWeight = FontWeights.SemiBold };
        title.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        panel.Children.Add(title);
        var message = new TextBlock
        {
            Text = owner.Text("about.decline.body"), FontSize = 11.8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 16),
            LineHeight = 19.5, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
        };
        message.SetResourceReference(TextBlock.ForegroundProperty, "DlgMuted");
        panel.Children.Add(message);
        var confirmActions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        declineBack = new Button
        {
            Style = (Style)owner.FindResource("DlgGhost"), Height = 34, FontSize = 12,
            Content = owner.Text("about.decline.back")
        };
        declineBack.Click += (_, _) => HideDecline();
        confirmActions.Children.Add(declineBack);
        var exit = new Button
        {
            Style = (Style)owner.FindResource("DlgDanger"), Margin = new Thickness(8, 0, 0, 0),
            Content = owner.Text("about.decline.exit")
        };
        exit.Click += (_, _) => ExitWithoutConsent();
        confirmActions.Children.Add(exit);
        panel.Children.Add(confirmActions);
        declineOverlay.Children.Add(confirm);
        root.Children.Add(declineOverlay);

        Loaded += (_, _) => agreeCheck?.Focus();
        return root;
    }

    private StackPanel Hero(double logoSize, double nameTop, double sloganTop, double versionTop)
    {
        var stack = new StackPanel();
        var logo = SettingsDialog.Logo(logoSize);
        logo.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(logo);
        var name = new TextBlock
        {
            Text = "Kore Live", FontSize = 23, FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, nameTop, 0, 0)
        };
        name.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        stack.Children.Add(name);

        var sloganRow = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, sloganTop, 0, 0)
        };
        sloganRow.Children.Add(WarmRule());
        var slogan = new TextBlock
        {
            Text = owner.Text("slogan"), FontSize = 12.5, FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 9, 0)
        };
        slogan.SetResourceReference(TextBlock.ForegroundProperty, "DlgSlogan");
        sloganRow.Children.Add(slogan);
        sloganRow.Children.Add(WarmRule());
        stack.Children.Add(sloganRow);

        var version = typeof(AboutDialog).Assembly.GetName().Version;
        var versionPill = new Border
        {
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(999),
            Padding = new Thickness(11, 3, 11, 4), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, versionTop, 0, 0)
        };
        versionPill.SetResourceReference(Border.BorderBrushProperty, "DlgLine");
        var versionText = new TextBlock
        {
            Text = "VERSION " + (version?.ToString(3) ?? ""), FontSize = 10.5, FontWeight = FontWeights.SemiBold
        };
        versionText.SetResourceReference(TextBlock.ForegroundProperty, "DlgSubtle");
        versionPill.Child = versionText;
        stack.Children.Add(versionPill);
        return stack;
    }

    private static Border WarmRule()
    {
        var rule = new Border { Width = 18, Height = 1.5, CornerRadius = new CornerRadius(1), VerticalAlignment = VerticalAlignment.Center };
        rule.SetResourceReference(Border.BackgroundProperty, "DlgWarm");
        return rule;
    }

    private Viewbox GlyphIcon(string data, string brushKey, double size, double thickness)
    {
        var path = new Path
        {
            Data = Geometry.Parse(data), StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
        };
        path.SetResourceReference(Shape.StrokeProperty, brushKey);
        return new Viewbox { Width = size, Height = size, Child = path, VerticalAlignment = VerticalAlignment.Center };
    }

    // ---------- consent actions ----------

    private void UpdateConsentState()
    {
        if (agreeButton is not null) agreeButton.IsEnabled = agreeCheck?.IsChecked == true;
    }

    private void OpenLicense()
    {
        new ModelLicenseDialog(owner, requireAcceptance: false, dialogOwner: this).ShowDialog();
        agreeCheck?.Focus();
    }

    private void AcceptConsent()
    {
        if (agreeCheck?.IsChecked != true) return;
        Consented = true;
        allowClose = true;
        DialogResult = true;
    }

    private void ShowDecline()
    {
        if (Consented || !requireConsent) { Close(); return; }
        if (declineOverlay is null) return;
        declineOverlay.Visibility = Visibility.Visible;
        declineBack?.Focus();
    }

    private void HideDecline()
    {
        if (declineOverlay is not null) declineOverlay.Visibility = Visibility.Collapsed;
        agreeCheck?.Focus();
    }

    private void ExitWithoutConsent()
    {
        Consented = false;
        allowClose = true;
        DialogResult = false;
    }

    private void ConsentClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (allowClose || Consented) return;
        e.Cancel = true;
        ShowDecline();
    }

    private void ConsentKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        if (declineOverlay?.Visibility == Visibility.Visible) HideDecline();
        else ShowDecline();
    }

    private static void OpenSite(MixerWindow owner) => _ = owner.OpenLink(WebsiteUrl);
}
