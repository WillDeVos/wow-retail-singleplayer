using System.IO;
using System.Text.Json;

namespace WoWRetailLauncher.Services;

// Read-only default-location discovery. No provider API requests, credentials,
// registry writes, process start, config mutations or service control.
public static class StreamingHostDiscovery
{
    public const string OwnedAppName="WoW Retail Single-Player Launcher";
    public sealed record Snapshot(string Provider,string State,int OwnedEntries,bool ExactLauncherPath,
        string Guidance);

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

    public static Snapshot ReadAppList(string provider,string path,string launcherExe)
    {
        if(provider is not ("Apollo" or "Sunshine"))
            return new Snapshot("Unknown","Unavailable",0,false,"Unsupported streaming provider.");
        try
        {
            if(!File.Exists(path))
                return new Snapshot(provider,"NotFound",0,false,
                    "No default application list found. Custom provider configuration locations are not inspected.");
            var info=new FileInfo(path);
            if((info.Attributes&FileAttributes.ReparsePoint)!=0)
                return new Snapshot(provider,"Unavailable",0,false,"Linked config file not inspected.");
            if(info.Length>1024*1024)
                return new Snapshot(provider,"Unavailable",0,false,"Application list exceeds the read-only inspection limit.");
            using var json=JsonDocument.Parse(File.ReadAllText(path));
            if(json.RootElement.ValueKind!=JsonValueKind.Object
                || !json.RootElement.TryGetProperty("apps",out var apps)
                || apps.ValueKind!=JsonValueKind.Array)
                return new Snapshot(provider,"Unavailable",0,false,"Unexpected application-list format.");
            var count=0;
            var exact=false;
            foreach(var entry in apps.EnumerateArray())
            {
                if(entry.ValueKind!=JsonValueKind.Object
                    || !entry.TryGetProperty("name",out var name)
                    || name.ValueKind!=JsonValueKind.String
                    || !string.Equals(name.GetString(),OwnedAppName,StringComparison.OrdinalIgnoreCase))
                    continue;
                count++;
                if(entry.TryGetProperty("cmd",out var command)
                    && command.ValueKind==JsonValueKind.String)
                {
                    var value=command.GetString()?.Trim()??string.Empty;
                    // Accept only a command consisting of the EXE path (with optional quotes).
                    // Never execute or expand provider-supplied commands.
                    if(value.Length>=2 && value[0]=='"' && value[^1]=='"')
                        value=value[1..^1];
                    exact |= string.Equals(value,launcherExe,StringComparison.OrdinalIgnoreCase);
                }
            }
            if(count>1) return new Snapshot(provider,"Duplicates",count,false,
                "Multiple owned application names found. Manual reconciliation is required; nothing was changed.");
            if(count==0) return new Snapshot(provider,"Missing",0,false,
                "No owned launcher entry found. Read-only inspection only.");
            return exact
                ?new Snapshot(provider,"Current",1,true,"Owned entry points to this launcher executable.")
                :new Snapshot(provider,"Stale",1,false,
                    "Owned entry exists but does not point exactly to this launcher executable.");
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
            or ArgumentException or NotSupportedException)
        {
            // Do not surface potentially sensitive provider paths or malformed JSON.
            return new Snapshot(provider,"Unavailable",0,false,
                "Provider application list could not be inspected safely.");
        }
    }
}
