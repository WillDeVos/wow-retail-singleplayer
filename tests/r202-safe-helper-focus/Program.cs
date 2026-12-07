using WoWRetailLauncher.Services;
using System.Security.Cryptography;
using System.Text;
int n=0;
void Check(bool ok,string reason)
{
 if(!ok)throw new Exception("R202 original safe-helper/focus: "+reason);
 n++;
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r202-policy-"+Guid.NewGuid().ToString("N"));
LocalSettings.Home=root;
Directory.CreateDirectory(root);
try
{
 var old=Encoding.ASCII.GetBytes("MZ-R202-VERIFIED-OLD-SYNTHETIC-EXE");
 var newer=Encoding.ASCII.GetBytes("MZ-R202-UNTRUSTED-NEW-SYNTHETIC-EXE");
 var previousSha=Convert.ToHexString(SHA256.HashData(old)).ToLowerInvariant();
 var incomingSha=Convert.ToHexString(SHA256.HashData(newer)).ToLowerInvariant();
 var updater=Path.Combine(root,"updater","source-original");
 Directory.CreateDirectory(updater);
 var helper=Path.Combine(updater,"WoWRS-update-helper.exe");
 var installed=Path.Combine(root,"portable-synthetic.exe");
 File.WriteAllBytes(helper,old);
 File.WriteAllBytes(installed,old);
 var backup=installed+".previous-20261207000000.exe";
 var journal=NativeUpdateRecovery.Prepare(installed,backup,previousSha,incomingSha,helper);
 var good=NativeUpdateRecovery.DescribeOwnerAction(journal);
 Check(good.State=="prepared"&&good.CanCopy,"good original staged helper accepted");
 Check(good.Command.Contains("--recover-native-update"),"manual command syntax only");
 Check(NativeUpdateRecovery.IsVerifiedOriginalHelper(journal),"original helper bytes verified");
 var before=File.ReadAllBytes(installed);
 var receiptBytes=File.ReadAllBytes(journal);
 File.WriteAllBytes(helper,newer);
 var replaced=NativeUpdateRecovery.DescribeOwnerAction(journal);
 Check(!replaced.CanCopy&&replaced.Command.Length==0,"tampered original helper refused");
 Check(replaced.State=="refused","tampered helper diagnostic");
 Check(!NativeUpdateRecovery.IsVerifiedOriginalHelper(journal),"replacement digest cannot pass");
 Check(File.ReadAllBytes(installed).SequenceEqual(before),"replacement rejection didn't touch original EXE");
 Check(File.ReadAllBytes(journal).SequenceEqual(receiptBytes),"replacement rejection didn't delete journal");
 File.WriteAllBytes(helper,old);
 Check(NativeUpdateRecovery.IsVerifiedOriginalHelper(journal),"restored synthetic helper revalidates");
 File.Delete(helper);
 Check(!NativeUpdateRecovery.DescribeOwnerAction(journal).CanCopy,"missing original helper refused");
 Check(!NativeUpdateRecovery.IsVerifiedOriginalHelper(journal),"missing helper validation false");
 File.WriteAllBytes(helper,old);
 var wrongName=Path.Combine(updater,"WoWRS-untrusted-helper.exe");
 File.WriteAllBytes(wrongName,old);
 var wrongNameInstall=Path.Combine(root,"wrong-name.exe");
 File.WriteAllBytes(wrongNameInstall,old);
 var wrongNameJournal=NativeUpdateRecovery.Prepare(wrongNameInstall,
   wrongNameInstall+".previous-20261207000001.exe",previousSha,incomingSha,wrongName);
 Check(!NativeUpdateRecovery.IsVerifiedOriginalHelper(wrongNameJournal),"wrong executable name rejected");
 Check(!NativeUpdateRecovery.DescribeOwnerAction(wrongNameJournal).CanCopy,"wrong filename no command");
 var outside=Path.Combine(root,"outside","WoWRS-update-helper.exe");
 Directory.CreateDirectory(Path.GetDirectoryName(outside)!);
 File.WriteAllBytes(outside,old);
 var otherInstall=Path.Combine(root,"outside-check.exe");
 File.WriteAllBytes(otherInstall,old);
 var otherJournal=NativeUpdateRecovery.Prepare(otherInstall,
    otherInstall+".previous-20261207000002.exe",previousSha,incomingSha,outside);
 Check(!NativeUpdateRecovery.IsVerifiedOriginalHelper(otherJournal),"correct bytes outside updater directory rejected");
 Check(!NativeUpdateRecovery.DescribeOwnerAction(otherJournal).CanCopy,"outside path cannot produce command");
 var symlinkPath=Path.Combine(root,"updater","link-container");
 var linkCreated=false;
 try
 {
  Directory.CreateSymbolicLink(symlinkPath,Path.Combine(root,"outside"));
  linkCreated=true;
 }
 catch(UnauthorizedAccessException){}
 catch(IOException){}
 if(linkCreated)
 {
  var linkedHelper=Path.Combine(symlinkPath,"WoWRS-update-helper.exe");
  var linkedInstall=Path.Combine(root,"linked-check.exe");
  File.WriteAllBytes(linkedInstall,old);
  var linkedJournal=NativeUpdateRecovery.Prepare(linkedInstall,
   linkedInstall+".previous-20261207000003.exe",previousSha,incomingSha,linkedHelper);
  Check(!NativeUpdateRecovery.IsVerifiedOriginalHelper(linkedJournal),"junction or symlink escape rejected");
  Check(!NativeUpdateRecovery.DescribeOwnerAction(linkedJournal).CanCopy,"linked helper cannot get command");
 }
 var none=NativeUpdateRecovery.DescribeOrphanedDiagnostic(
   Path.Combine(root,"nothing.native-update-pending.json"));
 Check(!none.CanCopy&&none.Text.Length==0,"no orphan has no diagnostic");
 var orphanPath=Path.Combine(root,"native-synthetic.exe.native-update-pending.json");
 var fragment=orphanPath+".writing-r202";
 File.WriteAllText(fragment,"{orphaned incomplete temporary journal}",Encoding.UTF8);
 var report=NativeUpdateRecovery.DescribeOrphanedDiagnostic(orphanPath);
 Check(report.CanCopy,"orphan offers copy-only status");
 Check(report.Text.Contains("not committed"),"orphan describes missing committed receipt");
 Check(report.Text.Contains("Recovery command: NONE"),"no executable command included");
 Check(!report.Text.Contains(root),"diagnostic does not include user-specific path");
 Check(!report.Text.Contains("--recover-native-update"),"diagnostic cannot be executed as recovery");
 Check(!report.Text.Contains(previousSha),"diagnostic no private SHA");
 Check(File.Exists(fragment)&&!File.Exists(orphanPath),"diagnostic read only");
 Check(NativeUpdateRecovery.Inspect(orphanPath).State=="orphaned","original orphan classification intact");
 foreach(var pair in new[]{
   (host:(string?)"", user:(string?)"", expected:"ServerHost"),
   (host:(string?)"server.example.invalid",user:(string?)"",expected:"ServerUser"),
   (host:(string?)"server.example.invalid",user:(string?)"synthetic",expected:"ServerHost")
 })
 {
  var cue=LauncherR202QuickFocusPolicy.Server(pair.host,pair.user);
  Check(cue.TargetName==pair.expected,"next server WPF focus "+pair.expected);
  Check(!cue.Guidance.Contains("password"),"does not echo a credential");
 }
 Check(File.ReadAllBytes(installed).SequenceEqual(before),"all read-only checks preserved existing synthetic EXE");
 Check(File.ReadAllBytes(journal).SequenceEqual(receiptBytes),"all read-only checks preserved receipt");
 Console.WriteLine("R202_COMPILED_ORIGINAL_HELPER_AND_FOCUS_POLICY_PASS assertions="+n);
}
finally
{
 if(Directory.Exists(root))Directory.Delete(root,true);
}
namespace WoWRetailLauncher.Services
{
 internal static class LocalSettings{internal static string Home{get;set;}="";}
}
