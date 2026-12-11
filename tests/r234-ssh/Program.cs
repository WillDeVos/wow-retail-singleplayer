using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;
using Renci.SshNet.Common;

if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"||args.Length!=3
    ||Environment.GetEnvironmentVariable("RUNNER_OS")!="Linux")
    throw new InvalidOperationException("Disposable hosted loopback SSH fixture only.");
var root=Path.GetFullPath(args[0]);
var key=Path.GetFullPath(args[1]);
var fingerprint=args[2];
var package=Path.Combine(root,"fixture-server.zip");
using(var zip=ZipFile.Open(package,ZipArchiveMode.Create))
{
    foreach(var service in new[]{"worldserver","bnetserver"})
    {
        using(var writer=new StreamWriter(zip.CreateEntry("bin/"+service).Open()))
            writer.Write("synthetic binary fixture: never executed");
        zip.CreateEntryFromFile(Path.Combine(root,"templates",service+".conf.dist"),
            "etc/"+service+".conf.dist");
    }
}
using var archive=File.OpenRead(package);
var bundle=ServerInstallBundle.Prepare(package,Convert.ToHexString(SHA256.HashData(archive)),
    Path.Combine(root,"ssh-bundles"),CancellationToken.None);
archive.Close();
var transport=ServerInstallBundle.CreateTransport(bundle,CancellationToken.None);
var profile=new RemoteProfile("127.0.0.1",2222,"wowrsfixture","Linux","private-stage",key,fingerprint);
var server=new RemoteServer();
bool pinRefused=false;
try
{
    await server.StageVerifiedPackageAsync(profile with {HostKeySha256="SHA256:"+new string('A',43)},
        transport.FilePath,transport.Sha256,CancellationToken.None);
}
catch(SshConnectionException){pinRefused=true;}
if(!pinRefused)throw new InvalidOperationException("Wrong host fingerprint accepted.");
Console.WriteLine("R234_ACTUAL_WRONG_HOST_PIN_REFUSED");
await server.StageVerifiedPackageAsync(profile,transport.FilePath,transport.Sha256,CancellationToken.None);
bool duplicateRefused=false;
try{await server.StageVerifiedPackageAsync(profile,transport.FilePath,transport.Sha256,CancellationToken.None);}
catch(InvalidOperationException){duplicateRefused=true;}
if(!duplicateRefused)throw new InvalidOperationException("Duplicate transfer accepted.");
Console.WriteLine("R234_ACTUAL_SFTP_READBACK_AND_DUPLICATE_REFUSAL_PASS");
var receipt=await RemoteProvisioning.ExecuteAsync(profile,bundle,transport,CancellationToken.None);
if(receipt.Auth!=39||receipt.Characters!=132||receipt.World!=249||receipt.Hotfixes!=482)
    throw new InvalidOperationException("Original database table count mismatch.");
Console.WriteLine("R234_ACTUAL_SSH_RECEIVER_COMPLETED tables=902");
// A second independently generated ZIP with the same bundle id must not run.
var repacked=ServerInstallBundle.CreateTransport(bundle,CancellationToken.None);
await server.StageVerifiedPackageAsync(profile,repacked.FilePath,repacked.Sha256,CancellationToken.None);
bool replayRefused=false;
try{await RemoteProvisioning.ExecuteAsync(profile,bundle,repacked,CancellationToken.None);}
catch(InvalidOperationException){replayRefused=true;}
if(!replayRefused)throw new InvalidOperationException("Repacked bundle replay accepted.");
File.WriteAllText(Path.Combine(root,"ssh-receipt.json"),JsonSerializer.Serialize(new {
    instance=receipt.Instance,bundle=bundle.Instance,archive_sha256=transport.Sha256,
    manifest_sha256=bundle.ManifestSha256,tables=new {auth=receipt.Auth,characters=receipt.Characters,
        world=receipt.World,hotfixes=receipt.Hotfixes}}));
Console.WriteLine("R234_ACTUAL_SSH_PROVISIONING_PASS tables=902 host_pin_refused=true duplicate_transfer_refused=true repack_replay_refused=true actual_ssh=true actual_mysql=true service_started=false owner_host_contact=false");
