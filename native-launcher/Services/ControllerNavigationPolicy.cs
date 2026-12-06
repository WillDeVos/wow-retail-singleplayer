namespace WoWRetailLauncher.Services;

// XInput button masks (Microsoft xinput.h). Synthetic-friendly edge policy;
// holding a button never accidentally triggers repeated system changes.
internal enum ControllerAction { None, PreviousButton, NextButton, Activate, Back }

internal static class ControllerNavigationPolicy
{
    internal const ushort Up=0x0001, Down=0x0002, Left=0x0004,
        Right=0x0008, A=0x1000, B=0x2000;
    internal static ControllerAction Next(ushort previous,ushort current)
    {
        var pressed=(ushort)(current & ~previous);
        if((pressed&B)!=0) return ControllerAction.Back;
        if((pressed&A)!=0) return ControllerAction.Activate;
        if((pressed&(Up|Left))!=0) return ControllerAction.PreviousButton;
        if((pressed&(Down|Right))!=0) return ControllerAction.NextButton;
        return ControllerAction.None;
    }
}
