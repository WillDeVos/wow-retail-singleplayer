using WoWRetailLauncher.Services;
using System.Security.Cryptography;
using System.Text;
int n=0;
void Check(bool ok,string reason)
{
 if(!ok)throw new Exception("R201 original uncommitted journal: "+reason);
 n++;
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r201-policy-"+Guid.NewGuid().ToString("N"));
LocalSettings.Home=root;
Directory.CreateDirectory(root);
try
{
 var old=Encoding.ASCII.GetBytes("MZ-R201-ORIGINAL-OLD-EXE");
 var next=Encoding.ASCII.GetBytes("MZ-R201-SYNTHETIC-INCOMING-EXE");
 var oldSha=Convert.ToHexString(SHA256.HashData(old)).ToLowerInvariant();
 var nextSha=Convert.ToHexString(SHA256.HashData(next)).ToLowerInvariant();
 var dest=Path.Combine(root,"Launcher.exe");
 var backup=dest+".previous-20261207000000.exe";
 var helper=Path.Combine(root,"WoWRS-update-helper.exe");
 File.WriteAllBytes(dest,old);
 File.WriteAllBytes(helper,old);
 var receipt=NativeUpdateRecovery.JournalFor(dest);
 Check(NativeUpdateRecovery.Inspect(receipt).State=="none","initial state");
 var threw=false;
 try
 {
  NativeUpdateRecovery.Prepare(dest,backup,oldSha,nextSha,helper,temp=>
  {
   Check(File.Exists(temp),"write-through temp receipt exists");
   Check(new FileInfo(temp).Length>60,"bounded receipt bytes flushed");
   Check(!File.Exists(receipt),"no committed journal before atomic move");
   Check(File.ReadAllBytes(dest).SequenceEqual(old),"previous EXE still original");
   throw new IOException("Synthetic interruption BEFORE receipt commit");
  });
 }
 catch(IOException){threw=true;}
 Check(threw,"synthetic caught exception");
 Check(Directory.GetFiles(root,"*.writing-*").Length==0,
   "ordinary managed exception cleans incomplete temp receipt");
 var orphan=receipt+".writing-deadbeef";
 File.WriteAllText(orphan,"{untrusted fragment}",Encoding.UTF8);
 Check(File.Exists(dest)&&File.ReadAllBytes(dest).SequenceEqual(old),
   "orphan cannot change original EXE");
 Check(NativeUpdateRecovery.Inspect(receipt).State=="orphaned",
   "orphaned journal gets distinct read-only status");
 Check(!NativeUpdateRecovery.Inspect(receipt).CanRecover,
   "no recovery from unfinished uncommitted receipt");
 var guidance=NativeUpdateRecovery.DescribeOwnerAction(receipt);
 Check(!guidance.CanCopy&&guidance.Command.Length==0,
   "orphan cannot generate executable recovery command");
 Check(guidance.Guidance.Contains("manual review"),
   "owner receives cautious manual review guidance");
 var guard=false;
 try {NativeUpdateRecovery.Prepare(dest,backup,oldSha,nextSha,helper);}
 catch(InvalidDataException){guard=true;}
 Check(guard,"new updater refuses stale orphan");
 Check(!File.Exists(receipt),"orphan cannot become authoritative receipt");
 Check(File.ReadAllBytes(dest).SequenceEqual(old),
   "fail closed retains exact prior EXE");
 Check(!File.Exists(backup),"no previous backup moved");
 File.Delete(orphan); // local synthetic fixture cleanup only
 Check(NativeUpdateRecovery.Inspect(receipt).State=="none",
   "safe cleanup of *synthetic test* returns to clean state");
 var prepared=NativeUpdateRecovery.Prepare(dest,backup,oldSha,nextSha,helper);
 Check(prepared==receipt&&File.Exists(receipt),"legitimate transaction still works");
 Check(NativeUpdateRecovery.Inspect(receipt).State=="prepared",
   "original source intact while journal committed");
 Check(File.ReadAllBytes(dest).SequenceEqual(old),
   "prepare does not rename previous EXE");
 Check(!File.Exists(backup),"prepare leaves backup path unused");
 Console.WriteLine("R201_COMPILED_ORIGINAL_UNCOMMITTED_JOURNAL_POLICY_PASS assertions="+n);
}
finally {if(Directory.Exists(root))Directory.Delete(root,true);}
namespace WoWRetailLauncher.Services
{
 internal static class LocalSettings {internal static string Home {get;set;}="";}
}
