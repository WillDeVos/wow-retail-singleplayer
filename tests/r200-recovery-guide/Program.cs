using WoWRetailLauncher.Services;
using System.Security.Cryptography;
using System.Text;
int n=0;
void Check(bool accepted,string why)
{
 if(!accepted)throw new Exception("R200 recovery action instructions: "+why);
 n++;
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r200-user-guide-"+Guid.NewGuid().ToString("N"));
LocalSettings.Home=root;
Directory.CreateDirectory(Path.Combine(root,"updater","source"));
try
{
 var old=Encoding.ASCII.GetBytes("MZ-R200-PREVIOUS-EXE-DO-NOT-LAUNCH");
 var newer=Encoding.ASCII.GetBytes("MZ-R200-INCOMING-EXE-DO-NOT-LAUNCH");
 var oldSha=Convert.ToHexString(SHA256.HashData(old)).ToLowerInvariant();
 var newSha=Convert.ToHexString(SHA256.HashData(newer)).ToLowerInvariant();
 var helper=Path.Combine(root,"updater","source","WoWRS-update-helper.exe");
 File.WriteAllBytes(helper,old);
 foreach(var state in new[]{"prepared","missing","partial","complete","restored"})
 {
  var dir=Path.Combine(root,state);
  Directory.CreateDirectory(dir);
  var dest=Path.Combine(dir,"Native.exe");
  var backup=dest+".previous-20261207000000.exe";
  File.WriteAllBytes(dest,old);
  var journal=NativeUpdateRecovery.Prepare(dest,backup,oldSha,newSha,helper);
  if(state is "missing" or "partial" or "complete" or "restored")
  {
   File.Move(dest,backup);
   if(state=="partial")File.WriteAllBytes(dest,Encoding.ASCII.GetBytes("MZ-PARTIAL"));
   if(state=="complete")File.WriteAllBytes(dest,newer);
   if(state=="restored")File.WriteAllBytes(dest,old);
  }
  var before=File.Exists(dest)?File.ReadAllBytes(dest):Array.Empty<byte>();
  var priorBackup=File.Exists(backup)?File.ReadAllBytes(backup):Array.Empty<byte>();
  var guide=NativeUpdateRecovery.DescribeOwnerAction(journal);
  Check(guide.State==state,state+" exact state");
  Check(guide.CanCopy,state+" valid helper permits explicit manual command");
  Check(guide.Command.Contains("--recover-native-update"),state+" correct native helper CLI");
  Check(guide.Command.Contains("'"+helper+"'"),state+" private original helper");
  Check(guide.Command.Contains("'"+journal+"'"),state+" exact receipt path");
  Check(guide.Guidance.Contains("explicitly approve"),state+" not automatic");
  Check(guide.Guidance.Contains("PowerShell"),state+" user-friendly Windows guidance");
  Check(guide.Guidance.Contains("ONLY finalize")== (state is "prepared" or "complete" or "restored"),
    state+" correct finalization versus restore wording");
  Check((!File.Exists(dest)&&before.Length==0)
    || File.ReadAllBytes(dest).SequenceEqual(before),state+" read-only cannot mutate installed EXE");
  Check(!File.Exists(backup) || File.ReadAllBytes(backup).SequenceEqual(priorBackup),
    state+" read-only cannot mutate previous EXE");
  Check(File.Exists(journal),state+" read-only cannot clear journal");
 }
 var missing=Path.Combine(root,"missing","Native.exe.native-update-pending.json");
 File.Delete(helper);
 var refused=NativeUpdateRecovery.DescribeOwnerAction(missing);
 Check(!refused.CanCopy,"missing original helper blocks copying a command");
 Check(string.IsNullOrEmpty(refused.Command),"no unverified helper command");
 Check(refused.State=="refused","missing helper diagnostic refused");
 var nothing=NativeUpdateRecovery.DescribeOwnerAction(
   Path.Combine(root,"unused.exe.native-update-pending.json"));
 Check(nothing.State=="none" && !nothing.CanCopy && nothing.Command.Length==0,
   "no journal means no unnecessary button");
 Console.WriteLine("R200_COMPILED_ORIGINAL_RECOVERY_MANUAL_INSTRUCTIONS_PASS assertions="+n);
}
finally
{
 if(Directory.Exists(root))Directory.Delete(root,true);
}
namespace WoWRetailLauncher.Services
{
 internal static class LocalSettings
 {
   internal static string Home {get;set;}="";
 }
}
