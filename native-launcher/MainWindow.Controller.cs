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
        // Real touch/keyboard focus must become the next D-pad anchor as well.
        // Never capture entered text, password or keyboard scan codes.
        WorkbenchRoot.AddHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(WorkbenchKeyboardFocusChanged),true);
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
        Deactivated+=(_,_)=>{ _padPolicy.Reset(); _controllerFocusedButton=null; _controllerFocusedControl=null; _controllerOpenedCombo=null; };
    }

    private void RememberWorkspaceChange(object sender,SelectionChangedEventArgs e)
    {
        if(e.Source!=MainTabs || MainTabs.SelectedIndex<0) return;
        var current=MainTabs.SelectedIndex;
        if(current==_trackedWorkspace)return;
        if(!_navigatingBack) _workspaceBackStack.Push(_trackedWorkspace);
        _trackedWorkspace=current;
        _controllerFocusedButton=null;
        _controllerFocusedControl=null;
        _controllerOpenedCombo=null;
        // The selected TabItem is realized after SelectionChanged. Never
        // activate any action while restoring focus.
        if(MainTabs.SelectedItem==ServersTab)
            ScheduleInitialServerAddressReveal();
        Dispatcher.BeginInvoke(new Action(()=>RestoreWorkspaceFocus(current)),
            DispatcherPriority.Loaded);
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

    private ContextMenu? _controllerMenu;
    private Control? _controllerFocusedControl;
    private ComboBox? _controllerOpenedCombo;
    // Focus references, not entered text or passwords. No persistent storage.
    private readonly Dictionary<int,WeakReference<Control>> _workspaceFocus=new();

    private void RememberFocus(Control control)
    {
        if(_trackedWorkspace>=0 && IsWithin(control,MainTabs))
            _workspaceFocus[_trackedWorkspace]=new WeakReference<Control>(control);
    }

    private void WorkbenchKeyboardFocusChanged(object sender,KeyboardFocusChangedEventArgs e)
    {
        if(e.NewFocus is Control control)TrackWorkspaceControlFocus(control);
    }

    private void TrackWorkspaceControlFocus(Control control)
    {
        if(!IsWithin(control,MainTabs)||!IsUsableControllerControl(control)
            ||AllTasksOverlay.Visibility==Visibility.Visible)return;
        _controllerFocusedControl=control;
        _controllerFocusedButton=control as Button;
        RememberFocus(control);
        RevealInCompactWorkspace(control);
    }

    internal void TrackWorkspaceFocusForQa(Control control)=>
        TrackWorkspaceControlFocus(control);

    internal void ForgetWorkspaceFocusForQa(int workspaceIndex)=>
        _workspaceFocus.Remove(workspaceIndex);

    internal bool HasUsableFocusWithinForQa(DependencyObject root)=>
        _controllerFocusedControl is { } control
        &&IsUsableControllerControl(control)&&IsWithin(control,root);

    private void FocusAndReveal(Control control)
    {
        _controllerFocusedControl=control;
        _controllerFocusedButton=control as Button;
        control.Focus();
        Keyboard.Focus(control);
        RememberFocus(control);
        // Crucial when the original panel is stacked into a touch-pannable
        // 910×512 ScrollViewer: D-pad targets must not remain offscreen.
        control.BringIntoView();
        RevealInCompactWorkspace(control);
    }

    private void RestoreWorkspaceFocus(int workspaceIndex)
    {
        if(MainTabs.SelectedIndex!=workspaceIndex
            || AllTasksOverlay.Visibility==Visibility.Visible)return;
        if(_workspaceFocus.TryGetValue(workspaceIndex,out var weak)
            && weak.TryGetTarget(out var control)
            && IsUsableControllerControl(control)
            && IsWithin(control,MainTabs))
        {
            FocusAndReveal(control);
            return;
        }

        // A remembered input or action may have become unavailable while the
        // overlay was open. Keep focus inside the selected workspace instead
        // of leaving it on the now-closed hub button.
        // Walk the realized TabControl tree: SelectedContent may still be null
        // during deferred WPF layout, while visible/enabled filters exclude hidden tabs.
        var fallback=WalkInteractiveControls(MainTabs)
            .FirstOrDefault(IsUsableControllerControl);
        if(fallback is not null)FocusAndReveal(fallback);
    }

    private bool IsUsableControllerButton(Button button) =>
        button.IsVisible && button.IsEnabled && button.Focusable
        && button.ActualHeight>=1 && button.ActualWidth>=1
        && (AllTasksOverlay.Visibility!=Visibility.Visible
            || IsWithin(button,AllTasksOverlay));

    private bool IsUsableControllerControl(Control c) =>
        c.IsVisible && c.IsEnabled && c.Focusable && c.ActualHeight>=1
        && c.ActualWidth>=1 && c is not TextBox {IsReadOnly:true}
        && (AllTasksOverlay.Visibility!=Visibility.Visible
            || IsWithin(c,AllTasksOverlay));

    private static bool IsWithin(DependencyObject child,DependencyObject ancestor)
    {
        for(DependencyObject? node=child;node is not null;node=VisualTreeHelper.GetParent(node))
            if(ReferenceEquals(node,ancestor)) return true;
        return false;
    }

    private static IEnumerable<Control> WalkInteractiveControls(DependencyObject root)
    {
        if(root is Button or TextBox or PasswordBox or ComboBox or CheckBox
            or ListBox or ListView)
        {
            yield return (Control)root;
            yield break; // Do not navigate through template toggle buttons or list items.
        }
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var child in WalkInteractiveControls(VisualTreeHelper.GetChild(root,i)))
                yield return child;
    }

    private bool ApplyControllerMenu(LauncherPadAction action)
    {
        if(_controllerMenu is not {IsOpen:true} menu)return false;
        var entries=menu.Items.OfType<MenuItem>().Where(i=>i.IsEnabled
            && i.Visibility==Visibility.Visible).ToArray();
        if(action==LauncherPadAction.Back)
        {
            menu.IsOpen=false;NavTools.Focus();return true;
        }
        if(entries.Length==0)return true;
        var index=Array.FindIndex(entries,i=>ReferenceEquals(Keyboard.FocusedElement,i));
        if(action is LauncherPadAction.Down or LauncherPadAction.Right)
            index=(index+1)%entries.Length;
        else if(action is LauncherPadAction.Up or LauncherPadAction.Left)
            index=index<0?entries.Length-1:(index-1+entries.Length)%entries.Length;
        else if(action==LauncherPadAction.Activate)
        {
            if(index>=0)
            {
                menu.IsOpen=false;
                entries[index].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,entries[index]));
            }
            return true;
        }
        if(index>=0){entries[index].Focus();Keyboard.Focus(entries[index]);}
        return true;
    }

    private void ApplyControllerAction(LauncherPadAction action)
    {
        if(ApplyControllerMenu(action))return;
        if(action==LauncherPadAction.Back)
        {
            // In an offscreen/remote WPF session the ComboBox popup may close
            // asynchronously on focus loss. Consume this B press anyway, so
            // it can never accidentally navigate out of a server form.
            if(_controllerOpenedCombo is { } dropdown)
            {
                dropdown.IsDropDownOpen=false;
                _controllerOpenedCombo=null;
                dropdown.Focus();
                return;
            }
            if(_controllerFocusedControl is ComboBox {IsDropDownOpen:true} opened)
            {opened.IsDropDownOpen=false;return;}
            HandleControllerBack();return;
        }
        var root=AllTasksOverlay.Visibility==Visibility.Visible
            ?(DependencyObject)AllTasksOverlay:WorkbenchRoot;
        var controls=WalkInteractiveControls(root).Where(IsUsableControllerControl).ToArray();
        Control? selected=(_controllerFocusedControl is not null
            && controls.Contains(_controllerFocusedControl))
            ?_controllerFocusedControl:Keyboard.FocusedElement as Control;
        if(selected is null || !controls.Contains(selected))selected=null;
        if(action==LauncherPadAction.Activate)
        {
            var chosen=selected as Button;
            if(chosen is not null && IsUsableControllerButton(chosen))
                chosen.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,chosen));
            else if(selected is CheckBox checkbox)
                checkbox.IsChecked=checkbox.IsChecked!=true;
            else if(selected is ComboBox combo)
            {
                // In remote/headless WPF Popup may auto-close immediately.
                // Toggle the controller's own state, not the unreliable IsDropDownOpen.
                var opening=!ReferenceEquals(_controllerOpenedCombo,combo);
                _controllerOpenedCombo=opening?combo:null;
                combo.IsDropDownOpen=opening;
            }
            else if(selected is TextBox or PasswordBox)
                OpenTouchKeyboard(this,new RoutedEventArgs());
            return;
        }
        if(action is not (LauncherPadAction.Up or LauncherPadAction.Down
            or LauncherPadAction.Left or LauncherPadAction.Right))return;
        if(selected is ComboBox expanded
            && ReferenceEquals(_controllerOpenedCombo,expanded)
            && action is LauncherPadAction.Up or LauncherPadAction.Down)
        {
            var allowed=Enumerable.Range(0,expanded.Items.Count)
                .Select(i=> expanded.Items[i] is not ComboBoxItem item || item.IsEnabled)
                .ToArray();
            var nextComboIndex=LauncherSelectionPolicy.Move(expanded.SelectedIndex,allowed,
                action==LauncherPadAction.Down?1:-1);
            if(nextComboIndex>=0)expanded.SelectedIndex=nextComboIndex;
            return;
        }
        if(selected is ListBox list
            && action is LauncherPadAction.Up or LauncherPadAction.Down)
        {
            // ListView derives from ListBox: use one tested path for both.
            // Skip disabled rows and scroll the selected item inside its own
            // ListView viewport, without activating downloads or account ops.
            var enabled=Enumerable.Range(0,list.Items.Count).Select(i=>
                (list.Items[i] as Control)?.IsEnabled!=false
                && (list.ItemContainerGenerator.ContainerFromIndex(i) as Control)?.IsEnabled!=false)
                .ToArray();
            var index=LauncherSelectionPolicy.Move(list.SelectedIndex,enabled,
                action==LauncherPadAction.Down?1:-1);
            if(index>=0)
            {
                list.SelectedIndex=index;
                list.ScrollIntoView(list.Items[index]);
                RevealInCompactWorkspace(list);
            }
            return;
        }
        var points=controls.Select(c=>
        {
            var p=c.TranslatePoint(new Point(c.ActualWidth/2,c.ActualHeight/2),WorkbenchRoot);
            return new LauncherFocusTarget(p.X,p.Y,true);
        }).ToArray();
        var next=LauncherPadPolicy.ChooseNext(points,
            selected is null?-1:Array.IndexOf(controls,selected),action);
        if(next>=0)
        {
            if(!ReferenceEquals(controls[next],_controllerOpenedCombo))
                _controllerOpenedCombo=null;
            FocusAndReveal(controls[next]);
        }
    }

    private void HandleControllerBack()
    {
        if(AllTasksOverlay.Visibility==Visibility.Visible)
        {
            CloseTaskHub(this,new RoutedEventArgs());
            return;
        }
        if(MainTabs.SelectedItem==ServersTab)
        {
            if(_fingerprintPanelOpen){SetWizardStep(1);return;}
            if(_advancedServerOpen){ToggleServerAdvanced(this,new RoutedEventArgs());return;}
            if(_wizardStep>0){WizardBack(this,new RoutedEventArgs());return;}
            if(_reviewingServerFromPlayers)
            {
                ReturnFromServerReviewToPlayers(this,new RoutedEventArgs());
                return;
            }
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
    internal string? ControllerFocusedControlNameForQa=>_controllerFocusedControl?.Name;
    internal bool ControllerComboPendingForQa=>_controllerOpenedCombo is not null;
    internal int ControllerBackHistoryDepthForQa=>_workspaceBackStack.Count;
    internal void SetControllerComboForQa(ComboBox combo)
    {
        _controllerFocusedControl=combo;
        _controllerOpenedCombo=combo;
    }
    internal void SetControllerFocusForQa(Control control)
    {
        _controllerOpenedCombo=null;
        FocusAndReveal(control);
    }
    internal void RestoreWorkspaceFocusForQa()=>RestoreWorkspaceFocus(MainTabs.SelectedIndex);
    internal bool HasSavedWorkspaceFocusForQa(int index)=>_workspaceFocus.TryGetValue(index,out var weak)
        && weak.TryGetTarget(out _);
    internal void ResetControllerHistoryForQa()
    {
        _workspaceBackStack.Clear();
        _trackedWorkspace=MainTabs.SelectedIndex;
    }
}
