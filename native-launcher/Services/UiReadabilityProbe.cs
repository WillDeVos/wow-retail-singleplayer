using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;

namespace WoWRetailLauncher.Services;

/// <summary>Actual STA WPF visual-tree contrast acceptance; never reads any game files.</summary>
public static class UiReadabilityProbe
{
    public sealed record Report(bool Passed,double PlainLabelContrast,
        double FormLabelContrast,double SelectedHeaderContrast,
        double SelectedComboContrast,bool LinuxChoiceVisible,string Detail,
        bool PopupReadable=false,bool GridHeaderReadable=false,
        bool ReleaseSelectionReadable=false);

    public static Report Run()
    {
        var window=new Window
        {
            Width=760,Height=360,WindowStyle=WindowStyle.None,
            ShowInTaskbar=false,ShowActivated=false,Left=-10000,Top=-10000
        };
        var tabs=new TabControl();
        var plain=new TextBlock { Text="Overview client status" };
        var form=new TextBlock { Text="Server operating system" };
        form.SetResourceReference(FrameworkElement.StyleProperty,"FormLabel");
        var content=new StackPanel();
        content.Children.Add(plain);
        content.Children.Add(form);
        content.Children.Add(new TextBox { Text="Example host" });
        var platform=new ComboBox();
        platform.Items.Add(new ComboBoxItem { Content="Linux" });
        platform.Items.Add(new ComboBoxItem { Content="Windows" });
        platform.SelectedIndex=0;
        content.Children.Add(platform);
        var releases=new ComboBox();
        var releaseTemplate=new DataTemplate();
        var releaseText=new FrameworkElementFactory(typeof(TextBlock));
        releaseText.SetBinding(TextBlock.TextProperty,
            new System.Windows.Data.Binding("Title"));
        releaseText.SetValue(TextBlock.ForegroundProperty,
            new SolidColorBrush(Color.FromRgb(234,240,248)));
        releaseTemplate.VisualTree=releaseText;
        releases.ItemTemplate=releaseTemplate;
        releases.Items.Add(new { Title="Native Windows launcher v0.2.7 — readable entry" });
        releases.SelectedIndex=0;
        content.Children.Add(releases);
        var tableHeader=new GridViewColumnHeader { Content="Component" };
        content.Children.Add(tableHeader);
        tabs.Items.Add(new TabItem { Header="Servers",Content=content });
        window.Content=tabs;
        try
        {
            window.Show();
            tabs.SelectedIndex=0;
            window.UpdateLayout();
            var header=FindText(tabs,"Servers");
            var dark=ColorOf(Application.Current.Resources["WindowBackground"] as Brush);
            var gold=ColorOf(Application.Current.Resources["Gold"] as Brush);
            var plainRatio=Contrast(ColorOf(plain.Foreground),dark);
            var formRatio=Contrast(ColorOf(form.Foreground),dark);
            var headerRatio=header is null?0.0:Contrast(ColorOf(header.Foreground),gold);
            var selectedText=platform.SelectedItem is ComboBoxItem item
                ?item.Content?.ToString():"";
            // Validate actual WPF template surfaces, not historical assumptions that
            // Windows native ComboBox popups are white.
            platform.ApplyTemplate();
            releases.ApplyTemplate();
            tableHeader.ApplyTemplate();
            var comboFrame=platform.Template.FindName("ComboFrame",platform) as Border;
            var releaseFrame=releases.Template.FindName("ComboFrame",releases) as Border;
            var popup=platform.Template.FindName("PART_Popup",platform) as Popup;
            var popupFrame=popup?.Child as Border;
            var comboRatio=Contrast(ColorOf(platform.Foreground),
                ColorOf(comboFrame?.Background));
            var menuRatio=platform.SelectedItem is ComboBoxItem selected
                ?Contrast(ColorOf(selected.Foreground),ColorOf(popupFrame?.Background)):0;
            var linuxVisible=selectedText=="Linux" && comboRatio>=4.5
                && FindText(platform,"Linux")!=null;
            var popupReadable=popupFrame!=null && menuRatio>=4.5;
            var headerReadable=Contrast(ColorOf(tableHeader.Foreground),
                ColorOf(tableHeader.Background))>=4.5;
            var releaseReadable=Contrast(ColorOf(releases.Foreground),
                ColorOf(releaseFrame?.Background))>=4.5
                && FindText(releases,"Native Windows launcher v0.2.7 — readable entry")!=null;
            var passed=plainRatio>=4.5 && formRatio>=4.5 && headerRatio>=4.5
                && linuxVisible && popupReadable && headerReadable && releaseReadable;
            return new Report(passed,Math.Round(plainRatio,2),Math.Round(formRatio,2),
                Math.Round(headerRatio,2),Math.Round(comboRatio,2),linuxVisible,
                passed?"Actual dark popup, release selector, table headers and labels are readable"
                    :"Low contrast, missing visual template, or missing selected release text",
                popupReadable,headerReadable,releaseReadable);
        }
        finally {window.Close();}
    }

    private static TextBlock? FindText(DependencyObject node,string text)
    {
        if(node is TextBlock block && block.Text==text) return block;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)
        {
            var match=FindText(VisualTreeHelper.GetChild(node,i),text);
            if(match is not null) return match;
        }
        return null;
    }
    private static Color ColorOf(Brush? brush) =>
        brush is SolidColorBrush solid?solid.Color:Colors.Transparent;
    private static double Contrast(Color a,Color b)
    {
        var x=Luminance(a);var y=Luminance(b);
        return (Math.Max(x,y)+0.05)/(Math.Min(x,y)+0.05);
    }
    private static double Luminance(Color color) =>
        0.2126*Channel(color.R)+0.7152*Channel(color.G)+0.0722*Channel(color.B);
    private static double Channel(byte value)
    {
        var c=value/255.0;
        return c<=0.04045?c/12.92:Math.Pow((c+0.055)/1.055,2.4);
    }
}
