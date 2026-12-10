using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    // In-process keyboard. Never sends input to another process, copies a
    // password, persists a draft, or invokes the destination's submit action.
    private Grid? _nativeEntryOverlay;
    private Control? _nativeEntryTarget;
    private TextBlock? _nativeEntryPreview;
    private readonly List<Button> _nativeEntryKeys=new();
    private SecureString? _nativeEntrySecret;
    private string _nativeEntryText="";
    private int _nativeEntryIndex;
    private bool _nativeEntryUpper,_nativeEntrySymbols;
    private const string EntryLetters="1234567890abcdefghijklmnopqrstuvwxyz.-_@";
    private const string EntrySymbols="!@#$%^&*()[]{}<>/\\|:;?+=~`'\",._-01234567";

    private void OpenNativeEntry(Control target)
    {
        if(_nativeEntryOverlay is not null||!IsUsableControllerControl(target)
            ||target is not (TextBox or PasswordBox))return;
        _nativeEntryTarget=target;
        _nativeEntryText=target is TextBox text?text.Text:"";
        _nativeEntrySecret=target is PasswordBox?new SecureString():null;
        _nativeEntryUpper=_nativeEntrySymbols=false;
        _nativeEntryIndex=0;
        var overlay=new Grid{Background=new SolidColorBrush(Color.FromArgb(245,15,23,36))};
        Grid.SetRowSpan(overlay,3);Grid.SetColumnSpan(overlay,2);
        Panel.SetZIndex(overlay,10000);
        KeyboardNavigation.SetTabNavigation(overlay,KeyboardNavigationMode.Cycle);
        var panel=new StackPanel{Margin=new Thickness(10),MaxWidth=760,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        panel.Children.Add(new TextBlock{Text=target is PasswordBox
            ?"Replace password - original unchanged until Done":"Edit field - Done applies; B cancels",
            Foreground=Brushes.White,FontSize=16,TextWrapping=TextWrapping.Wrap});
        _nativeEntryPreview=new TextBlock{Foreground=Brushes.White,FontSize=15,
            TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(0,4,0,6)};
        panel.Children.Add(_nativeEntryPreview);
        var letters=new UniformGrid{Columns=10,Rows=4};
        for(var i=0;i<40;i++){var index=i;AddNativeEntryKey(letters,"",()=>TypeNativeEntry(index));}
        panel.Children.Add(letters);
        var actions=new UniformGrid{Columns=7,Rows=1};
        AddNativeEntryKey(actions,"Space",()=>AppendNativeEntry(' '));
        AddNativeEntryKey(actions,"Shift",()=>{_nativeEntryUpper=!_nativeEntryUpper;RefreshNativeEntry();});
        AddNativeEntryKey(actions,"Symbols",()=>{_nativeEntrySymbols=!_nativeEntrySymbols;RefreshNativeEntry();});
        AddNativeEntryKey(actions,"Erase",EraseNativeEntry);
        AddNativeEntryKey(actions,"Clear",()=>{_nativeEntrySecret?.Clear();_nativeEntryText="";RefreshNativeEntry();});
        AddNativeEntryKey(actions,"Done",()=>CloseNativeEntry(true));
        AddNativeEntryKey(actions,"Cancel",()=>CloseNativeEntry(false));
        panel.Children.Add(actions);
        overlay.Children.Add(panel);
        _nativeEntryOverlay=overlay;
        WorkbenchRoot.Children.Add(overlay);
        Closed+=NativeEntryOwnerClosed;
        PreviewKeyDown+=NativeEntryPreviewKeyDown;
        RefreshNativeEntry();
        WorkbenchRoot.UpdateLayout();
        overlay.UpdateLayout();
        FocusNativeEntryKey(0);
    }

    private void AddNativeEntryKey(Panel panel,string title,Action action)
    {
        var index=_nativeEntryKeys.Count;
        var button=new Button{Content=title,MinHeight=44,MinWidth=44,
            Margin=new Thickness(2),Padding=new Thickness(2),FontSize=12};
        button.GotKeyboardFocus+=(_,_)=>{_nativeEntryIndex=index;HighlightNativeEntryKey(index);};
        button.Click+=(_,_)=>{_nativeEntryIndex=index;action();};
        _nativeEntryKeys.Add(button);
        panel.Children.Add(button);
    }

    private string NativeEntryCharacters()=>_nativeEntrySymbols?EntrySymbols:
        _nativeEntryUpper?EntryLetters.ToUpperInvariant():EntryLetters;
    private void TypeNativeEntry(int index)=>AppendNativeEntry(NativeEntryCharacters()[index]);
    private void AppendNativeEntry(char value)
    {
        if(_nativeEntrySecret is {} secret)
        {
            if(secret.Length<512)secret.AppendChar(value);
        }
        else if(_nativeEntryText.Length<512)_nativeEntryText+=value;
        RefreshNativeEntry();
    }
    private void EraseNativeEntry()
    {
        if(_nativeEntrySecret is {} secret)
        {
            if(secret.Length>0)secret.RemoveAt(secret.Length-1);
        }
        else if(_nativeEntryText.Length>0)_nativeEntryText=_nativeEntryText[..^1];
        RefreshNativeEntry();
    }
    private void RefreshNativeEntry()
    {
        var chars=NativeEntryCharacters();
        for(var i=0;i<40;i++)_nativeEntryKeys[i].Content=chars[i].ToString();
        if(_nativeEntryPreview is not null)
            _nativeEntryPreview.Text=_nativeEntrySecret is {} secret
                ?new string('\u25CF',secret.Length):_nativeEntryText;
    }
    private void FocusNativeEntryKey(int index)
    {
        _nativeEntryIndex=index;
        HighlightNativeEntryKey(index);
        _nativeEntryKeys[index].Focus();
        Keyboard.Focus(_nativeEntryKeys[index]);
    }
    private void HighlightNativeEntryKey(int index)
    {
        if(index<0||index>=_nativeEntryKeys.Count)return;
        foreach(var button in _nativeEntryKeys)
            button.BorderBrush=ReferenceEquals(button,_nativeEntryKeys[index])?Brushes.Gold:Brushes.SlateGray;
    }
    private bool ApplyNativeEntryAction(LauncherPadAction action)
    {
        if(_nativeEntryOverlay is null)return false;
        if(action==LauncherPadAction.Back){CloseNativeEntry(false);return true;}
        if(action==LauncherPadAction.Activate)
        {
            var button=_nativeEntryKeys[_nativeEntryIndex];
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,button));
            return true;
        }
        var points=_nativeEntryKeys.Select(button=>
        {
            var pt=button.TranslatePoint(new Point(button.ActualWidth/2,button.ActualHeight/2),_nativeEntryOverlay);
            return new LauncherFocusTarget(pt.X,pt.Y,button.IsVisible&&button.IsEnabled);
        }).ToArray();
        var next=LauncherPadPolicy.ChooseNext(points,_nativeEntryIndex,action);
        if(next>=0)FocusNativeEntryKey(next);
        return true;
    }
    private void NativeEntryPreviewKeyDown(object sender,KeyEventArgs e)
    {
        if(_nativeEntryOverlay is null)return;
        var action=e.Key switch
        {
            Key.Left=>LauncherPadAction.Left,Key.Right=>LauncherPadAction.Right,
            Key.Up=>LauncherPadAction.Up,Key.Down=>LauncherPadAction.Down,
            Key.Enter or Key.Space=>LauncherPadAction.Activate,
            Key.Escape=>LauncherPadAction.Back,_=>LauncherPadAction.None
        };
        e.Handled=true;
        if(action!=LauncherPadAction.None)ApplyNativeEntryAction(action);
    }
    private void NativeEntryOwnerClosed(object? sender,EventArgs e)=>CloseNativeEntry(false,false);
    private void CloseNativeEntry(bool apply,bool restoreFocus=true)
    {
        if(_nativeEntryOverlay is not {} overlay)return;
        var target=_nativeEntryTarget;
        try
        {
            if(apply&&target is not null&&IsUsableControllerControl(target))
            {
                if(target is TextBox text)text.Text=_nativeEntryText;
                else if(target is PasswordBox password&&_nativeEntrySecret is {} secret)
                {
                    // WPF PasswordBox accepts a managed string; minimize its
                    // lifetime and zero the unmanaged conversion buffer.
                    var ptr=Marshal.SecureStringToBSTR(secret);
                    try{password.Password=Marshal.PtrToStringBSTR(ptr);}
                    finally{Marshal.ZeroFreeBSTR(ptr);}
                }
            }
        }
        finally
        {
            _nativeEntrySecret?.Dispose();_nativeEntrySecret=null;
            _nativeEntryText="";_nativeEntryPreview=null;_nativeEntryTarget=null;
            _nativeEntryKeys.Clear();_nativeEntryOverlay=null;
            WorkbenchRoot.Children.Remove(overlay);
            Closed-=NativeEntryOwnerClosed;
            PreviewKeyDown-=NativeEntryPreviewKeyDown;
            if(restoreFocus&&target is not null&&IsUsableControllerControl(target))FocusAndReveal(target);
        }
    }
    internal bool NativeEntryOpenForQa=>_nativeEntryOverlay is not null;
    internal bool NativeEntryMaskedForQa=>_nativeEntrySecret is not null&&
        _nativeEntryPreview?.Text.All(c=>c=='\u25CF')==true;
    internal void NativeEntryKeyForQa(string key)
    {
        var i=_nativeEntryKeys.FindIndex(b=>Equals(b.Content,key));
        if(i<0)throw new InvalidOperationException("Synthetic keyboard key not found.");
        FocusNativeEntryKey(i);
    }
}
