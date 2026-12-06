using System.Diagnostics;
using System.Security.Principal;

namespace WoWRetailLauncher.Services;

/// <summary>
/// UAC is mandatory before any streaming-host entry mutation is possible.
/// No credentials, editable paths, scripts, or payloads are passed on CLI.
/// </summary>
internal static class StreamingHostElevation
{
    internal static bool IsAdministrator()
    {
        using var identity=WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    internal static bool ValidAdminArgs(string[] args) =>
        args.Length==2 && args[0]=="--streaming-host-admin"
        && StreamingEntryPolicy.KnownProvider(args[1]);

    internal static void Launch(string provider)
    {
        if(!StreamingEntryPolicy.KnownProvider(provider))
            throw new InvalidOperationException("Unknown streaming host.");
        var exe=Environment.ProcessPath;
        var plan=StreamingEntryPolicy.Review(provider,exe);
        if(!plan.Ready) throw new InvalidOperationException(plan.Heading);
        var start=new ProcessStartInfo(plan.LauncherPath)
        {
            UseShellExecute=true,Verb="runas",
            WorkingDirectory=plan.WorkingDirectory
        };
        start.ArgumentList.Add("--streaming-host-admin");
        start.ArgumentList.Add(provider);
        Process.Start(start);
    }
}
