using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Separatit;

// Brand page behind the top-left lock-up. Upper half follows the centred "Nocturne" layout
// (mark, wordmark, slogan between warm rules, version pill); lower half uses the two glass
// rows — the official website and the mobile apps card with a paper primary button.
internal sealed class AboutDialog : Window
{
    internal const string WebsiteUrl = "https://www.korepocket.com/";
    private const string WebsiteLabel = "www.korepocket.com";

    internal AboutDialog(MixerWindow owner)
    {
        Owner = owner;
        Title = owner.Text("about.title");
        Width = 380;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        owner.Themed(this);
        Icon = owner.Icon;
        SetResourceReference(BackgroundProperty, "DlgBgAbout");
        TitleBar.Apply(this, owner.DarkTheme, ((SolidColorBrush)owner.BrushFor("DlgBgAbout")).Color);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        // Same neutral canvas as the mixer itself — no tinted halo; colour comes only from the mark.
        var body = new StackPanel { Margin = new Thickness(26, 28, 26, 26), Focusable = true, FocusVisualStyle = null };
        Content = body;

        // ---------- upper half: mark, wordmark, slogan and version pill ----------
        var logo = SettingsDialog.Logo(86);
        logo.HorizontalAlignment = HorizontalAlignment.Center;
        body.Children.Add(logo);

        var name = new TextBlock
        {
            Text = "Kore Live", FontSize = 23, FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 0)
        };
        name.SetResourceReference(TextBlock.ForegroundProperty, "DlgInk");
        body.Children.Add(name);

        var sloganRow = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 10, 0, 0)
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
        body.Children.Add(sloganRow);

        var version = typeof(AboutDialog).Assembly.GetName().Version;
        var versionPill = new Border
        {
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(999),
            Padding = new Thickness(11, 3, 11, 4), HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 14, 0, 0)
        };
        versionPill.SetResourceReference(Border.BorderBrushProperty, "DlgLine");
        var versionText = new TextBlock
        {
            Text = "VERSION " + (version?.ToString(3) ?? ""), FontSize = 10.5, FontWeight = FontWeights.SemiBold
        };
        versionText.SetResourceReference(TextBlock.ForegroundProperty, "DlgSubtle");
        versionPill.Child = versionText;
        body.Children.Add(versionPill);

        // ---------- lower half: one quiet card — the mobile pointer plus the clickable domain ----------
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

        MaxHeight = SystemParameters.WorkArea.Height;
        Loaded += (_, _) => body.Focus();
    }

    private static Border WarmRule()
    {
        var rule = new Border { Width = 18, Height = 1.5, CornerRadius = new CornerRadius(1), VerticalAlignment = VerticalAlignment.Center };
        rule.SetResourceReference(Border.BackgroundProperty, "DlgWarm");
        return rule;
    }

    private static void OpenSite(MixerWindow owner) => _ = owner.OpenLink(WebsiteUrl);
}
