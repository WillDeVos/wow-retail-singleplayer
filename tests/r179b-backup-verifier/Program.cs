using WoWRetailLauncher.Services;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// All tests write only throwaway, tiny synthetic files under runner TEMP.
// This compiles and executes the original production read-only verifier.
var checks=0;
void Check(bool ok,string name)
{
    if(!ok) throw new InvalidOperationException("R179B_BACKUP_VERIFY_FAIL: "+name);
    checks++;
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r179b-synthetic-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var fileA=Encoding.UTF8.GetBytes("SYNTHETIC CONFIG ONLY\n");
    var fileB=Encoding.UTF8.GetBytes("SYNTHETIC WORLD DATA ONLY\n");
    var defaultFiles=new Dictionary<string,byte[]>
    {
        ["config/worldserver.conf"]=fileA,
        ["data/seed.txt"]=fileB
    };
    string Hash(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    string Make(string name, Dictionary<string,byte[]>? files=null,
        Dictionary<string,string>? manifest=null, bool db=false,
        string format="WOWRS-SERVER-FILES-1",
        string? extraEntry=null,bool duplicate=false,
        bool symlink=false,bool omitManifest=false,bool doubleManifest=false)
    {
        var path=Path.Combine(root,name);
        files??=defaultFiles;
        manifest??=files.ToDictionary(x=>x.Key,x=>Hash(x.Value));
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite))
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Create))
        {
            foreach(var pair in files)
            {
                var entry=zip.CreateEntry("server/"+pair.Key);
                if (symlink) entry.ExternalAttributes=unchecked((int)0xA0000000);
                using var output=entry.Open();
                output.Write(pair.Value);
            }
            if(extraEntry is not null)
            {
                var extra=zip.CreateEntry(extraEntry);
                using var output=extra.Open();
                output.Write("UNLISTED"u8);
            }
            if(duplicate)
            {
                var copy=zip.CreateEntry("server/"+files.Keys.First());
                using var output=copy.Open();
                output.Write(fileA);
            }
            if(!omitManifest)
            {
                void AddManifest()
                {
                    var entry=zip.CreateEntry("BACKUP-MANIFEST.json");
                    using var output=entry.Open();
                    output.Write(JsonSerializer.SerializeToUtf8Bytes(new {
                        Format=format,DatabaseBackupIncluded=db,Files=manifest
                    }));
                }
                AddManifest();
                if(doubleManifest) AddManifest();
            }
        }
        var zipped=File.ReadAllBytes(path);
        File.WriteAllText(path+".sha256",Hash(zipped)+"  "+name+"\n");
        return path;
    }
    async Task MustRefuse(string path,string reason)
    {
        try
        {
            await ServerBackupArchiveVerifier.VerifyAsync(path,CancellationToken.None);
            throw new InvalidOperationException("R179B_ACCEPTED_UNSAFE: "+reason);
        }
        catch(InvalidDataException) { checks++; }
    }

    var good=Make("good.zip");
    var verified=await ServerBackupArchiveVerifier.VerifyAsync(good,CancellationToken.None);
    Check(verified.FileCount==2,"full original manifest and files reviewed");
    Check(verified.UncompressedBytes==fileA.Length+fileB.Length,
        "uncompressed byte count measured exactly");
    Check(verified.ArchiveSha256==Hash(File.ReadAllBytes(good)).ToUpperInvariant(),
        "full ZIP digest matches receipt");
    Check(ServerBackupArchiveVerifier.StillCurrent(verified,good),
        "unchanged archive and receipt valid for review");
    Check(!ServerBackupArchiveVerifier.StillCurrent(verified,Path.Combine(root,"other.zip")),
        "different selected backup cannot inherit old verification");
    Check(!Directory.Exists(Path.Combine(root,"restore")),
        "verification never creates any restore directory");
    Check(!ServerBackupArchiveVerifier.StillCurrent(null,good),
        "missing session verification fails closed");
    Check(!ServerBackupArchiveVerifier.StillCurrent(verified,"relative.zip"),
        "relative archive path refused");

    // Change the receipt after verifying: previously verified backup is invalid.
    File.AppendAllText(good+".sha256","CHANGED");
    Check(!ServerBackupArchiveVerifier.StillCurrent(verified,good),
        "receipt edits invalidate the read-only verified snapshot");
    await MustRefuse(good,"modified checksum receipt");

    var zipModified=Make("changed.zip");
    var previous=await ServerBackupArchiveVerifier.VerifyAsync(zipModified,CancellationToken.None);
    File.AppendAllText(zipModified,"CHANGED ZIP");
    Check(!ServerBackupArchiveVerifier.StillCurrent(previous,zipModified),
        "ZIP byte changes invalidate verified snapshot");
    await MustRefuse(zipModified,"modified ZIP digest");

    var noReceipt=Make("missing-receipt.zip");
    File.Delete(noReceipt+".sha256");
    await MustRefuse(noReceipt,"missing SHA receipt");
    var badReceiptName=Make("bad-receipt-name.zip");
    var receipt=File.ReadAllText(badReceiptName+".sha256");
    File.WriteAllText(badReceiptName+".sha256",receipt.Replace(
        "bad-receipt-name.zip","different.zip",StringComparison.Ordinal));
    await MustRefuse(badReceiptName,"checksum signed for another filename");
    var badReceiptFormat=Make("bad-receipt-format.zip");
    File.WriteAllText(badReceiptFormat+".sha256",new string('a',64)+"\n");
    await MustRefuse(badReceiptFormat,"bare checksum is not matched to ZIP filename");
    var garbage=Path.Combine(root,"not-a-backup.zip");
    File.WriteAllText(garbage,"NOT-A-ZIP");
    File.WriteAllText(garbage+".sha256",Hash(File.ReadAllBytes(garbage))+
        "  not-a-backup.zip\n");
    try
    {
        await ServerBackupArchiveVerifier.VerifyAsync(garbage,CancellationToken.None);
        throw new InvalidOperationException("R179B_ACCEPTED_CORRUPT_ZIP");
    }
    catch(InvalidDataException) { checks++; }

    await MustRefuse(Make("db-included.zip",db:true),
        "server file archive claims it included SQL database");
    await MustRefuse(Make("wrong-format.zip",format:"UNTRUSTED-BACKUP-2"),
        "unrecognized backup format");
    await MustRefuse(Make("no-manifest.zip",omitManifest:true),
        "missing original backup manifest");
    await MustRefuse(Make("duplicate-manifest.zip",doubleManifest:true),
        "duplicate manifest");
    await MustRefuse(Make("extra-file.zip",extraEntry:"server/extra.txt"),
        "extra unlisted ZIP file");
    await MustRefuse(Make("duplicate-entry.zip",duplicate:true),
        "duplicate ZIP filename");
    await MustRefuse(Make("zip-slip.zip",extraEntry:"server/../escape.txt"),
        "relative traversal ZIP path");
    await MustRefuse(Make("windows-backslash.zip",extraEntry:@"server\file.txt"),
        "backslash ZIP entry");
    await MustRefuse(Make("absolute.zip",extraEntry:"/absolute/path"),
        "absolute ZIP entry");
    await MustRefuse(Make("symlink.zip",symlink:true),
        "symlink ZIP entry");
    await MustRefuse(Make("bad-entry-hash.zip",
        manifest:new Dictionary<string,string>{
            ["config/worldserver.conf"]=new string('0',64),
            ["data/seed.txt"]=Hash(fileB)
        }),"entry bytes don't match its manifest SHA");
    await MustRefuse(Make("manifest-extra.zip",
        manifest:new Dictionary<string,string>{
            ["config/worldserver.conf"]=Hash(fileA),
            ["data/seed.txt"]=Hash(fileB),
            ["data/nonexistent.txt"]=new string('a',64)
        }),"manifest describes a file not in ZIP");
    await MustRefuse(Make("manifest-missing.zip",
        manifest:new Dictionary<string,string>{
            ["config/worldserver.conf"]=Hash(fileA)
        }),"manifest lacks an archive file");
    await MustRefuse(Make("manifest-traversal.zip",
        manifest:new Dictionary<string,string>{
            ["../escape.txt"]=Hash(fileA),
            ["data/seed.txt"]=Hash(fileB)
        }),"manifest contains traversal");
    await MustRefuse(Make("manifest-duplicates.zip",
        manifest:new Dictionary<string,string>{
            ["config/worldserver.conf"]=Hash(fileA),
            ["CONFIG/WORLDSERVER.CONF"]=Hash(fileA)
        }),"manifest contains case-insensitive duplicates");
    var emptyFiles=new Dictionary<string,byte[]>();
    await MustRefuse(Make("empty-backup.zip",files:emptyFiles),
        "empty archive can't be described as a recovery backup");
    using var cancelled=new CancellationTokenSource();
    cancelled.Cancel();
    try
    {
        await ServerBackupArchiveVerifier.VerifyAsync(
            Make("cancelled.zip"),cancelled.Token);
        throw new InvalidOperationException("R179B_IGNORED_CANCELLATION");
    }
    catch(OperationCanceledException) { checks++; }

    Check(File.Exists(good),"archive still exists after read-only tests");
    Check(!Directory.Exists(Path.Combine(root,"restore")),
        "not even failed verification extracts any file");
    Console.WriteLine($"R179B_ARCHIVE_VERIFY_PASS checks={checks} synthetic=true network=false restore=false client_io=false");
}
finally {Directory.Delete(root,true);}
