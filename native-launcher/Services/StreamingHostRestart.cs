using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Explicit, separately elevated Windows Service restart of ONLY the selected
/// verified Apollo/Sunshine host. Never auto-restarts after registration.
/// No shell, scripts, configurable service names, or provider config writes.
/// </summary>
public static class StreamingHostRestart
{
    private const uint ScManagerConnect = 0x0001;
    private const uint ServiceQueryConfig = 0x0001;
    private const uint ServiceQueryStatus = 0x0004;
    private const uint ServiceStart = 0x0010;
    private const uint ServiceStop = 0x0020;
    private const uint ServiceControlStop = 0x00000001;
    private const uint ServiceStopped = 1;
    private const uint ServiceRunning = 4;
    private const int MaxConfigBytes = 65536;

    public sealed record Target(string Provider, string ServiceName, string ServiceExecutable);
    public sealed record Check(string State, string Guidance)
    {
        public bool CanRestart => State == "Ready";
    }

    /// <summary>Fail-closed, exact service identity established from the installed host.</summary>
    public static Target? Resolve(string provider, string programFiles)
    {
        if (provider is not ("Apollo" or "Sunshine")
            || string.IsNullOrWhiteSpace(programFiles)
            || !Path.IsPathFullyQualified(programFiles))
            return null;
        return new Target(provider,
            provider == "Apollo" ? "ApolloService" : "SunshineService",
            Path.Combine(programFiles, provider, "tools", "sunshinesvc.exe"));
    }

    public static bool MatchesServiceExecutable(string? imagePath, string expected)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || string.IsNullOrWhiteSpace(expected))
            return false;
        var path = imagePath.Trim();
        if (path.Length >= 2 && path[0] == '"' && path[^1] == '"')
            path = path[1..^1];
        // Reject service wrappers, extra arguments, relative names, or other binaries.
        return Path.IsPathFullyQualified(path)
            && string.Equals(Path.GetFullPath(path), Path.GetFullPath(expected),
                StringComparison.OrdinalIgnoreCase);
    }

    public static Check Inspect(string provider, string launcherExe)
    {
        if (LauncherRuntimeChannel.IsRp6PortableQa)
            return new("IsolatedQa", "Portable QA cannot restart streaming services.");
        var target = Resolve(provider,
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        if (target is null)
            return new("Unsupported", "Select Apollo or Sunshine.");
        if (string.IsNullOrWhiteSpace(launcherExe)
            || StreamingRegistration.Inspect(provider, launcherExe).Decision != "AlreadyCurrent")
            return new("Unregistered",
                "Register this exact launcher in the selected host first.");
        if (!OperatingSystem.IsWindows())
            return new("Unavailable", "Host restart requires Windows.");
        IntPtr manager = IntPtr.Zero, service = IntPtr.Zero;
        try
        {
            manager = OpenSCManager(null, null, ScManagerConnect);
            if (manager == IntPtr.Zero) return new("Unavailable", "Cannot inspect service manager.");
            service = OpenService(manager, target.ServiceName,
                ServiceQueryConfig | ServiceQueryStatus);
            if (service == IntPtr.Zero)
                return new("NotInstalled", target.ServiceName + " not accessible.");
            if (!ReadVerifiedBinary(service, target.ServiceExecutable))
                return new("WrongService", "Service executable did not match the selected host. Refusing restart.");
            var state = ReadState(service);
            return state == ServiceRunning
                ? new("Ready", target.ServiceName + " is running. Manual restart is available.")
                : new("NotRunning", target.ServiceName + " is not running. Restart is disabled.");
        }
        catch (Exception ex) when (ex is Win32Exception or IOException
            or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            return new("Unavailable", "Service cannot be verified read-only.");
        }
        finally
        {
            if (service != IntPtr.Zero) CloseServiceHandle(service);
            if (manager != IntPtr.Zero) CloseServiceHandle(manager);
        }
    }

    public static Process StartElevated(string provider)
    {
        if (Resolve(provider, Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFiles)) is null)
            throw new ArgumentException("Unsupported streaming host.", nameof(provider));
        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
            throw new InvalidOperationException("Launcher executable is not available.");
        var start = new ProcessStartInfo(exe)
        {
            UseShellExecute = true,
            Verb = "runas",
            WorkingDirectory = Path.GetDirectoryName(exe)!
        };
        start.ArgumentList.Add("--restart-streaming-host");
        start.ArgumentList.Add(provider);
        return Process.Start(start) ??
            throw new InvalidOperationException("Windows UAC restart helper could not launch.");
    }

    /// <summary>Only invoked inside the UAC-elevated SAME launcher executable.
    /// 0 = restarted & running; all nonzero results are failures/refusals.</summary>
    public static int RestartElevated(string provider)
    {
        if (LauncherRuntimeChannel.IsRp6PortableQa || !OperatingSystem.IsWindows())
            return 8;
        var target = Resolve(provider, Environment.GetFolderPath(
            Environment.SpecialFolder.ProgramFiles));
        if (target is null) return 2;
        using var identity = WindowsIdentity.GetCurrent();
        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            return 3;

        // Reconfirm the exact, registered launcher even after user approved UAC.
        if (Inspect(provider, Environment.ProcessPath ?? string.Empty).State != "Ready")
            return 4;

        IntPtr manager = IntPtr.Zero, service = IntPtr.Zero;
        try
        {
            manager = OpenSCManager(null, null, ScManagerConnect);
            if (manager == IntPtr.Zero) return 5;
            service = OpenService(manager, target.ServiceName,
                ServiceQueryConfig | ServiceQueryStatus | ServiceStart | ServiceStop);
            if (service == IntPtr.Zero || !ReadVerifiedBinary(service, target.ServiceExecutable)
                || ReadState(service) != ServiceRunning)
                return 6;

            // Give the unelevated UI time to display "RP6 may disconnect."
            Thread.Sleep(1500);
            if (!ControlService(service, ServiceControlStop, out _))
                return 7;
            if (!WaitForState(service, ServiceStopped, TimeSpan.FromSeconds(35)))
                return 9;
            if (!StartService(service, 0, IntPtr.Zero))
                return 10;
            return WaitForState(service, ServiceRunning, TimeSpan.FromSeconds(35)) ? 0 : 11;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException
            or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            return 12;
        }
        finally
        {
            if (service != IntPtr.Zero) CloseServiceHandle(service);
            if (manager != IntPtr.Zero) CloseServiceHandle(manager);
        }
    }

    private static bool WaitForState(IntPtr service, uint wanted, TimeSpan timeout)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < timeout)
        {
            if (ReadState(service) == wanted) return true;
            Thread.Sleep(500);
        }
        return ReadState(service) == wanted;
    }

    private static uint ReadState(IntPtr service)
    {
        var status = new ServiceStatusProcess();
        if (!QueryServiceStatusEx(service, 0, ref status,
                Marshal.SizeOf<ServiceStatusProcess>(), out _))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        return status.CurrentState;
    }

    private static bool ReadVerifiedBinary(IntPtr service, string expected)
    {
        QueryServiceConfig(service, IntPtr.Zero, 0, out var length);
        if (length <= 0 || length > MaxConfigBytes) return false;
        var allocation = Marshal.AllocHGlobal(length);
        try
        {
            if (!QueryServiceConfig(service, allocation, length, out _))
                return false;
            var config = Marshal.PtrToStructure<ServiceConfig>(allocation);
            return MatchesServiceExecutable(
                Marshal.PtrToStringUni(config.BinaryPath), expected);
        }
        finally { Marshal.FreeHGlobal(allocation); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatusProcess
    {
        public uint ServiceType, CurrentState, ControlsAccepted, Win32ExitCode,
            ServiceSpecificExitCode, CheckPoint, WaitHint, ProcessId, ServiceFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatus
    {
        public uint ServiceType, CurrentState, ControlsAccepted, Win32ExitCode,
            ServiceSpecificExitCode, CheckPoint, WaitHint;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceConfig
    {
        public uint ServiceType, StartType, ErrorControl;
        public IntPtr BinaryPath, LoadOrderGroup;
        public uint TagId;
        public IntPtr Dependencies, StartName, DisplayName;
    }

    [DllImport("advapi32.dll", EntryPoint = "OpenSCManagerW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManager(string? machine, string? database, uint access);
    [DllImport("advapi32.dll", EntryPoint = "OpenServiceW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenService(IntPtr manager, string name, uint access);
    [DllImport("advapi32.dll", EntryPoint = "CloseServiceHandle", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr handle);
    [DllImport("advapi32.dll", EntryPoint = "QueryServiceConfigW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceConfig(IntPtr service, IntPtr config, int size, out int needed);
    [DllImport("advapi32.dll", EntryPoint = "QueryServiceStatusEx", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceStatusEx(IntPtr service, int level,
        ref ServiceStatusProcess status, int size, out int needed);
    [DllImport("advapi32.dll", EntryPoint = "ControlService", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ControlService(IntPtr service, uint control, out ServiceStatus status);
    [DllImport("advapi32.dll", EntryPoint = "StartServiceW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StartService(IntPtr service, uint count, IntPtr args);
}
