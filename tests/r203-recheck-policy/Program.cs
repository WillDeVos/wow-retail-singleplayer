using WoWRetailLauncher.Services;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
int assertions=0;
void Check(bool ok,string reason)
{
 if(!ok)throw new Exception("R203 original read-only recovery revalidation: "+reason);
 assertions++;
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r203-recheck-"+Guid.NewGuid().ToString("N"));
LocalSettings.Home=root;
Directory.CreateDirectory(root);
try
{
    var original=Encoding.ASCII.GetBytes("MZ-R203-VERIFIED-OLD-SYNTHETIC");
    var altered=Encoding.ASCII.GetBytes("MZ-R203-UNVERIFIED-HELPER-SYNTHETIC");
    var oldSha=Convert.ToHexString(SHA256.HashData(original)).ToLowerInvariant();
    var incomingSha=Convert.ToHexString(SHA256.HashData(altered)).ToLowerInvariant();
    var installed=Path.Combine(root,"synthetic-launcher.exe");
    var updater=Path.Combine(root,"updater","verified");
    Directory.CreateDirectory(updater);
    var helper=Path.Combine(updater,"WoWRS-update-helper.exe");
    File.WriteAllBytes(installed,original);
    File.WriteAllBytes(helper,original);
    var backup=installed+".previous-20261207000000.exe";
    var journal=NativeUpdateRecovery.Prepare(installed,backup,oldSha,incomingSha,helper);
    var snapshot=new NativeUpdateRecovery.Receipt(1,
        Path.GetFullPath(installed),Path.GetFullPath(backup),
        oldSha,incomingSha,Path.GetFullPath(helper));
    // Distinguish an UNCOMMITTED temporary fragment from an authoritative
    // pending receipt; never tell the owner that a committed receipt exists.
    var orphanJournal=Path.Combine(root,"standalone-orphan.exe.native-update-pending.json");
    File.WriteAllText(orphanJournal+".writing-r203","{synthetic untrusted fragment}",Encoding.UTF8);
    var orphanReview=NativeUpdateRecovery.DescribeOwnerAction(orphanJournal);
    Check(orphanReview.State=="orphaned"&&!orphanReview.CanCopy
        &&orphanReview.Command.Length==0,"orphan cannot offer executable recovery");
    Check(orphanReview.Guidance.Contains("receipt was never committed")
        &&orphanReview.Guidance.Contains("temporary fragment")
        &&orphanReview.Guidance.Contains("manual review"),
        "owner guidance distinguishes uncommitted fragment from recovery receipt");
    var unchangedReceipt=File.ReadAllBytes(journal);
    Check(NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "original receipt and helper approved when unchanged");
    Check(NativeUpdateRecovery.DescribeOwnerAction(journal).CanCopy,
        "read-only instructions gated and initially available");
    Check(NativeUpdateRecovery.Inspect(journal).State=="prepared","original journal prepared");
    Check(File.ReadAllBytes(installed).SequenceEqual(original),"EXE unchanged after checks");
    Check(!File.Exists(backup),"no replacement/backup action");
    File.WriteAllBytes(helper,altered);
    Check(!NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "helper replaced after first check rejected");
    Check(!NativeUpdateRecovery.DescribeOwnerAction(journal).CanCopy,
        "stale copied instructions not reissued on changed helper");
    Check(File.ReadAllBytes(journal).SequenceEqual(unchangedReceipt),
        "tampered helper causes no journal edit");
    File.WriteAllBytes(helper,original);
    Check(NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "original helper restored to expected hash passes");
    var changed=new NativeUpdateRecovery.Receipt(1,
        Path.GetFullPath(installed),Path.GetFullPath(backup),
        oldSha,Convert.ToHexString(SHA256.HashData(
            Encoding.ASCII.GetBytes("MZ-R203-DIFFERENT-NEW"))).ToLowerInvariant(),
        Path.GetFullPath(helper));
    File.WriteAllText(journal,JsonSerializer.Serialize(changed),Encoding.UTF8);
    Check(!NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "receipt swapped to other bounded valid transaction rejected");
    Check(!NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,
         snapshot with{HelperPath=Path.Combine(root,"elsewhere","WoWRS-update-helper.exe")}),
        "fabricated helper path cannot authorize");
    File.WriteAllBytes(journal,unchangedReceipt);
    Check(NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "exact original receipt bytes restored and revalidated");
    var wrongVersion=snapshot with{Schema=99};
    Check(!NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,wrongVersion),
        "wrong schema snapshot refuses even if on-disk valid");
    File.Delete(helper);
    Check(!NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "helper deleted between read-only authorizations rejected");
    File.WriteAllBytes(helper,original);
    Check(NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "recheck original helper after reappearing");
    File.Delete(journal);
    Check(!NativeUpdateRecovery.IsManualRecoveryAuthorizationCurrent(journal,snapshot),
        "journal deleted before second check refuses");
    Check(!NativeUpdateRecovery.DescribeOwnerAction(journal).CanCopy,
        "no command for missing journal");
    Check(File.ReadAllBytes(installed).SequenceEqual(original),
        "every synthetic staged exchange retained exact original EXE");
    Check(!File.Exists(backup),"no file move or restore ever executed");
    Console.WriteLine("R203_COMPILED_ORIGINAL_TOCTOU_RECHECK_READONLY_PASS assertions="+assertions);
}
finally
{
 if(Directory.Exists(root))Directory.Delete(root,true);
}
namespace WoWRetailLauncher.Services
{
 internal static class LocalSettings{internal static string Home{get;set;}="";}
}
