using WoWRetailLauncher.Services;
int assertions=0;
void Check(bool ok,string reason)
{
 if(!ok)throw new Exception("R201 original first-run guide: "+reason);
 assertions++;
}
var p=LauncherR201FirstRunTaskGuidance.Evaluate("","",false,false,
 false,false,false,false,false);
Check(p.ServerNextStep.Contains("hostname"),"missing hostname");
Check(p.PlayerNextStep.Contains("SOAP"),"restricted admin step");
Check(p.ServerButton=="Set up private server","first-run server button");
Check(p.PlayerButton=="Review player accounts","first-run player button");
Check(p.SafeToReviewServer&&p.SafeToReviewPlayers,"only local navigation");
Check(p.Summary.Contains("not prove original retail client compatibility"),"compatibility honest");
p=LauncherR201FirstRunTaskGuidance.Evaluate("host","",false,false,
 false,false,false,false,false);
Check(p.ServerNextStep.Contains("username"),"missing server username");
Check(p.ServerButton=="Review server setup","configured hostname");
p=LauncherR201FirstRunTaskGuidance.Evaluate("host","admin",false,false,
 false,false,false,false,false);
Check(p.ServerNextStep.Contains("independently verify"),"fingerprint step");
Check(p.ServerNextStep.Contains("explicitly"),"explicit SSH");
p=LauncherR201FirstRunTaskGuidance.Evaluate("host","admin",true,false,
 false,false,false,false,false);
Check(p.ServerNextStep.Contains("verified in this session"),"session scoped");
Check(p.ServerNextStep.Contains("separate approval"),"no server autoaction");
foreach(var remote in new[]{false,true})
{
 p=LauncherR201FirstRunTaskGuidance.Evaluate("h","u",false,remote,
  false,false,false,false,false);
 Check(p.PlayerNextStep.Contains(remote?"verified SSH":"SOAP"),"remote restriction");
}
p=LauncherR201FirstRunTaskGuidance.Evaluate("h","u",true,false,
 true,false,false,false,false);
Check(p.PlayerNextStep.Contains("password"),"admin secret required");
Check(p.PlayerNextStep.Contains("not be saved"),"no secret persistence");
p=LauncherR201FirstRunTaskGuidance.Evaluate("h","u",true,false,
 true,true,false,false,false);
Check(p.PlayerNextStep.Contains("username"),"missing player username");
p=LauncherR201FirstRunTaskGuidance.Evaluate("h","u",true,false,
 true,true,true,false,false);
Check(p.PlayerNextStep.Contains("valid player password"),"missing valid password");
p=LauncherR201FirstRunTaskGuidance.Evaluate("h","u",true,false,
 true,true,true,true,false);
Check(p.PlayerNextStep.Contains("separately approved"),"no automatic SOAP request");
Check(p.PlayerNextStep.Contains("no SOAP request"),"not a performed request");
p=LauncherR201FirstRunTaskGuidance.Evaluate("h","u",true,true,
 true,true,true,true,true);
Check(!p.SafeToReviewPlayers,"busy account protections");
Check(p.PlayerNextStep.Contains("busy"),"busy guidance");
Console.WriteLine("R201_COMPILED_ORIGINAL_FIRST_RUN_TASK_POLICY_PASS assertions="+assertions);
