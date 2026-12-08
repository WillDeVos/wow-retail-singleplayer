using System.IO;
using System.Text.Json;

namespace WoWRetailLauncher.Services;

// Read-only local application-list inspection. No provider API calls or writes.
public static class StreamingHostDiscovery
{
    public const string OwnedAppName="WoW Retail Single-Player Launcher";
    private const int MaxJsonBytes=1024*1024;
    public sealed record Snapshot(string Provider,string State,int OwnedEntries,bool ExactLauncherPath,
        string Guidance,string IdentityStatus="OwnerNotEstablished");

    public static IReadOnlyList<Snapshot> ScanDefaults(string programFiles,string launcherExe)
    {
        if(string.IsNullOrWhiteSpace(programFiles)||string.IsNullOrWhiteSpace(launcherExe))
            return new[]
            {
                new Snapshot("Apollo","Unavailable",0,false,"Installed launcher path is unknown."),
                new Snapshot("Sunshine","Unavailable",0,false,"Installed launcher path is unknown.")
            };
        return new[]
        {
            ReadAppList("Apollo",Path.Combine(programFiles,"Apollo","config","apps.json"),launcherExe),
            ReadAppList("Sunshine",Path.Combine(programFiles,"Sunshine","config","apps.json"),launcherExe)
        };
    }

    // Only the user may choose a non-default configuration; never infer or
    // rewrite provider settings to discover a custom installation.
    public static Snapshot ScanSelected(string provider,string path,string launcherExe)
    {
        if(provider is not ("Apollo" or "Sunshine"))
            return new Snapshot("Unknown","Unavailable",0,false,"Unsupported provider.");
        if(string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)
            || !string.Equals(Path.GetFileName(path),"apps.json",StringComparison.OrdinalIgnoreCase))
            return new Snapshot(provider,"Unavailable",0,false,
                "Choose a fully qualified apps.json file. No inspection was performed.");
        return ReadAppList(provider,path,launcherExe);
    }

    private static bool ExactCommand(string? command,string launcherExe)
    {
        if(string.IsNullOrWhiteSpace(command) || string.IsNullOrWhiteSpace(launcherExe))
            return false;
        var trimmed=command.Trim();
        if(trimmed.Length>=2 && trimmed[0]=='"' && trimmed[^1]=='"')
            trimmed=trimmed[1..^1];
        // Never interpret flags, arbitrary commands, variable expansion or
        // script arguments as the exact installed launcher executable.
        return string.Equals(trimmed,launcherExe,StringComparison.OrdinalIgnoreCase);
    }

    // Shared with the UAC registration review so read-only discovery and
    // write preflight cannot disagree about the same executable command.
    public static bool HasExactLauncherCommand(JsonElement entry,string launcherExe)
    {
        var cmd="";
        var detached="";
        var hasCmd=entry.TryGetProperty("cmd",out var command);
        if(hasCmd)
        {
            if(command.ValueKind!=JsonValueKind.String)return false;
            cmd=command.GetString()??"";
        }
        var hasDetached=entry.TryGetProperty("detached",out var array);
        if(hasDetached)
        {
            if(array.ValueKind!=JsonValueKind.Array)return false;
            if(array.GetArrayLength()>1)return false;
            if(array.GetArrayLength()==1)
            {
                if(array[0].ValueKind!=JsonValueKind.String)return false;
                detached=array[0].GetString()??"";
            }
        }
        // Both explicit launch mechanisms set: ambiguous, never claim Current.
        if(!string.IsNullOrWhiteSpace(cmd) && !string.IsNullOrWhiteSpace(detached))
            return false;
        return ExactCommand(cmd,launcherExe)||ExactCommand(detached,launcherExe);
    }

    public static Snapshot ReadAppList(string provider,string path,string launcherExe)
    {
        if(provider is not ("Apollo" or "Sunshine"))
            return new Snapshot("Unknown","Unavailable",0,false,"Unsupported streaming provider.");
        try
        {
            if(!File.Exists(path))
                return new Snapshot(provider,"NotFound",0,false,
                    "No default application list found; custom provider paths require selection.");
            var info=new FileInfo(path);
            if((info.Attributes&FileAttributes.ReparsePoint)!=0)
                return new Snapshot(provider,"Unavailable",0,false,"Linked config file not inspected.");
            if(info.Length>MaxJsonBytes)
                return new Snapshot(provider,"Unavailable",0,false,
                    "Application list exceeds the bounded read-only limit.");
            // Bounded stream read: protects even if another process grows its
            // config file after FileInfo.Length is checked. Never write.
            using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
            var buffer=new byte[MaxJsonBytes+1];
            var bytes=0;
            while(bytes<buffer.Length)
            {
                var read=stream.Read(buffer,bytes,buffer.Length-bytes);
                if(read==0)break;
                bytes+=read;
            }
            if(bytes>MaxJsonBytes)
                return new Snapshot(provider,"Unavailable",0,false,
                    "Application list exceeds the bounded read-only limit.");
            using var json=JsonDocument.Parse(buffer.AsMemory(0,bytes),
                new JsonDocumentOptions{MaxDepth=20});
            if(json.RootElement.ValueKind!=JsonValueKind.Object
                || !json.RootElement.TryGetProperty("apps",out var apps)
                || apps.ValueKind!=JsonValueKind.Array)
                return new Snapshot(provider,"Unavailable",0,false,"Unexpected application-list format.");
            var count=0;var exact=false;var alternatePathEntries=0;
            var matchingUuids=new List<string?>();
            foreach(var entry in apps.EnumerateArray())
            {
                if(entry.ValueKind!=JsonValueKind.Object)continue;
                var named=entry.TryGetProperty("name",out var name)
                    &&name.ValueKind==JsonValueKind.String
                    &&string.Equals(name.GetString(),OwnedAppName,
                        StringComparison.OrdinalIgnoreCase);
                var commandMatches=HasExactLauncherCommand(entry,launcherExe);
                if(!named)
                {
                    if(commandMatches)alternatePathEntries++;
                    continue;
                }
                count++;
                matchingUuids.Add(entry.TryGetProperty("uuid",out var uuid)
                    && uuid.ValueKind==JsonValueKind.String ? uuid.GetString():null);
                exact|=commandMatches;
            }
            var identity=StreamingProviderIdentity.Classify(provider,matchingUuids);
            if(count>1) return new Snapshot(provider,"Duplicates",count,false,
                "Multiple same-named entries: no changes made. Review each entry in the provider UI.",identity);
            // An exact launcher EXE already registered under another title is
            // NOT missing. A named entry alongside it also needs reconciliation.
            if(alternatePathEntries>0)
                return new Snapshot(provider,"PathConflict",count,false,
                    "Exact launcher executable is already listed under another app title. Do not create a duplicate; review in the provider UI.",identity);
            if(count==0) return new Snapshot(provider,"Missing",0,false,
                "Host detected. Its app list is readable, but the WoW launcher is not registered.",identity);
            return exact
                ?new Snapshot(provider,"Current",1,true,
                    "Matching name and exact executable command. Ownership is not independently proven.",identity)
                :new Snapshot(provider,"Stale",1,false,
                    "Same-named entry exists but no unambiguous exact executable command.",identity);
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
            or ArgumentException or NotSupportedException)
        {
            // No private config filenames, contents or credentials in the UI.
            return new Snapshot(provider,"Unavailable",0,false,
                "Provider application list could not be inspected safely.");
        }
    }
}
