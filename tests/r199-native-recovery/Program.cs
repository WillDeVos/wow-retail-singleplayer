using WoWRetailLauncher.Services;
using System.Security.Cryptography;
using System.Text;
int n=0;
void Check(bool ok,string reason)
{
    if(!ok)throw new Exception("R201 ORIGINAL native recovery: "+reason);
    n++;
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r199-pure-"+Guid.NewGuid().ToString("N"));
LocalSettings.Home=root;
Directory.CreateDirectory(Path.Combine(root,"updater","source"));
try
{
    var old=Encoding.ASCII.GetBytes("MZ-R199-ORIGINAL-OLD-VERSION-RECOVERY");
    var next=Encoding.ASCII.GetBytes("MZ-R199-VERIFIED-NEW-VERSION-TEST");
    var prior=Convert.ToHexString(SHA256.HashData(old)).ToLowerInvariant();
    var incoming=Convert.ToHexString(SHA256.HashData(next)).ToLowerInvariant();
    var helper=Path.Combine(root,"updater","source","WoWRS-update-helper.exe");
    File.WriteAllBytes(helper,old);
    File.WriteAllBytes(helper,Encoding.ASCII.GetBytes("MZ-TAMPERED-HELPER"));
    Check(NativeUpdateRecovery.VerifiedRecoveryHelperPath(
        Path.Combine(root,"nonexistent.native-update-pending.json")) is null,
        "missing receipt hides recovery action");
    File.WriteAllBytes(helper,old);
    Check(NativeUpdateRecovery.VerifiedRecoveryHelperPath(
        Path.Combine(root,"nonexistent.native-update-pending.json")) is null,
        "missing receipt remains fail closed");
    foreach(var state in new[]{"prepared","missing","partial","complete","restored","tamper"})
    {
        var dir=Path.Combine(root,state);
        Directory.CreateDirectory(dir);
        var dest=Path.Combine(dir,"NativeLauncher.exe");
        var backup=dest+".previous-20261207000000.exe";
        File.WriteAllBytes(dest,old);
        var journal=NativeUpdateRecovery.Prepare(dest,backup,prior,incoming,helper);
        Check(File.Exists(journal),state+" receipt exists");
        Check(NativeUpdateRecovery.Inspect(journal).State=="prepared",state+" prepared state");
        try { NativeUpdateRecovery.Prepare(dest,backup,prior,incoming,helper);throw new Exception("overwrote journal"); }
        catch(InvalidDataException){Check(true,state+" no journal overwrite");}
        if(state=="prepared")
        {
            Check(NativeUpdateRecovery.VerifiedRecoveryHelperPath(journal)==helper,
                "prepared receipt offers only verified-helper cleanup");
            var approvedReceipt=NativeUpdateRecovery.ReceiptSha256(journal);
            Check(approvedReceipt is not null,"prepared receipt snapshot is hash-bound");
            Check(NativeUpdateRecovery.Recover(journal,helper,
                expectedReceiptSha256:new string('0',64))=="refused",
                "changed receipt snapshot refuses cleanup");
            Check(File.Exists(journal),"receipt mismatch leaves journal untouched");
            Check(NativeUpdateRecovery.Recover(journal,helper,
                expectedReceiptSha256:approvedReceipt)=="prepared",
                "prepared receipt cleanup keeps original and clears only journal");
            Check(File.ReadAllBytes(dest).SequenceEqual(old),"prepared source unchanged");
        }
        else
        {
            File.Move(dest,backup);
            if(state is "partial" or "tamper")
                File.WriteAllBytes(dest,Encoding.ASCII.GetBytes("MZ-CORRUPTED-PARTIAL"));
            if(state=="complete")File.WriteAllBytes(dest,next);
            if(state=="restored")File.WriteAllBytes(dest,old);
            if(state=="tamper")
            {
                File.WriteAllBytes(backup,Encoding.ASCII.GetBytes("MZ-UNTRUSTED-BACKUP"));
                Check(NativeUpdateRecovery.Inspect(journal).State=="refused",
                    "bad backup checksum refuses recovery");
                Check(NativeUpdateRecovery.Recover(journal,helper)=="refused",
                    "bad backup left unchanged");
                File.WriteAllBytes(backup,old);
            }
            Check(NativeUpdateRecovery.Inspect(journal).State==
                (state=="tamper"?"partial":state),state+" diagnostic");
            Check((NativeUpdateRecovery.VerifiedRecoveryHelperPath(journal)==helper)
                ==(state is "prepared" or "missing" or "partial" or "complete" or "restored" or "tamper"),
                state+" guided helper availability follows verified recoverable state");
            if(state=="missing")
            {
                File.WriteAllBytes(helper,Encoding.ASCII.GetBytes("MZ-TAMPERED-HELPER"));
                Check(NativeUpdateRecovery.VerifiedRecoveryHelperPath(journal) is null,
                    "tampered helper hides explicit recovery action");
                File.WriteAllBytes(helper,old);
            }
            Check(NativeUpdateRecovery.Recover(journal,Path.Combine(root,"not-helper.exe"))
                =="refused",state+" unauthorized helper rejected");
            var result=NativeUpdateRecovery.Recover(journal,helper);
            Check(result==(state=="missing"?"restored-missing":
                state=="complete"?"complete":state=="restored"?"restored":"restored-partial"),state+" recovery outcome");
            Check(File.ReadAllBytes(dest).SequenceEqual(state=="complete"?next:old),
                state+" exact recovered hash");
            if(state is "partial" or "tamper")
                Check(Directory.GetFiles(dir,"*.incomplete-*.exe").Length==1,
                    state+" incomplete replacement quarantined");
        }
        Check(!File.Exists(journal),state+" receipt cleared after verified recovery or explicit cleanup");
    }
    Console.WriteLine("R201_COMPILED_ORIGINAL_NATIVE_RECEIPT_CLEANUP_PASS assertions="+n);
}
finally
{
    if(Directory.Exists(root))Directory.Delete(root,true);
}
namespace WoWRetailLauncher.Services
{
    internal static class LocalSettings
    {
        internal static string Home { get; set; } = "";
    }
}
