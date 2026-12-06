using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort Buttons;
        public byte LeftTrigger, RightTrigger;
        public short LeftThumbX, LeftThumbY, RightThumbX, RightThumbY;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint PacketNumber;
        public XInputGamepad Gamepad;
    }
    [DllImport("xinput1_4.dll",EntryPoint="XInputGetState",ExactSpelling=true)]
    private static extern uint XInputGetState(uint controller, out XInputState state);

    private readonly LauncherPadPolicy _padPolicy=new();
    private DispatcherTimer? _padTimer;
    private uint? _connectedPad;
    private Button? _controllerFocusedButton;
    private readonly Stack<int> _workspaceBackStack=new();
    private int _trackedWorkspace;
    private bool _navigatingBack;

    private void InitializeControllerNavigation(bool skipStartup)
    {
        _trackedWorkspace=MainTabs.SelectedIndex;
        MainTabs.SelectionChanged+=RememberWorkspaceChange;
        if(skipStartup) return; // Hosted synthetic WPF acceptance never probes hardware.
        Loaded+=(_,_) =>
        {
            if(_padTimer is not null) return;
            _padTimer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher)
            {
                Interval=TimeSpan.FromMilliseconds(70)
            };
            _padTimer.Tick+=PollController;
            _padTimer.Start();
        };
        Closed+=(_,_)=>_padTimer?.Stop();
        Deactivated+=(_,_)=>{ _padPolicy.Reset(); _controllerFocusedButton=null; };
    }

    private void RememberWorkspaceChange(object sender,SelectionChangedEventArgs e)
    {
        if(e.Source!=MainTabs || MainTabs.SelectedIndex<0) return;
        var current=MainTabs.SelectedIndex;
        if(current==_trackedWorkspace)return;
        if(!_navigatingBack) _workspaceBackStack.Push(_trackedWorkspace);
        _trackedWorkspace=current;
        _controllerFocusedButton=null;
    }

    private void PollController(object? sender,EventArgs e)
    {
        // Never send controller actions to an inactive window or to a modal OS
        // confirmation. Existing explicit Yes/No approval remains authoritative.
        if(!IsActive){_padPolicy.Reset();_connectedPad=null;return;}
        try
        {
            uint? connected=null;
            XInputState gamepad=default;
            for(uint index=0;index<4;index++)
            {
                if(XInputGetState(index,out var current)!=0) continue;
                connected=index;
                gamepad=current;
                break;
            }
            if(connected is null)
            {
                _padPolicy.Reset();
                _connectedPad=null;
                return;
            }
            if(connected!=_connectedPad)
            {
                _connectedPad=connected;
                _padPolicy.Reset();
            }
            var action=_padPolicy.Sample(gamepad.Gamepad.Buttons,Environment.TickCount64);
            if(action!=LauncherPadAction.None) ApplyControllerAction(action);
        }
        catch(DllNotFoundException){_padTimer?.Stop();}
        catch(EntryPointNotFoundException){_padTimer?.Stop();}
        catch(BadImageFormatException){_padTimer?.Stop();}
    }

    // Shared read-only XInput sampling used by modal approval's own timer.
    // The main timer cannot act while this window is inactive.
    internal static bool TryReadDialogPad(out uint slot,out ushort buttons)
    {
        for(uint i=0;i<4;i++)
            if(XInputGetState(i,out var current)==0)
            {slot=i;buttons=current.Gamepad.Buttons;return true;}
        slot=0;buttons=0;return false;
    }

    private bool IsUsableControllerButton(Button button) =>
        button.IsVisible && button.IsEnabled && button.Focusable
        && button.ActualHeight>=1 && button.ActualWidth>=1
        && (AllTasksOverlay.Visibility!=Visibility.Visible
            || IsWithin(button,AllTasksOverlay));

    private static bool IsWithin(DependencyObject child,DependencyObject ancestor)
    {
        for(DependencyObject? node=child;node is not null;node=VisualTreeHelper.GetParent(node))
            if(ReferenceEquals(node,ancestor)) return true;
        return false;
    }

    private static IEnumerable<Button> WalkButtons(DependencyObject root)
    {
        if(root is Button button) yield return button;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var b in WalkButtons(VisualTreeHelper.GetChild(root,i)))
                yield return b;
    }

    private void ApplyControllerAction(LauncherPadAction action)
    {
        if(action==LauncherPadAction.Back)
        {
            HandleControllerBack();
            return;
        }
        var root=AllTasksOverlay.Visibility==Visibility.Visible
            ?(DependencyObject)AllTasksOverlay:WorkbenchRoot;
        var buttons=WalkButtons(root).Where(IsUsableControllerButton).ToArray();
        var chosen=(_controllerFocusedButton is not null
            && buttons.Contains(_controllerFocusedButton))
            ?_controllerFocusedButton:Keyboard.FocusedElement as Button;
        if(chosen is null || !buttons.Contains(chosen)) chosen=null;
        if(action==LauncherPadAction.Activate)
        {
            if(chosen is not null && IsUsableControllerButton(chosen))
            {
                // Use the original WPF Click route, including existing validation,
                // confirmation and fail-closed service/backup policy.
                chosen.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,chosen));
            }
            return;
        }
        if(action is not (LauncherPadAction.Up or LauncherPadAction.Down
            or LauncherPadAction.Left or LauncherPadAction.Right))
            return;
        var points=buttons.Select(b =>
        {
            var middle=b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),WorkbenchRoot);
            return new LauncherFocusTarget(middle.X,middle.Y,true);
        }).ToArray();
        var current=chosen is null?-1:Array.IndexOf(buttons,chosen);
        var next=LauncherPadPolicy.ChooseNext(points,current,action);
        if(next>=0)
        {
            _controllerFocusedButton=buttons[next];
            buttons[next].Focus();
            Keyboard.Focus(buttons[next]);
        }
    }

    private void HandleControllerBack()
    {
        if(AllTasksOverlay.Visibility==Visibility.Visible)
        {
            CloseTaskHub(this,new RoutedEventArgs());
            _controllerFocusedButton=AllTasksButton;
            return;
        }
        if(MainTabs.SelectedItem==ServersTab)
        {
            if(_fingerprintPanelOpen){SetWizardStep(1);return;}
            if(_advancedServerOpen){ToggleServerAdvanced(this,new RoutedEventArgs());return;}
            if(_wizardStep>0){WizardBack(this,new RoutedEventArgs());return;}
        }
        if(_workspaceBackStack.Count==0)
        {
            // At root B never exits, disconnects SSH, or changes a service.
            return;
        }
        var index=_workspaceBackStack.Pop();
        if(index<0 || index>=MainTabs.Items.Count)return;
        _navigatingBack=true;
        try {MainTabs.SelectedIndex=index;}
        finally {_navigatingBack=false;}
    }

    // Host-only acceptance exercises the actual WPF surface without XInput,
    // a game installation, SSH, network, streaming providers or profile writes.
    internal void ControllerActionForQa(LauncherPadAction action)=>ApplyControllerAction(action);
    internal string? ControllerFocusedNameForQa=>_controllerFocusedButton?.Name;
    internal void ResetControllerHistoryForQa()
    {
        _workspaceBackStack.Clear();
        _trackedWorkspace=MainTabs.SelectedIndex;
    }
}
