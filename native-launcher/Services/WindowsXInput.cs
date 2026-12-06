using System.Runtime.InteropServices;

namespace WoWRetailLauncher.Services;

/// <summary>Windows XInput 1.4 only, no third-party native package.</summary>
internal static class WindowsXInput
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Gamepad
    {
        internal ushort Buttons;
        internal byte LeftTrigger,RightTrigger;
        internal short LX,LY,RX,RY;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        internal uint Packet;
        internal Gamepad Pad;
    }
    [DllImport("xinput1_4.dll",EntryPoint="XInputGetState",ExactSpelling=true)]
    private static extern uint GetState(uint index,out State state);

    internal static ushort ReadFirstConnected()
    {
        if(!OperatingSystem.IsWindows()) return 0;
        try
        {
            for(uint i=0;i<4;i++)
                if(GetState(i,out var state)==0) return state.Pad.Buttons;
        }
        catch(DllNotFoundException) {}
        catch(EntryPointNotFoundException) {}
        return 0;
    }
}
