using WoWRetailLauncher.Services;
var count=0;
void Check(bool valid,string reason)
{
    if(!valid)throw new Exception("R196 focus-policy regression: "+reason);
    count++;
}
string[] names={"ServerHost","WizardReadIdentityButton",
    "ServerLoginPassword","WizardReconnectButton",
    "ServerStaging","WizardViewReleasesButton"};
for(var i=0;i<6;i++)
{
    var cue=LauncherServerStepFocusPolicy.Evaluate(i,false,false);
    Check(cue.TargetName==names[i],"exact original WPF focus target step "+i);
    Check(cue.ButtonLabel.StartsWith("Focus "), "only focus navigation "+i);
    Check(cue.Guidance.Length>=35,"explicit nonclaiming help text "+i);
}
var fingerprint=LauncherServerStepFocusPolicy.Evaluate(1,true,false);
Check(fingerprint.TargetName=="ServerFingerprint","trusted-fingerprint panel target");
Check(fingerprint.Guidance.Contains("does not trust"),"focusing cannot trust identity");
var service=LauncherServerStepFocusPolicy.Evaluate(5,false,true);
Check(service.TargetName=="ServerService","advanced service selection target");
Check(service.Guidance.Contains("approval"),"advanced focus never approves service action");
Check(LauncherServerStepFocusPolicy.Evaluate(1,true,true).TargetName=="ServerService",
    "advanced mode overrides previous fingerprint state");
foreach(var step in new[]{-1,6,123})
{
    try{_ =LauncherServerStepFocusPolicy.Evaluate(step,false,false);
        throw new Exception("invalid step wrongly accepted");}
    catch(ArgumentOutOfRangeException){count++;}
}
Console.WriteLine("R196_COMPILED_ORIGINAL_SERVER_STEP_FOCUS_PASS assertions="+count);
