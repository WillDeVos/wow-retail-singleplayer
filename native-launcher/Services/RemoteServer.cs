using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Renci.SshNet;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>Bundled SSH.NET/SFTP. Strict pinned host-key, no arbitrary shell command UI.</summary>
public sealed class RemoteServer
{
    private static readonly Regex HostPattern=new(@"^[a-zA-Z0-9][a-zA-Z0-9.-]{0,251}$",RegexOptions.Compiled);
    private static readonly Regex UsernamePattern=new(@"^[a-zA-Z_][a-zA-Z0-9._-]{0,63}$",RegexOptions.Compiled);
    private static readonly Regex NamePattern=new(@"^[a-zA-Z0-9._-]{1,120}$",RegexOptions.Compiled);
    private static readonly Regex KeyFingerprint=new(@"^SHA256:[a-zA-Z0-9+/]{40,50}$",RegexOptions.Compiled);
    public static void Validate(RemoteProfile profile)
    {
        if (!HostPattern.IsMatch(profile.Host) ||
            !UsernamePattern.IsMatch(profile.User) ||
            profile.Port is < 1 or > 65535 ||
            profile.Platform is not ("Windows" or "Linux") ||
            !NamePattern.IsMatch(profile.RemoteDirectory) ||
            profile.RemoteDirectory is "." or ".." ||
            !KeyFingerprint.IsMatch(profile.HostKeySha256) ||
            !File.Exists(profile.KeyPath))
            throw new InvalidOperationException(
                "Provide valid SSH host, username, port, existing private key, "
                + "remote staging folder, and server fingerprint obtained independently.");
    }

    internal static ConnectionInfo Info(RemoteProfile profile)
    {
        Validate(profile);
        var key=new PrivateKeyFile(profile.KeyPath);
        var method=new PrivateKeyAuthenticationMethod(profile.User,key);
        return new ConnectionInfo(profile.Host,profile.Port,profile.User,method)
        {
            Timeout=TimeSpan.FromSeconds(15)
        };
    }

    internal static void Pin(SshClient client,RemoteProfile p) =>
        client.HostKeyReceived += (_,e) =>
        {
            var hash="SHA256:"+Convert.ToBase64String(SHA256.HashData(e.HostKey)).TrimEnd('=');
            e.CanTrust=hash.Equals(p.HostKeySha256,StringComparison.Ordinal);
        };

    private static void Pin(SftpClient client,RemoteProfile p) =>
        client.HostKeyReceived += (_,e) =>
        {
            var hash="SHA256:"+Convert.ToBase64String(SHA256.HashData(e.HostKey)).TrimEnd('=');
            e.CanTrust=hash.Equals(p.HostKeySha256,StringComparison.Ordinal);
        };

    public async Task<string> StatusAsync(RemoteProfile profile,string component,CancellationToken ct)
    {
        return await CommandAsync(profile,CommandFor(profile.Platform,component,"status"),ct);
    }

    public async Task<string> ManageAsync(RemoteProfile profile,string component,
        string action,CancellationToken ct)
    {
        if (action is not ("start" or "stop" or "restart"))
            throw new InvalidOperationException("Only explicit start, stop and restart are allowed.");
        return await CommandAsync(profile,CommandFor(profile.Platform,component,action),ct);
    }

    private static string CommandFor(string platform,string component,string action)
    {
        var name=component switch {
            "worldserver" => "wowrs-worldserver",
            "bnetserver" => "wowrs-bnetserver",
            _ => throw new InvalidOperationException("Unrecognized server component.")
        };
        if (platform=="Linux")
        {
            var operation=action=="status"?"is-active":action;
            return $"systemctl --user {operation} {name}.service";
        }
        var cmd=action switch {
            "status" => $"(Get-Service -Name '{name}' -ErrorAction Stop).Status",
            "start" => $"Start-Service -Name '{name}' -ErrorAction Stop",
            "stop" => $"Stop-Service -Name '{name}' -ErrorAction Stop",
            "restart" => $"Restart-Service -Name '{name}' -ErrorAction Stop",
            _ => throw new InvalidOperationException("Unsupported server action.")
        };
        // This is a fixed allowlisted service action, never interpolates user input.
        return "powershell.exe -NoProfile -NonInteractive -Command \""+cmd+"\"";
    }

    public async Task<string> CommandAsync(RemoteProfile profile,string command,CancellationToken ct)
    {
        Validate(profile);
        return await Task.Run(() =>
        {
            using var client=new SshClient(Info(profile));
            Pin(client,profile);
            client.Connect();
            using var operation=client.CreateCommand(command);
            operation.CommandTimeout=TimeSpan.FromMinutes(2);
            var result=operation.Execute();
            if (operation.ExitStatus!=0)
                throw new InvalidOperationException("Remote command refused (exit "+
                    operation.ExitStatus+"): "+operation.Error[..Math.Min(350,operation.Error.Length)]);
            return result.Trim();
        },ct);
    }

    public async Task<string> StageVerifiedPackageAsync(RemoteProfile profile,
        string file,string expectedSha256,CancellationToken ct)
    {
        Validate(profile);
        if (!NamePattern.IsMatch(Path.GetFileName(file)) ||
            !Regex.IsMatch(expectedSha256,@"^[a-fA-F0-9]{64}$") ||
            !File.Exists(file))
            throw new InvalidOperationException("A verified, named GitHub release package is required.");
        return await Task.Run(() =>
        {
            using var local=File.OpenRead(file);
            var hash=Convert.ToHexString(SHA256.HashData(local));
            if (!hash.Equals(expectedSha256,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Local release package SHA-256 mismatch.");
            local.Position=0;
            using var sftp=new SftpClient(Info(profile));
            Pin(sftp,profile);
            sftp.Connect();
            var folder=profile.RemoteDirectory;
            if (!sftp.Exists(folder)) sftp.CreateDirectory(folder);
            var destination=folder+"/"+Path.GetFileName(file);
            if (sftp.Exists(destination))
                throw new InvalidOperationException("Remote staging package already exists; no overwrite.");
            // Temp is stored in the destination user staging tree, NEVER a live server folder.
            var temp=destination+".part";
            if (sftp.Exists(temp))
                throw new InvalidOperationException("Partial remote staging already exists; inspect first.");
            sftp.UploadFile(local,temp,false);
            using(var verify=sftp.OpenRead(temp))
            {
                var remoteHash=Convert.ToHexString(SHA256.HashData(verify));
                if (!remoteHash.Equals(expectedSha256,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Remote SFTP package checksum mismatch; not promoted.");
            }
            sftp.RenameFile(temp,destination);
            return destination+" (SHA-256 verified; staged only, NOT installed)";
        },ct);
    }

    public async Task<string> BackupLinuxDatabasesAsync(RemoteProfile profile,CancellationToken ct)
    {
        if (profile.Platform!="Linux")
            throw new InvalidOperationException("Use the configured Windows MySQL backup procedure for Windows hosts.");
        // Server must already have owner-created ~/.wowrs/mysql-backup.cnf (never copied by launcher).
        // Use fixed schema identifiers only. No account password is transmitted or logged.
        const string script="set -euo pipefail; umask 077; "
            +"test -f \"$HOME/.wowrs/mysql-backup.cnf\"; "
            +"mkdir -p \"$HOME/wowrs-database-backups\"; "
            +"stamp=$(date -u +%Y%m%dT%H%M%SZ); "
            +"out=\"$HOME/wowrs-database-backups/fourdb-$stamp.sql.gz\"; "
            +"mysqldump --defaults-extra-file=\"$HOME/.wowrs/mysql-backup.cnf\" "
            +"--single-transaction --quick --routines --events --databases "
            +"auth characters world hotfixes | gzip -c > \"$out.part\"; "
            +"test -s \"$out.part\"; mv \"$out.part\" \"$out\"; sha256sum \"$out\";";
        return await CommandAsync(profile,"bash -lc '"+script.Replace("'","'\\''")+"'",ct);
    }
}
