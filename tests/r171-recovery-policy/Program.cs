// First-party recovery decision tests: strings and receipts only, never files.
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;

var checks=0;
void Check(bool accepted,string name)
{
    if(!accepted) throw new InvalidOperationException("R171_RECOVERY_FAILED: "+name);
    checks++;
}
static ClientCopyReceipt Receipt(string root,bool verified=true,string phase="Verified")
    =>new(){CopyRoot=root,FullSha256Verified=verified,Phase=phase,Version="synthetic"};

var old=Receipt(@"F:\synthetic\retail-12.1.7.71240-20261202-aaaaaaaa");
var recent=Receipt(@"F:\synthetic\retail-12.1.7.71319-20261206-bbbbbbbb");
Check(VaultRecoveryPolicy.Decide(null,recent)==VaultRecoveryAction.UseVerifiedSelection,
    "first-run choosing new verified copy");
Check(VaultRecoveryPolicy.Decide("",recent)==VaultRecoveryAction.UseVerifiedSelection,
    "empty saved choice");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,recent)==VaultRecoveryAction.UseVerifiedSelection,
    "same exact selected path");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot.ToUpperInvariant(),recent)
      ==VaultRecoveryAction.UseVerifiedSelection,"same case-insensitive selected path");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,old)
      ==VaultRecoveryAction.ConfirmExplicitVersionChange,
    "changing to older build needs confirmation");
Check(VaultRecoveryPolicy.Decide(old.CopyRoot,recent)
      ==VaultRecoveryAction.ConfirmExplicitVersionChange,
    "changing to newer build needs confirmation");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,
      Receipt(recent.CopyRoot+"-moved"))==VaultRecoveryAction.ConfirmExplicitVersionChange,
    "same version under another directory needs confirmation");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,null)==VaultRecoveryAction.RejectUnverified,
    "no receipt rejected");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,
      Receipt(old.CopyRoot,false))==VaultRecoveryAction.RejectUnverified,
    "failed receipt cannot be selected");
Check(VaultRecoveryPolicy.Decide(null,
      Receipt(old.CopyRoot,false))==VaultRecoveryAction.RejectUnverified,
    "first-run failed receipt rejected");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,
      Receipt(old.CopyRoot,true,"FailedNotAccepted"))==VaultRecoveryAction.RejectUnverified,
    "inconsistent verified flag rejected");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,
      Receipt(old.CopyRoot,true,"Paused"))==VaultRecoveryAction.RejectUnverified,
    "paused receipt rejected");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,
      Receipt(""))==VaultRecoveryAction.RejectUnverified,
    "empty candidate path rejected");
Check(VaultRecoveryPolicy.Decide(recent.CopyRoot,
      Receipt("  "))==VaultRecoveryAction.RejectUnverified,
    "whitespace candidate path rejected");
Check(VaultRecoveryPolicy.Decide(null,old)==VaultRecoveryAction.UseVerifiedSelection,
    "previously preserved version remains explicitly selectable");
Console.WriteLine($"R171_RECOVERY_POLICY_PASS checks={checks} synthetic=true client_io=false");
