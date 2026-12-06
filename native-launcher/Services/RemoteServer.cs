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
    public static void ValidateTarget(RemoteProfile profile,bool requirePinnedFingerprint=true)
    {
        if (!HostPattern.IsMatch(profile.Host) ||
            !UsernamePattern.IsMatch(profile.User) ||
            profile.Port is < 1 or > 65535 ||
            profile.Platform is not ("Windows" or "Linux") ||
            !NamePattern.IsMatch(profile.RemoteDirectory) ||
            profile.RemoteDirectory is "." or ".." ||
            (requirePinnedFingerprint && !KeyFingerprint.IsMatch(profile.HostKeySha256)))
            throw new InvalidOperationException(
                "Enter a valid server address, username, SSH port, platform, "
                +"staging folder, and (for authenticated access) an independently "
                +"verified host SHA-256 fingerprint.");
    }

    public static void Validate(RemoteProfile profile)
    {
        ValidateTarget(profile);
        if (string.IsNullOrWhiteSpace(profile.KeyPath) || !File.Exists(profile.KeyPath))
            throw new InvalidOperationException(
                "No verified SSH private key. Use the first-time password setup in Servers.");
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

    internal static void Pin(SftpClient client,RemoteProfile p) =>
        client.HostKeyReceived += (_,e) =>
        {
            var hash="SHA256:"+Convert.ToBase64String(SHA256.HashData(e.HostKey)).TrimEnd('=');
            e.CanTrust=hash.Equals(p.HostKeySha256,StringComparison.Ordinal);
        };

    public async Task<string> ManageSystemServiceAsync(RemoteProfile profile,
        string component,string action,string? sudoPassword,CancellationToken ct)
    {
        Validate(profile);
        if (profile.Platform!="Linux")
            throw new InvalidOperationException("Sudo is available only for Linux servers.");
        if (action is not ("status" or "start" or "stop" or "restart"))
            throw new InvalidOperationException("Unsupported Linux service action.");
        var name=component switch {
            "worldserver"=>"wowrs-worldserver",
            "bnetserver"=>"wowrs-bnetserver",
            _=>throw new InvalidOperationException("Unknown server service.")
        };
        // A stopped systemd unit must be readable (is-active returns a
        // nonzero status for inactive units). Also require LoadState=loaded,
        // so a missing unit cannot be mistaken for an installable service.
        var operation=action=="status"
            ?$"systemctl show -p LoadState -p ActiveState {name}.service"
            :$"systemctl {action} {name}.service";
        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            using var client=new SshClient(Info(profile));
            Pin(client,profile);
            client.Connect();
            if (string.IsNullOrEmpty(sudoPassword))
            {
                using var first=client.CreateCommand("sudo -n "+operation);
                first.CommandTimeout=TimeSpan.FromSeconds(30);
                var result=first.Execute();
                if(first.ExitStatus!=0)
                    throw new InvalidOperationException(
                        "Sudo needs approval or a password. Enter it in the Sudo password "
                        +"field, then retry. No password has been saved.");
                return result.Trim();
            }
            // sudo -S reads stdin, NOT command line arguments, a shell command,
            // logs, preferences or environment variables. No terminal echo.
            using var sudo=client.CreateCommand("sudo -S -p '' "+operation);
            sudo.CommandTimeout=TimeSpan.FromSeconds(35);
            using var input=sudo.CreateInputStream();
            var running=sudo.BeginExecute();
            var bytes=System.Text.Encoding.UTF8.GetBytes(sudoPassword+"\n");
            try
            {
                input.Write(bytes,0,bytes.Length);
                input.Flush();
            }
            finally { CryptographicOperations.ZeroMemory(bytes); }
            input.Close();
            sudo.EndExecute(running);
            if (sudo.ExitStatus!=0)
                throw new InvalidOperationException(
                    "Sudo or the requested system service operation was refused. "
                    +"Check sudo permissions and service setup on the server.");
            return sudo.Result.Trim();
        },ct);
    }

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
            return action=="status"
                ?$"systemctl --user show -p LoadState -p ActiveState {name}.service"
                :$"systemctl --user {action} {name}.service";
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

    /// <summary>Read-only SFTP inventory of the configured private staging folder.
    /// No CreateDirectory, sudo or shell execution; pinned SSH key only.</summary>
    public async Task<bool> StagingFolderExistsAsync(RemoteProfile profile,CancellationToken ct)
    {
        Validate(profile);
        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            using var sftp=new SftpClient(Info(profile));
            Pin(sftp,profile);
            sftp.Connect();
            return sftp.Exists(profile.RemoteDirectory);
        },ct);
    }

    /// <summary>Create only the dedicated private staging directory. Never
    /// overwrite a package or touch services, databases or an existing install.</summary>
    public async Task<string> PrepareStagingFolderAsync(RemoteProfile profile,CancellationToken ct)
    {
        Validate(profile);
        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            using var sftp=new SftpClient(Info(profile));
            Pin(sftp,profile);
            sftp.Connect();
            if(sftp.Exists(profile.RemoteDirectory))
                return $"Staging folder {profile.RemoteDirectory} already exists. Nothing changed.";
            sftp.CreateDirectory(profile.RemoteDirectory);
            return $"Created private staging folder {profile.RemoteDirectory}. No server installation or database changed.";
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
