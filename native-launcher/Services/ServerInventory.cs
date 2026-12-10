using System.Text;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>Read-only, pinned-key SSH inventory. Fixed commands only; no sudo,
/// uploaded scripts, secret files, mutations, or automatic service operations.</summary>
public sealed record ServerInventory(
    string Platform, string Os, string Architecture, string CpuCount, string HomeDiskFree,
    string WorldProcess, string BnetProcess, string UserWorldService,
    string UserBnetService, string SystemWorldService, string SystemBnetService,
    string DatabaseService, string DatabaseTools, string WorldBinary, string BnetBinary)
{
    public string ArchiveTool {get;init;}="unknown";
    public string BuildTools {get;init;}="unknown";

    public string InstallPreparationSummary() =>
        $"Preflight: tar {ArchiveTool}; source-build tools {BuildTools}; database tools {DatabaseTools}, service {DatabaseService}. "+
        "Database authentication, schema, package dependencies and installation are not verified.";

    public bool ManagedServiceDetected =>
        UserWorldService is "active" or "inactive" or "failed" ||
        UserBnetService is "active" or "inactive" or "failed" ||
        SystemWorldService is "active" or "inactive" or "failed" ||
        SystemBnetService is "active" or "inactive" or "failed";

    public string Summary()
    {
        if (Platform=="Windows")
            return $"Operating system: {Os}\nExisting server discovery: Windows-specific inventory is limited to the SSH host check. No running service was changed.\nYou can stage verified packages and manage previously configured services.";
        var status=ManagedServiceDetected?"Managed systemd services detected.":"No wowrs-managed service units detected in standard locations; other installations may exist.";
        var binaries=WorldBinary=="found" || BnetBinary=="found"
            ? "At least one server executable detected on PATH or in standard private folders."
            : "No known executable detected in standard locations; this does NOT prove the server is absent.";
        return $"Linux: {Os} ({Architecture}), CPUs: {CpuCount}, free home disk: {HomeDiskFree}\n"+
            $"Existing processes: worldserver {WorldProcess}, bnetserver {BnetProcess}\n"+
            $"World service: user={UserWorldService}, system={SystemWorldService}\n"+
            $"Bnet service: user={UserBnetService}, system={SystemBnetService}\n"+
            $"MariaDB/MySQL: service={DatabaseService}, tools={DatabaseTools}\n"+
            status+"\n"+binaries;
    }
}

public static class ServerInventoryProbe
{
    // Do NOT interpolate hostnames, user names, passwords or paths into a shell script.
    // Response contains fixed, sanitized key/value flags only.
    private const string LinuxInspection = """
        bash -lc 'printf "os="; uname -s 2>/dev/null || echo unknown
        printf "arch="; uname -m 2>/dev/null || echo unknown
        printf "cpus="; getconf _NPROCESSORS_ONLN 2>/dev/null || echo unknown
        printf "free="; df -h "$HOME" 2>/dev/null | tail -n 1 | tr -s " " | cut -d " " -f 4
        printf "world_process="; if pgrep -x worldserver >/dev/null 2>&1; then echo running; else echo not-seen; fi
        printf "bnet_process="; if pgrep -x bnetserver >/dev/null 2>&1; then echo running; else echo not-seen; fi
        printf "user_world="; if systemctl --user list-unit-files wowrs-worldserver.service --no-legend --no-pager 2>/dev/null | grep -q wowrs-worldserver.service; then systemctl --user is-active wowrs-worldserver.service 2>/dev/null || true; else echo not-found; fi
        printf "user_bnet="; if systemctl --user list-unit-files wowrs-bnetserver.service --no-legend --no-pager 2>/dev/null | grep -q wowrs-bnetserver.service; then systemctl --user is-active wowrs-bnetserver.service 2>/dev/null || true; else echo not-found; fi
        printf "system_world="; if systemctl list-unit-files wowrs-worldserver.service --no-legend --no-pager 2>/dev/null | grep -q wowrs-worldserver.service; then systemctl is-active wowrs-worldserver.service 2>/dev/null || true; else echo not-found; fi
        printf "system_bnet="; if systemctl list-unit-files wowrs-bnetserver.service --no-legend --no-pager 2>/dev/null | grep -q wowrs-bnetserver.service; then systemctl is-active wowrs-bnetserver.service 2>/dev/null || true; else echo not-found; fi
        printf "db_service="; systemctl is-active mariadb.service 2>/dev/null || systemctl is-active mysql.service 2>/dev/null || echo unknown
        printf "db_tools="; if command -v mariadb >/dev/null 2>&1 || command -v mysql >/dev/null 2>&1; then echo found; else echo unknown; fi
        printf "archive_tool="; if command -v tar >/dev/null 2>&1; then echo found; else echo not-seen; fi
        printf "build_tools="; if command -v git >/dev/null 2>&1 && command -v cmake >/dev/null 2>&1 && command -v c++ >/dev/null 2>&1 && command -v pkg-config >/dev/null 2>&1; then echo found; else echo incomplete; fi
        printf "world_binary="; if command -v worldserver >/dev/null 2>&1 || test -x "$HOME/wowrs/worldserver" || test -x "$HOME/server/bin/worldserver"; then echo found; else echo not-seen; fi
        printf "bnet_binary="; if command -v bnetserver >/dev/null 2>&1 || test -x "$HOME/wowrs/bnetserver" || test -x "$HOME/server/bin/bnetserver"; then echo found; else echo not-seen; fi'
        """;

    // CRLF from a Windows WPF source file is not valid inside Bash tokens.
    // Normalize BEFORE SSH sends the script. This fixes cut's "4\r" field
    // and "unexpected end of file" from "fi\r", never loosening SSH pinning.
    public static string FixedLinuxCommand => LinuxInspection.Replace("\r", "", StringComparison.Ordinal);

    public static async Task<ServerInventory> InspectAsync(RemoteServer remote,
        RemoteProfile profile,CancellationToken ct)
    {
        RemoteServer.Validate(profile);
        if(profile.Platform=="Windows")
        {
            var name=await remote.CommandAsync(profile,"cmd.exe /c ver",ct);
            return new ServerInventory(profile.Platform,Safe(name),"unknown","unknown","unknown",
                "unknown","unknown","unknown","unknown","unknown","unknown",
                "unknown","unknown","unknown","unknown");
        }
        var result=await remote.CommandAsync(profile,FixedLinuxCommand,ct);
        return ParseLinux(result);
    }

    public static ServerInventory ParseLinux(string result)
    {
        var approved=new HashSet<string>(StringComparer.Ordinal)
        {
            "os","arch","cpus","free","world_process","bnet_process",
            "user_world","user_bnet","system_world","system_bnet",
            "db_service","db_tools","world_binary","bnet_binary","archive_tool","build_tools"
        };
        var data=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(var line in result.Split('\n',StringSplitOptions.RemoveEmptyEntries))
        {
            var index=line.IndexOf('=');
            if(index<1 || index>32) continue;
            var key=line[..index].Trim();
            if(approved.Contains(key))
                data[key]=Safe(line[(index+1)..]);
        }
        string Get(string key)=>data.TryGetValue(key,out var value)?value:"unknown";
        if(!data.ContainsKey("os"))
            throw new InvalidOperationException("The read-only server inspection returned no Linux identity.");
        return new ServerInventory("Linux",Get("os"),Get("arch"),Get("cpus"),Get("free"),
            Get("world_process"),Get("bnet_process"),Get("user_world"),Get("user_bnet"),
            Get("system_world"),Get("system_bnet"),Get("db_service"),Get("db_tools"),
            Get("world_binary"),Get("bnet_binary"))
        {
            ArchiveTool=Get("archive_tool") is "found" or "not-seen" ? Get("archive_tool"):"unknown",
            BuildTools=Get("build_tools") is "found" or "incomplete" ? Get("build_tools"):"unknown"
        };
    }

    private static string Safe(string value)
    {
        var sb=new StringBuilder();
        foreach(var c in value.Trim().Take(80))
            if(char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '_' or '.' or '/') sb.Append(c);
        return sb.Length==0?"unknown":sb.ToString();
    }
}
