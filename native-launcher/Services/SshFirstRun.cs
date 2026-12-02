using System.Buffers.Binary;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Renci.SshNet;
using Renci.SshNet.Common;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>
/// One-time SSH password onboarding. The host fingerprint must be VERIFIED
/// independently and typed in by the user. No TOFU and no saved passwords.
/// </summary>
public sealed class SshFirstRun
{
    private static string Fingerprint(byte[] hostKey) =>
        "SHA256:" + Convert.ToBase64String(SHA256.HashData(hostKey)).TrimEnd('=');

    public static async Task<string> PreviewFingerprintAsync(
        RemoteProfile target,CancellationToken cancel)
    {
        RemoteServer.ValidateTarget(target,requirePinnedFingerprint:false);
        return await Task.Run(() =>
        {
            string? observed = null;
            // Deliberately refuse the unauthenticated server key. No real user
            // password is supplied or transmitted while discovering fingerprint.
            var auth=new PasswordAuthenticationMethod(target.User,
                "FINGERPRINT-PROBE-NO-USER-PASSWORD-SENT");
            var connection=new ConnectionInfo(target.Host,target.Port,target.User,auth)
                {Timeout=TimeSpan.FromSeconds(9)};
            using var client=new SshClient(connection);
            client.HostKeyReceived+=(_,e)=>
            {
                observed=Fingerprint(e.HostKey);
                e.CanTrust=false;
            };
            try { client.Connect(); }
            catch (Exception ex) when (ex is SshException or
                System.Net.Sockets.SocketException or InvalidOperationException)
            {
                if (observed is null) throw;
            }
            if (observed is null)
                throw new InvalidOperationException("The server did not present an SSH host key.");
            return observed;
        },cancel);
    }

    private static byte[] SshString(byte[] value)
    {
        var result=new byte[4+value.Length];
        BinaryPrimitives.WriteUInt32BigEndian(result.AsSpan(0,4),(uint)value.Length);
        value.CopyTo(result,4);
        return result;
    }

    private static byte[] UnsignedBigEndian(byte[] raw)
    {
        var index=0;
        while(index<raw.Length-1 && raw[index]==0) index++;
        var unsigned=raw[index..];
        if ((unsigned[0] & 0x80)==0) return unsigned;
        var prefix=new byte[unsigned.Length+1];
        unsigned.CopyTo(prefix,1);
        return prefix;
    }

    private static string PublicRsa(RSAParameters parameters,string id)
    {
        var name=SshString(Encoding.ASCII.GetBytes("ssh-rsa"));
        var exponent=SshString(UnsignedBigEndian(parameters.Exponent!));
        var modulus=SshString(UnsignedBigEndian(parameters.Modulus!));
        var blob=new byte[name.Length+exponent.Length+modulus.Length];
        Buffer.BlockCopy(name,0,blob,0,name.Length);
        Buffer.BlockCopy(exponent,0,blob,name.Length,exponent.Length);
        Buffer.BlockCopy(modulus,0,blob,name.Length+exponent.Length,modulus.Length);
        return "ssh-rsa "+Convert.ToBase64String(blob)+" wowrs-"+id;
    }

    public static bool SyntheticKeySerializationCheck()
    {
        // No real server, credentials, or persistent SSH keys used in this test.
        using var sample=RSA.Create(3072);
        var line=PublicRsa(sample.ExportParameters(false),"synthetic-test");
        var parts=line.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length!=3 || parts[0]!="ssh-rsa" ||
            !parts[2].EndsWith("synthetic-test",StringComparison.Ordinal)) return false;
        var blob=Convert.FromBase64String(parts[1]);
        var algo=SshString(Encoding.ASCII.GetBytes("ssh-rsa"));
        if (!blob.AsSpan().StartsWith(algo)) return false;
        var pem=sample.ExportRSAPrivateKeyPem();
        using var parsed=new PrivateKeyFile(new MemoryStream(Encoding.ASCII.GetBytes(pem)));
        return parsed.Key!=null;
    }

    private static string KeyFolder()
    {
        var folder=Path.Combine(LocalSettings.Home,"ssh-keys");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void RestrictToCurrentWindowsUser(string path)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Native Windows user key security required.");
        var identity=WindowsIdentity.GetCurrent();
        var sid=identity.User ?? throw new InvalidOperationException(
            "Cannot identify current Windows user to protect SSH private key.");
        var security=new FileSecurity();
        security.SetAccessRuleProtection(true,false);
        security.SetOwner(sid);
        security.AddAccessRule(new FileSystemAccessRule(
            sid,FileSystemRights.FullControl,AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(security);
    }

    private static ConnectionInfo PasswordInfo(RemoteProfile p,string password) =>
        new(p.Host,p.Port,p.User,new PasswordAuthenticationMethod(p.User,password))
        {Timeout=TimeSpan.FromSeconds(20)};

    private static ConnectionInfo KeyInfo(RemoteProfile p,string pem) =>
        new(p.Host,p.Port,p.User,
            new PrivateKeyAuthenticationMethod(p.User,
                new PrivateKeyFile(new MemoryStream(Encoding.ASCII.GetBytes(pem)))))
        {Timeout=TimeSpan.FromSeconds(20)};

    private static string RemoteAuthorizedKeys(SftpClient sftp)
    {
        var home=sftp.WorkingDirectory.Replace('\\','/').TrimEnd('/');
        if (home.Length<2 || home=="/")
            throw new InvalidOperationException("Remote account home directory was not found.");
        return home+"/.ssh/authorized_keys";
    }

    public async Task<string> InstallKeyAsync(RemoteProfile target,
        string onceOnlyPassword,CancellationToken cancel)
    {
        RemoteServer.ValidateTarget(target,requirePinnedFingerprint:true);
        if (string.IsNullOrEmpty(onceOnlyPassword))
            throw new InvalidOperationException("Enter your SSH login password for first-time setup.");
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("The public native launcher is Windows-only.");

        return await Task.Run(() =>
        {
            cancel.ThrowIfCancellationRequested();
            using var rsa=RSA.Create(3072);
            var pem=rsa.ExportRSAPrivateKeyPem();
            var unique=Guid.NewGuid().ToString("N");
            var publicLine=PublicRsa(rsa.ExportParameters(false),unique);
            var newFile=Path.Combine(KeyFolder(),"wowrs-"+unique+".pem");

            // SFTP runs as the user's own remote account; no sudo is normally
            // necessary. Existing authorized_keys lines are preserved.
            using(var sftp=new SftpClient(PasswordInfo(target,onceOnlyPassword)))
            {
                RemoteServer.Pin(sftp,target);
                sftp.Connect();
                cancel.ThrowIfCancellationRequested();
                var authorized=RemoteAuthorizedKeys(sftp);
                var sshFolder=authorized[..authorized.LastIndexOf('/')];
                if (!sftp.Exists(sshFolder))
                    sftp.CreateDirectory(sshFolder);
                if (target.Platform=="Linux")
                    sftp.ChangePermissions(sshFolder, Convert.ToInt16("700",8));

                var existing="";
                if (sftp.Exists(authorized))
                {
                    if (sftp.GetAttributes(authorized).Size>1024*1024)
                        throw new InvalidOperationException(
                            "Remote authorized_keys is unexpectedly large; no changes made.");
                    using var reader=new StreamReader(sftp.OpenRead(authorized),Encoding.UTF8);
                    existing=reader.ReadToEnd();
                }
                if (existing.Contains('\0'))
                    throw new InvalidOperationException("Remote authorized_keys contains invalid bytes.");

                // FileMode.Append is necessary: never truncate the user's other keys.
                using(var output=sftp.Open(authorized,FileMode.Append,FileAccess.Write))
                {
                    var prefix=existing.Length>0 && !existing.EndsWith('\n') ? "\n" : "";
                    var bytes=Encoding.UTF8.GetBytes(prefix+publicLine+"\n");
                    output.Write(bytes,0,bytes.Length);
                    output.Flush();
                }
                if (target.Platform=="Linux")
                    sftp.ChangePermissions(authorized,Convert.ToInt16("600",8));
                sftp.Disconnect();
            }

            // Do not save an unusable key. Check login with key-only, using the
            // EXACT same pinned host fingerprint, no SSH password fallback.
            using(var client=new SshClient(KeyInfo(target,pem)))
            {
                RemoteServer.Pin(client,target);
                try { client.Connect(); }
                catch(Exception ex) when (ex is SshException or InvalidOperationException)
                {
                    throw new InvalidOperationException(
                        "Public key was installed, but key-only login was rejected. " +
                        "Check server sshd public-key settings before retrying. " +
                        "No private key has been saved.",ex);
                }
                if (!client.IsConnected)
                    throw new InvalidOperationException(
                        "Private-key-only login could not be verified.");
                client.Disconnect();
            }

            // File is created with user-only ACL before writing ANY private bytes.
            using(var file=new FileStream(newFile,FileMode.CreateNew,
                FileAccess.Write,FileShare.None))
            {
                RestrictToCurrentWindowsUser(newFile);
                var privateBytes=Encoding.ASCII.GetBytes(pem);
                try { file.Write(privateBytes);file.Flush(true); }
                finally { CryptographicOperations.ZeroMemory(privateBytes); }
            }

            return newFile;
        },cancel);
    }
}
