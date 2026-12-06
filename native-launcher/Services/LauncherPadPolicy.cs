namespace WoWRetailLauncher.Services;

// Pure, input-device-independent policy. The native XInput boundary is in the WPF shell.
public enum LauncherPadAction { None, Up, Down, Left, Right, Activate, Back }

public readonly record struct LauncherFocusTarget(double X, double Y, bool Available);

public sealed class LauncherPadPolicy
{
    public const ushort DpadUp=0x0001, DpadDown=0x0002, DpadLeft=0x0004,
        DpadRight=0x0008, ButtonA=0x1000, ButtonB=0x2000;
    private const ushort Directions=DpadUp|DpadDown|DpadLeft|DpadRight;
    private ushort _previous;
    private ushort _repeatingDirection;
    private long _nextRepeatAt;
    private bool _initialized;

    // A held button on reconnect or on window reactivation is never replayed.
    public void Reset() { _previous=0; _repeatingDirection=0; _nextRepeatAt=0; _initialized=false; }

    public LauncherPadAction Sample(ushort buttons, long milliseconds)
    {
        if (!_initialized)
        {
            _previous=buttons;
            _repeatingDirection=(ushort)(buttons&Directions);
            _nextRepeatAt=milliseconds+340;
            _initialized=true;
            return LauncherPadAction.None;
        }
        var rising=(ushort)(buttons & ~_previous);
        _previous=buttons;
        // B wins over A when both are pressed together; no unsafe default confirmation.
        if ((rising&ButtonB)!=0) return LauncherPadAction.Back;
        if ((rising&ButtonA)!=0 && (buttons&ButtonB)==0)
            return LauncherPadAction.Activate;

        var held=(ushort)(buttons&Directions);
        var direction=(ushort)(held&DpadUp)!=0?DpadUp:
            (held&DpadDown)!=0?DpadDown:
            (held&DpadLeft)!=0?DpadLeft:
            (held&DpadRight)!=0?DpadRight:(ushort)0;
        if (direction==0)
        {
            _repeatingDirection=0;
            _nextRepeatAt=0;
            return LauncherPadAction.None;
        }
        if (_repeatingDirection!=direction)
        {
            _repeatingDirection=direction;
            _nextRepeatAt=milliseconds+340;
        }
        else if (milliseconds<_nextRepeatAt)
            return LauncherPadAction.None;
        else
            _nextRepeatAt=milliseconds+170;

        return direction switch
        {
            DpadUp=>LauncherPadAction.Up,
            DpadDown=>LauncherPadAction.Down,
            DpadLeft=>LauncherPadAction.Left,
            DpadRight=>LauncherPadAction.Right,
            _=>LauncherPadAction.None
        };
    }

    // Geometry is WPF-independent and uses device-independent pixels.
    // No target means -1. At an edge, retain current focus rather than jumping
    // to an unrelated action or leaving the user with no usable selection.
    public static int ChooseNext(IReadOnlyList<LauncherFocusTarget> targets,
        int current, LauncherPadAction direction)
    {
        var valid=Enumerable.Range(0,targets.Count).Where(i=>
            targets[i].Available && double.IsFinite(targets[i].X)
            && double.IsFinite(targets[i].Y)).ToArray();
        if (valid.Length==0) return -1;
        if (!valid.Contains(current))
            return valid.OrderBy(i=>targets[i].Y).ThenBy(i=>targets[i].X).First();

        var p=targets[current];
        var candidates=valid.Where(i=>i!=current).Select(i=>
        {
            var dx=targets[i].X-p.X;
            var dy=targets[i].Y-p.Y;
            var primary=direction switch
            {
                LauncherPadAction.Up=>-dy,
                LauncherPadAction.Down=>dy,
                LauncherPadAction.Left=>-dx,
                LauncherPadAction.Right=>dx,
                _=>-1
            };
            var secondary=direction is LauncherPadAction.Left or LauncherPadAction.Right
                ?Math.Abs(dy):Math.Abs(dx);
            return new { Index=i, Primary=primary, Secondary=secondary };
        }).Where(x=>x.Primary>0.5)
            .OrderBy(x=>x.Primary+1.7*x.Secondary)
            .ThenBy(x=>x.Secondary).ThenBy(x=>x.Index).ToArray();
        return candidates.Length==0?current:candidates[0].Index;
    }
}
