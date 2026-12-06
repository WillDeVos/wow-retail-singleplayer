using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>
/// D-pad cycles real visible enabled WPF buttons; A raises the same Click
/// routed event as touch/mouse; B invokes caller's explicit Back behavior.
/// Held buttons trigger once, with no synthetic key injection.
/// </summary>
internal sealed class GamepadButtonNavigator : IDisposable
{
    private readonly Window _window;
    private readonly Func<IEnumerable<ButtonBase>> _activeButtons;
    private readonly Action _back;
    private readonly DispatcherTimer _timer;
    private ushort _previousButtons;

    internal GamepadButtonNavigator(Window window,
        Func<IEnumerable<ButtonBase>> activeButtons,Action back)
    {
        _window=window;
        _activeButtons=activeButtons;
        _back=back;
        _timer=new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval=TimeSpan.FromMilliseconds(90)
        };
        _timer.Tick+=(_,_)=>Poll();
    }

    internal void Start()=>_timer.Start();
    internal void Stop()=>_timer.Stop();
    public void Dispose()=>Stop();

    private void Poll()
    {
        if(!_window.IsActive)
        {
            _previousButtons=0;
            return;
        }
        Handle(WindowsXInput.ReadFirstConnected());
    }

    // Public to the assembly's synthetic WPF probe only; never accesses XInput.
    internal void Handle(ushort buttons)
    {
        var action=ControllerNavigationPolicy.Next(_previousButtons,buttons);
        _previousButtons=buttons;
        if(action==ControllerAction.None) return;
        if(action==ControllerAction.Back)
        {
            _back();
            return;
        }
        var buttonsInScope=_activeButtons()
            .Where(x=>x.IsVisible && x.IsEnabled && x.Focusable)
            .Distinct().ToList();
        if(buttonsInScope.Count==0) return;
        var current=buttonsInScope.FindIndex(x=>x.IsKeyboardFocusWithin);
        if(action is ControllerAction.NextButton or ControllerAction.PreviousButton)
        {
            var next=action==ControllerAction.NextButton?1:-1;
            var target=buttonsInScope[(current<0?next==1?0:buttonsInScope.Count-1:
                (current+next+buttonsInScope.Count)%buttonsInScope.Count)];
            target.Focus();
            Keyboard.Focus(target);
            return;
        }
        if(action==ControllerAction.Activate)
        {
            if(current<0)
            {
                buttonsInScope[0].Focus();
                Keyboard.Focus(buttonsInScope[0]);
            }
            else
            {
                var focused=buttonsInScope[current];
                if(focused.IsEnabled && focused.IsVisible)
                    focused.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,focused));
            }
        }
    }

    internal static IEnumerable<ButtonBase> DescendantButtons(DependencyObject root)
    {
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
        {
            var item=VisualTreeHelper.GetChild(root,i);
            if(item is Button button) yield return button;
            foreach(var nested in DescendantButtons(item)) yield return nested;
        }
    }
}
