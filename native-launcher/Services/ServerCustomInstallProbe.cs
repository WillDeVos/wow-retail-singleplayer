using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>A bounded, opt-in and read-only search at ONE user-supplied absolute
/// Linux directory. No find, cat, sudo, wildcard expansion, secrets or writes.
/// Never infer authentication or build compatibility from these file flags.</summary>
internal static class ServerCustomInstallProbe
{
    private static readonly Regex SafeAbsolutePath=new(
        @"^/[A-Za-z0-9._/-]{2,179}$",RegexOptions.Compiled);

    internal static bool TryCommand(string? input,out string command,out string reason)
    {
        command="";
        var path=input?.Trim()??"";
        if(!SafeAbsolutePath.IsMatch(path) || path.Contains("//",StringComparison.Ordinal)
           || path.Split('/',StringSplitOptions.RemoveEmptyEntries)
               .Any(part=>part is "." or ".."))
        {
            reason="Enter one absolute Linux directory, for example /opt/trinitycore. "+
                "Only letters, digits, dot, underscore, dash and slash are accepted.";
            return false;
        }
        // Path cannot introduce shell syntax. Fixed checks only under this path.
        var script="p=\""+path+"\"; "+
            "printf \"directory=\"; if test -d \"$p\"; then echo found; else echo not-found; fi; "+
            "printf \"world=\"; if test -x \"$p/worldserver\" || test -x \"$p/bin/worldserver\" || test -x \"$p/build/bin/worldserver\"; then echo found; else echo not-found; fi; "+
            "printf \"bnet=\"; if test -x \"$p/bnetserver\" || test -x \"$p/bin/bnetserver\" || test -x \"$p/build/bin/bnetserver\"; then echo found; else echo not-found; fi; "+
            "printf \"config=\"; if test -f \"$p/etc/worldserver.conf\" || test -f \"$p/worldserver.conf\"; then echo found; else echo not-found; fi; "+
            "printf \"source=\"; if test -d \"$p/src/server/game\"; then echo found; else echo not-found; fi";
        command="bash -lc '"+script+"'";
        reason="Read-only checks of one directory; no credentials, directory listing or service commands.";
        return true;
    }

    internal static Finding Parse(string output)
    {
        var allowed=new HashSet<string>(StringComparer.Ordinal)
        {"directory","world","bnet","config","source"};
        var data=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(var line in output.Split('\n',StringSplitOptions.RemoveEmptyEntries))
        {
            var sep=line.IndexOf('=');
            if(sep<1 || sep>12)continue;
            var key=line[..sep].Trim();
            var value=line[(sep+1)..].Trim();
            if(allowed.Contains(key) && value is "found" or "not-found")
                data[key]=value;
        }
        if(data.Count!=allowed.Count || allowed.Any(key=>!data.ContainsKey(key)))
            throw new InvalidOperationException("Read-only directory inspection returned incomplete flags.");
        return new Finding(data["directory"]=="found",data["world"]=="found",
            data["bnet"]=="found",data["config"]=="found",data["source"]=="found");
    }

    internal sealed record Finding(bool Directory,bool World,bool Bnet,
        bool Config,bool Source)
    {
        internal string Summary()
        {
            if(!Directory)return "Directory not found or inaccessible. SSH remains connected; no files changed.";
            if(!World && !Bnet)
                return Source
                    ?"Source tree candidate found, but no executable at the checked paths. Build and compatibility remain unverified."
                    :"Folder exists, but no server executable at the checked paths. A different layout may exist.";
            return "Candidate executable(s): worldserver "+(World?"found":"not seen")+
                ", bnetserver "+(Bnet?"found":"not seen")+
                ". Configuration: "+(Config?"present":"not seen")+
                ". Installation, version, database and 71240 login compatibility NOT verified.";
        }
    }
}

/// <summary>Separate server-releases context: a SHA/filename is only a
/// candidate, never proof that 12.1.7.71240 authenticates.</summary>
internal static class ServerLinuxReleasePolicy
{
    internal const string RequestedOriginalBuild="12.1.7.71240";
    internal static bool IsLinux71240Candidate(ReleaseAsset asset)=>
        asset.Component=="Server" && asset.Platform=="Linux"
        && asset.Sha256 is {Length:64} sha
        && sha.All(Uri.IsHexDigit)
        && asset.Name.Contains("71240",StringComparison.Ordinal);

    internal static string GuidedPackageStatus(int candidates,bool fresh=true)=>
        !fresh
        ?"Installer availability has not been checked successfully. Choose Recheck installer availability. Nothing can be installed from an old or failed release check."
        :candidates==0
        ?"No verified compatible 12.1.7.71240 Linux server package is available. "+
         "Generic Windows releases, licenses and metadata files are not installation packages."
        :candidates+" Linux server file-name candidate(s) mention 71240. "+
         "Authentication/build compatibility is NOT verified; guided download and staging stay blocked.";

    internal static string ClientCompatibility(string? selected,string pinned)
    {
        var version=string.IsNullOrWhiteSpace(selected)?"not yet selected":selected;
        return "Gameplay NOT ready. Selected retail client: "+version+
            ". Requested ORIGINAL client: "+RequestedOriginalBuild+
            (version==RequestedOriginalBuild?" (matching the requested copy).":
             " (different build; choose the verified 71240 copy).")+
            " Current TrinityCore server pin: "+pinned+
            ". Authentic 71240 login compatibility is NOT verified.";
    }
}


// Customer-facing evidence summary. Presence of files, tools or a process
// cannot establish instance ownership, database migrations or game readiness.
internal static class ServerSetupReadinessPresentation
{
    internal static string Describe(bool verified,ServerInventory? inventory,
        ServerCustomInstallProbe.Finding? custom,bool folderChecked,bool folderReady)
    {
        if(!verified)
            return "Connection: verify SSH\nServer software: not verified\nDatabase and services: not verified\nPrivate folder: not checked for this connection";
        var linux=inventory is {Platform:"Linux"};
        var candidate=linux&&(inventory!.ManagedServiceDetected
            ||inventory.WorldBinary=="found"||inventory.BnetBinary=="found"
            ||inventory.WorldProcess=="running"||inventory.BnetProcess=="running")
            ||custom is {Directory:true}&&(custom.World||custom.Bnet);
        var software=candidate?"Server software: candidate detected; version and ownership not verified"
            :"Server software: not confirmed; inspect an existing folder or check installer availability";
        var tools=linux&&inventory!.DatabaseTools=="found"?"found":"not confirmed";
        var archive=linux&&inventory!.ArchiveTool=="found"?"found":"not confirmed";
        var build=linux&&inventory!.BuildTools=="found"?"found":"not confirmed";
        var folder=folderChecked?(folderReady?"checked; reusable":"checked; not found"):"not checked";
        return string.Join("\n","Connection: SSH verified in this session",software,
            "Database tools: "+tools+" | Archive tool: "+archive+" | Build tools: "+build,
            "Schemas and migrations: not verified","Game services: instance readiness not verified",
            "Private folder: "+folder);
    }
}
