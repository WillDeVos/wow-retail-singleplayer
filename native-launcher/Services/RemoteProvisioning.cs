using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;
using Renci.SshNet;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

internal static class RemoteProvisioning
{
    internal sealed record Receipt(string Instance,int Auth,int Characters,int World,int Hotfixes);
    internal static string Command(string folder,string file,string transfer,string manifest,string package,string provisioner)
    {
        if(!Regex.IsMatch(folder,@"^[A-Za-z0-9][A-Za-z0-9._-]{0,119}$")||folder.Contains("..",StringComparison.Ordinal)
            ||!Regex.IsMatch(file,@"^wowrs_[a-f0-9]{16}-transport-[a-f0-9]{12}\.zip$")
            ||new[]{transfer,manifest,package,provisioner}.Any(x=>x.Length!=64||!x.All(Uri.IsHexDigit)))
            throw new InvalidDataException("Invalid remote provisioning receipt.");
        return "python3 -I - "+folder+" "+file+" "+transfer.ToLowerInvariant()+" "+
            manifest.ToLowerInvariant()+" "+package.ToLowerInvariant()+" "+provisioner.ToLowerInvariant();
    }

    internal static Receipt ParseReceipt(string output,string bundleId,string archiveSha,string manifestSha)
    {
        if(output.Length>16384)throw new InvalidDataException("Invalid provisioning response.");
        using var doc=JsonDocument.Parse(output);
        var r=doc.RootElement;
        if(r.GetProperty("bundle_id").GetString()!=bundleId
            ||!string.Equals(r.GetProperty("archive_sha256").GetString(),archiveSha,StringComparison.OrdinalIgnoreCase)
            ||!string.Equals(r.GetProperty("manifest_sha256").GetString(),manifestSha,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Provisioning receipt context mismatch.");
        var id=r.GetProperty("instance").GetString()??"";
        var t=r.GetProperty("tables");
        var auth=t.GetProperty("auth").GetInt32();
        var characters=t.GetProperty("characters").GetInt32();
        var world=t.GetProperty("world").GetInt32();
        var hotfixes=t.GetProperty("hotfixes").GetInt32();
        if(!Regex.IsMatch(id,@"^wowrs_[a-f0-9]{16}$")||auth<10||characters<10||world<30||hotfixes<30
            ||new[]{auth,characters,world,hotfixes}.Any(x=>x>100000)
            ||r.GetProperty("service_started").GetBoolean()||r.GetProperty("client_compatibility_verified").GetBoolean())
            throw new InvalidDataException("Invalid provisioning postconditions.");
        return new(id,auth,characters,world,hotfixes);
    }

    internal static async Task<Receipt> ExecuteAsync(RemoteProfile profile,ServerInstallBundle.Result bundle,
        ServerInstallBundle.Transport transport,CancellationToken ct)
    {
        RemoteServer.Validate(profile);
        if(profile.Platform!="Linux")throw new InvalidOperationException("Linux provisioning required.");
        if(!Path.GetFileName(transport.FilePath).StartsWith(bundle.Instance+"-transport-",StringComparison.Ordinal))
            throw new InvalidDataException("Transport bundle identity changed.");
        var command=Command(profile.RemoteDirectory,Path.GetFileName(transport.FilePath),transport.Sha256,
            bundle.ManifestSha256,bundle.PackageSha256,bundle.ProvisionerSha256);
        // Independently bind the receipt to the executable's embedded provisioner.
        using(var script=typeof(RemoteProvisioning).Assembly.GetManifestResourceStream("WoWRS.ProvisionPrivateTrinityCore.py")
            ??throw new InvalidDataException("Provisioner missing."))
            if(!Convert.ToHexString(SHA256.HashData(script)).Equals(bundle.ProvisionerSha256,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Provisioner receipt changed.");
        using var receiver=typeof(RemoteProvisioning).Assembly.GetManifestResourceStream("WoWRS.ReceiveProvisioningBundle.py")
            ??throw new InvalidDataException("Receiver missing.");
        using var buffer=new MemoryStream();
        receiver.CopyTo(buffer);
        var bytes=buffer.ToArray();
        return await Task.Run(async ()=>
        {
            ct.ThrowIfCancellationRequested();
            using var client=new SshClient(RemoteServer.Info(profile));
            RemoteServer.Pin(client,profile);
            client.Connect();
            ct.ThrowIfCancellationRequested();
            using var operation=client.CreateCommand(command);
            operation.CommandTimeout=TimeSpan.FromMinutes(70);
            // SSH.NET 2026.0.1 requires an open execution channel before
            // CreateInputStream. Dispose stdin to send EOF before awaiting
            // the Python receiver, which reads its program from stdin.
            var running=operation.ExecuteAsync(ct);
            using(var input=operation.CreateInputStream())
            {
                input.Write(bytes,0,bytes.Length);
                input.Flush();
            }
            await running.ConfigureAwait(false);
            if(operation.ExitStatus!=0)
                throw new InvalidOperationException("Remote provisioning refused; review private attempt and ownership journal.");
            return ParseReceipt(operation.Result.Trim(),bundle.Instance,transport.Sha256,bundle.ManifestSha256);
        },ct);
    }

    internal static bool SelfTest()
    {
        var hash=new string('a',64);
        var file="wowrs_0000000000000000-transport-000000000000.zip";
        var valid=Command("private-stage",file,hash,hash,hash,hash);
        bool refused=false;
        try{Command("stage;touch",file,hash,hash,hash,hash);}
        catch(InvalidDataException){refused=true;}
        var json=JsonSerializer.Serialize(new {instance="wowrs_0000000000000000",bundle_id="wowrs_0000000000000000",
            archive_sha256=hash,manifest_sha256=hash,tables=new {auth=39,characters=132,world=249,hotfixes=482},
            service_started=false,client_compatibility_verified=false});
        var receipt=ParseReceipt(json,"wowrs_0000000000000000",hash,hash);
        bool mismatchRefused=false;
        try{ParseReceipt(json,"wowrs_1111111111111111",hash,hash);}
        catch(InvalidDataException){mismatchRefused=true;}
        return valid.StartsWith("python3 -I - private-stage ",StringComparison.Ordinal)&&refused&&mismatchRefused&&receipt.Auth==39
            &&receipt.Characters+receipt.World+receipt.Hotfixes+receipt.Auth==902;
    }
}
