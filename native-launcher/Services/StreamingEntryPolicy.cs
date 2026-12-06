using System.Text.Json;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// A plan to advertise ONLY the installed independent launcher in a local
/// streaming host. Never advertise, inspect, modify, or launch retail files.
/// Streaming clients (Artemis/Moonlight) require no local configuration.
/// </summary>
internal readonly record struct StreamingEntryPlan(
    bool Ready, string Provider, string Heading, string Explanation,
    string LauncherPath, string Command, string WorkingDirectory);

internal static class StreamingEntryPolicy
{
    internal const string Name="WoW Retail Single-Player";
    internal const string LocalWebUi="https://localhost:47990/";
    internal static bool KnownProvider(string? host) =>
        host is "Sunshine" or "Apollo";

    internal static StreamingEntryPlan Review(string? provider,string? runningExe)
    {
        if (!KnownProvider(provider))
            return Block("Choose Apollo or Sunshine","Only supported local streaming hosts can be managed.");
        if (string.IsNullOrWhiteSpace(runningExe)
            || !Path.IsPathFullyQualified(runningExe)
            || !runningExe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
            return Block("Installed native launcher required",
                "A compiled Windows launcher executable is needed; no Retail game binary will be configured.");
        try
        {
            var exe=Path.GetFullPath(runningExe);
            if(!Path.GetFileName(exe).Equals("WoW-Retail-Singleplayer.exe",
                StringComparison.OrdinalIgnoreCase)
                || exe.StartsWith(@"\\",StringComparison.Ordinal))
                return Block("Not a recognized native launcher",
                    "Select the installed original native launcher executable, not a game client or script.");
            var folder=Path.GetDirectoryName(exe);
            if(string.IsNullOrWhiteSpace(folder))
                return Block("Missing launcher directory","No launcher folder is available.");
            var cmd="\""+exe+"\"";
            return new(true,provider!,"Ready to review streaming entry",
                "The host entry opens the independent launcher. It does NOT start unsupported WoW gameplay. "+
                (provider=="Apollo"
                    ?"Apollo uses a cookie-authenticated Web UI; use its own editor after UAC approval."
                    :"Sunshine can use its documented local authenticated application API after UAC approval."),
                exe,cmd,folder);
        }
        catch(Exception ex) when(ex is ArgumentException or NotSupportedException
            or PathTooLongException)
        {
            return Block("Launcher path is invalid","The native executable location could not be validated.");
        }
    }

    private static StreamingEntryPlan Block(string heading,string explanation)=>
        new(false,"",heading,explanation,"","","");

    internal static (int Index,bool Conflict) ExistingIndex(string json)
    {
        // Sunshine's documented GET /api/apps returns an apps array. Refuse
        // ambiguity instead of silently changing another player's entries.
        using var root=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=20});
        if(root.RootElement.ValueKind!=JsonValueKind.Object
            || !root.RootElement.TryGetProperty("apps",out var apps)
            || apps.ValueKind!=JsonValueKind.Array)
            throw new InvalidDataException("Host did not return a documented apps list.");
        var indexes=new List<int>();
        foreach(var app in apps.EnumerateArray())
        {
            if(app.ValueKind!=JsonValueKind.Object
                || !app.TryGetProperty("name",out var name)
                || name.ValueKind!=JsonValueKind.String
                || !string.Equals(name.GetString(),Name,StringComparison.OrdinalIgnoreCase))
                continue;
            if(!app.TryGetProperty("index",out var index)
                || index.ValueKind!=JsonValueKind.Number
                || !index.TryGetInt32(out var id) || id<0)
                throw new InvalidDataException("Existing launcher entry has no stable index.");
            indexes.Add(id);
        }
        if(indexes.Count>1) return (-1,true);
        return (indexes.Count==0?-1:indexes[0],false);
    }

    internal static string CreateSunshinePayload(StreamingEntryPlan plan,int index)
    {
        if(!plan.Ready || plan.Provider!="Sunshine" || index< -1)
            throw new InvalidOperationException("Only a reviewed Sunshine entry can be saved.");
        return JsonSerializer.Serialize(new Dictionary<string,object>
        {
            ["name"]=Name, ["cmd"]=plan.Command,
            ["working-dir"]=plan.WorkingDirectory,["index"]=index,
            ["elevated"]=false,["auto-detach"]=true,["wait-all"]=true,
            ["exit-timeout"]=5,["exclude-global-prep-cmd"]=false,
            ["prep-cmd"]=Array.Empty<object>(),["detached"]=Array.Empty<string>(),
            ["output"]=""
        });
    }
}
