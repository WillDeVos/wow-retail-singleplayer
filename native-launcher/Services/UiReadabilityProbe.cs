using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WoWRetailLauncher.Services;

/// <summary>Actual STA WPF visual-tree contrast acceptance; never reads any game files.</summary>
public static class UiReadabilityProbe
{
    public sealed record Report(bool Passed,double PlainLabelContrast,
        double FormLabelContrast,double SelectedHeaderContrast,
        double SelectedComboContrast,bool LinuxChoiceVisible,string Detail);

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
            var comboRatio=Contrast(ColorOf(platform.Foreground),Colors.White);
            var menuRatio=platform.SelectedItem is ComboBoxItem selected
                ?Contrast(ColorOf(selected.Foreground),Colors.White):0;
            var linuxVisible=selectedText=="Linux" && comboRatio>=4.5 && menuRatio>=4.5;
            var passed=plainRatio>=4.5 && formRatio>=4.5 && headerRatio>=4.5
                && linuxVisible;
            return new Report(passed,Math.Round(plainRatio,2),Math.Round(formRatio,2),
                Math.Round(headerRatio,2),Math.Round(comboRatio,2),linuxVisible,
                header is null?"Selected header missing"
                    :passed?"Selected tab, server labels and Linux ComboBox selection are readable"
                    :"Low contrast or missing Linux selection in selected tab visual tree");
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
