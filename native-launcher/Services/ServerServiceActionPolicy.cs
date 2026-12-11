using System.IO;
using System.Security.Cryptography;
using System.Text;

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


/// <summary>Local, conservative boundary between fixed legacy services and a
/// newly provisioned instance. A durable, append-only host record is written
/// before provisioning. No record can authorize service activation.</summary>
internal enum InstanceOwnershipState { None, Uncertain, Recorded, Unavailable }

internal readonly record struct InstanceOwnershipSnapshot(InstanceOwnershipState State,string? Instance)
{
    internal bool Restricted => State!=InstanceOwnershipState.None;

    // This is a local receipt report, not a live service or database probe.
    // No hostnames, raw fingerprints, credentials, paths or connection data.
    internal string Report(bool currentConnectionVerified)
    {
        if(!currentConnectionVerified)
            return "Verify the current SSH connection before reviewing its local instance record.";
        var ownership=State switch
        {
            InstanceOwnershipState.Recorded=>"Local instance receipt: "+Instance,
            InstanceOwnershipState.Uncertain=>"Local provisioning outcome: uncertain",
            InstanceOwnershipState.Unavailable=>"Local ownership storage: unavailable",
            _=>"No local instance ownership record for this connection"
        };
        var databases=State==InstanceOwnershipState.Recorded
            ?"Database import: recorded locally; current state not checked"
            :"Database import: unverified";
        var next=State switch
        {
            InstanceOwnershipState.Recorded=>"Next: independently verify instance ownership and migration results before service registration.",
            InstanceOwnershipState.Uncertain=>"Next: review the original private provisioning attempt and receipt; do not retry an uncertain operation.",
            InstanceOwnershipState.Unavailable=>"Next: review local ownership storage; do not assume the server is untouched.",
            _=>"Next: review existing server setup or prepare a verified package."
        };
        return string.Join("\n",ownership,databases,
            "Database migrations: not verified for this instance",
            "worldserver / bnetserver: instance-specific readiness not verified",
            "Player administration / backup target: not verified for this instance",
            next,"Local review only. No server request sent.");
    }
}

internal sealed class ProvisionedServiceBoundary
{
    private readonly Dictionary<string,string?> _attempts=new(StringComparer.Ordinal);
    private readonly string? _directory;
    private bool _storageFault;

    internal ProvisionedServiceBoundary(string? directory=null)
    {
        _directory=directory;
    }

    private static bool ValidInstance(string instance) =>
        System.Text.RegularExpressions.Regex.IsMatch(instance,@"\Awowrs_[a-f0-9]{16}\z");
    private static bool ValidFingerprint(string fingerprint) =>
        System.Text.RegularExpressions.Regex.IsMatch(fingerprint,@"\ASHA256:[A-Za-z0-9+/]{43}\z");
    private string Marker(string fingerprint)
    {
        if(!ValidFingerprint(fingerprint))throw new InvalidDataException("Invalid pinned fingerprint.");
        return Path.Combine(_directory!,Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(fingerprint))).ToLowerInvariant()+".guard");
    }

    private static void RequireOrdinary(string path,bool directory)
    {
        var attrs=File.GetAttributes(path);
        if((attrs&FileAttributes.ReparsePoint)!=0||
            ((attrs&FileAttributes.Directory)!=0)!=directory)
            throw new InvalidDataException("Ownership record path refused.");
    }

    private bool DirectoryAvailable(bool create)
    {
        if(_directory is null)return false;
        // Never follow a redirected local ownership directory or its ancestors.
        var chain=new Stack<string>();
        for(DirectoryInfo? item=new DirectoryInfo(_directory);item is not null;item=item.Parent)
            chain.Push(item.FullName);
        while(chain.Count>0)
        {
            var path=chain.Pop();
            try{RequireOrdinary(path,true);}
            catch(DirectoryNotFoundException)
            {
                if(!create)return false;
                Directory.CreateDirectory(path);RequireOrdinary(path,true);
            }
            catch(FileNotFoundException)
            {
                if(!create)return false;
                Directory.CreateDirectory(path);RequireOrdinary(path,true);
            }
        }
        return true;
    }

    private string? ReadMarker(string fingerprint,out bool exists)
    {
        exists=false;
        if(!DirectoryAvailable(false))return null;
        var path=Marker(fingerprint);
        try{RequireOrdinary(path,false);}
        catch(FileNotFoundException){return null;}
        // Any existing marker blocks legacy actions, even if a partial write
        // or an older receipt cannot be interpreted.
        exists=true;
        using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
        if(input.Length>65536)return null;
        using var reader=new StreamReader(input,Encoding.UTF8);
        // A syntactically valid final line alone is not a receipt. Require a
        // complete ordered journal; overlapping attempts, unknown entries and
        // torn writes never establish a particular instance identity.
        var journal=reader.ReadToEnd();
        if(!journal.EndsWith("\n",StringComparison.Ordinal))return null;
        var entries=journal.Split('\n',StringSplitOptions.None);
        string? instance=null;
        for(var i=0;i<entries.Length-1;i+=2)
        {
            if(entries[i]!="pending")return null;
            if(i+1==entries.Length-1)return null;
            if(!ValidInstance(entries[i+1]))return null;
            instance=entries[i+1];
        }
        return instance;
    }

    private void Append(string fingerprint,string line)
    {
        if(_directory is null)return;
        try
        {
            DirectoryAvailable(true);
            var path=Marker(fingerprint);
            try{RequireOrdinary(path,false);}
            catch(FileNotFoundException){ }
            // Exclusive append; never replace or truncate a prior restriction.
            using var output=new FileStream(path,FileMode.Append,FileAccess.Write,FileShare.Read);
            var bytes=Encoding.UTF8.GetBytes(line+"\n");
            output.Write(bytes,0,bytes.Length);
            output.Flush(flushToDisk:true);
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _storageFault=true;
            throw new InvalidOperationException("Local ownership record unavailable.",ex);
        }
    }

    internal void Begin(string fingerprint)
    {
        if(!ValidFingerprint(fingerprint))
            throw new InvalidOperationException("Verified fingerprint required.");
        _attempts[fingerprint]=null;
        Append(fingerprint,"pending");
    }

    internal void RecordReceipt(string fingerprint,string instance)
    {
        if(!_attempts.ContainsKey(fingerprint)||!ValidInstance(instance))
            throw new InvalidOperationException("Unbound provisioning receipt.");
        Append(fingerprint,instance);
        _attempts[fingerprint]=instance;
    }

    internal InstanceOwnershipSnapshot Inspect(string fingerprint,string platform)
    {
        if(platform!="Linux")return new(InstanceOwnershipState.None,null);
        if(_storageFault)return new(InstanceOwnershipState.Unavailable,null);
        string? instance=null;
        bool blocked=_attempts.TryGetValue(fingerprint,out instance);
        if(_directory is not null&&ValidFingerprint(fingerprint))
        {
            try
            {
                var recorded=ReadMarker(fingerprint,out var exists);
                if(exists){blocked=true;instance=recorded;}
            }
            catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                _storageFault=true;
                return new(InstanceOwnershipState.Unavailable,null);
            }
        }
        return !blocked?new(InstanceOwnershipState.None,null)
            :instance is null?new(InstanceOwnershipState.Uncertain,null)
            :new(InstanceOwnershipState.Recorded,instance);
    }

    internal ServiceActionReadiness Review(string fingerprint,string platform,
        ServiceActionReadiness legacy)
    {
        var snapshot=Inspect(fingerprint,platform);
        if(snapshot.State==InstanceOwnershipState.None)return legacy;
        if(snapshot.State==InstanceOwnershipState.Unavailable)return StorageBlocked();
        var instance=snapshot.Instance;
        return new(false,false,false,false,"New instance not service-ready",
            instance is null
                ?"Provisioning outcome needs review. Legacy controls are blocked for this host; review the private provisioning receipt."
                :"Instance "+instance+" has imported databases only. Legacy controls target different units; migrations and readiness are not verified.");
    }

    private static ServiceActionReadiness StorageBlocked()=>new(false,false,false,false,
        "Local ownership record unavailable",
        "Linux service controls are blocked until the local ownership record can be reviewed. No service state is assumed.");
}
