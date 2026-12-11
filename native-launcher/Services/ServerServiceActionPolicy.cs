namespace WoWRetailLauncher.Services;

/// <summary>
/// Pure, fail-closed service-control guidance. A fresh read-only status query
/// must identify the exact configured service before any change is offered.
/// No SSH, process, file, client, database or server operation occurs here.
/// </summary>
internal readonly record struct ServiceObservation(
    string Service, string Platform, bool SystemScope, string State,
    DateTimeOffset CheckedAtUtc);

internal readonly record struct ServiceActionReadiness(
    bool CanCheck, bool CanStart, bool CanStop, bool CanRestart,
    string Heading, string Guidance);

internal static class ServerServiceActionPolicy
{
    internal static string? ReadServiceState(string? reported, string? platform)
    {
        if (string.IsNullOrWhiteSpace(reported)) return null;
        if (platform=="Windows")
        {
            return reported.Trim() switch
            {
                "Running" => "running",
                "Stopped" => "stopped",
                _ => null
            };
        }
        if (platform!="Linux") return null;
        // An inactive *missing* unit must never be treated as an installed
        // service that the launcher can start.
        var fields=reported.Replace("\r","",StringComparison.Ordinal)
            .Split('\n',StringSplitOptions.RemoveEmptyEntries);
        if(fields.Length!=2
            || fields.Count(line=>line.Equals("LoadState=loaded",
                StringComparison.Ordinal))!=1) return null;
        var state=fields.FirstOrDefault(line=>line.StartsWith("ActiveState=",
            StringComparison.Ordinal));
        return state switch
        {
            "ActiveState=active" => "running",
            "ActiveState=inactive" or "ActiveState=failed" => "stopped",
            _ => null
        };
    }

    internal static ServiceActionReadiness Review(
        bool authenticated, bool identicalSavedSshIdentity, bool busy,
        string? service, string? platform, bool systemScope,
        ServiceObservation? lastRead, DateTimeOffset? nowUtc=null)
    {
        if (busy) return Block("Service request in progress",
            "The previous service operation has not completed. No second command can start.");
        if (!authenticated || !identicalSavedSshIdentity)
            return Block("Verify your server connection",
                "Open Server setup and verify the saved pinned SSH connection again.");
        if (service is not ("worldserver" or "bnetserver")
            || platform is not ("Windows" or "Linux"))
            return Block("Choose a supported server service",
                "Select the worldserver or bnetserver service and a Windows or Linux host.");
        if (systemScope && platform!="Linux")
            return Block("System service scope is Linux only",
                "Turn off Linux system service (sudo) for a Windows host.");

        // A service may change externally at any moment. Only a recent
        // read-only observation can inform the next guarded operation.
        var now=nowUtc??DateTimeOffset.UtcNow;
        if (lastRead is null
            || lastRead.Value.Service!=service
            || lastRead.Value.Platform!=platform
            || lastRead.Value.SystemScope!=systemScope
            || lastRead.Value.CheckedAtUtc>now
            || now-lastRead.Value.CheckedAtUtc>TimeSpan.FromMinutes(2))
            return new(true,false,false,false,"Check the service first",
                "Select Check status to query this server and service. Start, Stop and Restart stay disabled until a recent matching read-only status succeeds.");

        return lastRead.Value.State switch
        {
            "running" => new(true,false,true,true,"Service is running",
                service+" is running. Stop or Restart needs a separate confirmation; refresh Status after any change."),
            "stopped" => new(true,true,false,false,"Service is stopped",
                service+" is stopped. Start needs a separate confirmation; refresh Status after any change."),
            _ => new(true,false,false,false,"Status not confirmed",
                "This server did not return a recognized installed-service state. Check its service setup; no changes were made.")
        };
    }

    private static ServiceActionReadiness Block(string heading,string explanation) =>
        new(false,false,false,false,heading,explanation);
}


/// <summary>Session-local distinction between fixed legacy services and a new
/// provisioned instance. This never grants permission to start any service.
/// A changed SSH verification epoch does not clear an unresolved attempt.</summary>
internal sealed class ProvisionedServiceBoundary
{
    private readonly Dictionary<string,string?> _attempts=new(StringComparer.Ordinal);

    internal void Begin(string fingerprint)
    {
        if(string.IsNullOrWhiteSpace(fingerprint))
            throw new InvalidOperationException("Verified fingerprint required.");
        _attempts[fingerprint]=null;
    }

    internal void RecordReceipt(string fingerprint,string instance)
    {
        if(!_attempts.ContainsKey(fingerprint)||
            !System.Text.RegularExpressions.Regex.IsMatch(instance,@"\Awowrs_[a-f0-9]{16}\z"))
            throw new InvalidOperationException("Unbound provisioning receipt.");
        _attempts[fingerprint]=instance;
    }

    internal ServiceActionReadiness Review(string fingerprint,string platform,
        ServiceActionReadiness legacy)
    {
        if(platform!="Linux"||!_attempts.TryGetValue(fingerprint,out var instance))
            return legacy;
        return new(false,false,false,false,"New instance not service-ready",
            instance is null
                ?"Provisioning outcome needs review. Legacy controls are blocked for this host during this session."
                :"Instance "+instance+" has imported databases only. Legacy controls target different units; migrations and readiness are not verified.");
    }
}
