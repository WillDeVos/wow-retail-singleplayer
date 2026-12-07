using WoWRetailLauncher.Services;
int n=0;
void Check(bool ok,string reason)
{
 if(!ok)throw new Exception("R204 read-only first-run status: "+reason);
 n++;
}
var d=LauncherR204TaskDiagnosticPolicy.Evaluate(false,false,false,false,false,false,false);
Check(d.Summary.Contains("Server setup:"),"server status title");
Check(d.Summary.Contains("Players:"),"players status title");
Check(d.Summary.Contains("hostname needed"),"server hostname missing");
Check(d.Summary.Contains("administrator fields incomplete"),"missing local administrator");
Check(d.Summary.Contains("not a game-login or compatibility test"),"no false compatibility");
Check(!d.PreferServerReview&&d.NextFocusTarget is null,"no forced remote review in local mode");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,false,false,false,false,false,false);
Check(d.ServerStatus=="server username needed","server username needed");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,true,false,false,false,false,false);
Check(d.ServerStatus=="SSH not verified this session","identity not authenticated by entered text");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,true,true,false,false,false,false);
Check(d.ServerStatus=="SSH verified this session","session-only verified SSH");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,true,false,true,false,false,false);
Check(d.PreferServerReview&&d.NextFocusTarget=="PlayerReviewServer","remote unverified first navigates to server");
Check(d.PlayerStatus.Contains("verify server SSH"),"remote guard visible");
Check(!d.Summary.Contains("ready to create"),"no premature account ready");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,true,true,true,false,false,false);
Check(!d.PreferServerReview&&d.NextFocusTarget is null,"verified remote returns to SOAP fields");
Check(d.PlayerStatus=="administrator fields incomplete","restricted SOAP required");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,true,true,true,true,false,false);
Check(d.PlayerStatus=="player fields incomplete","player field pending");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,true,true,true,true,true,false);
Check(d.PlayerStatus.Contains("no account request sent"),"local input readiness not SOAP execution");
Check(d.Summary.Contains("not a game-login"),"no original game test claim");
d=LauncherR204TaskDiagnosticPolicy.Evaluate(true,true,false,true,true,true,true);
Check(!d.PreferServerReview&&d.NextFocusTarget is null,"busy never focuses actionable review");
Check(d.PlayerStatus=="request in progress","busy explicit");
Check(d.Summary.Contains("not a game-login"),"busy not compatible");
var marker="SENSITIVE_USERNAME_SENSITIVE_HOST_PASSWORD_SHA256_MARKER";
var x=LauncherR204TaskDiagnosticPolicy.Evaluate(
    marker.Length>0,marker.Length>0,false,true,true,true,false);
Check(!x.Summary.Contains(marker),"diagnostic has no raw usernames/hostnames or passwords");
Check(!x.PlayerStatus.Contains(marker),"no secret in player status");
Check(!x.ServerStatus.Contains(marker),"no private identity in server status");
Check(!x.Summary.Contains("192.168."),"no synthetic address exported");
Check(!x.Summary.Contains("ssh-ed25519"),"no SSH host fingerprint exported");
var cue=LauncherR198PlayerNextFieldPolicy.Evaluate("admin",true,"valid_user",true,false);
Check(cue.TargetName=="ListPlayerAccountsButton","original player command remains separate");
Check(LauncherPlayerReadinessPolicy.Evaluate("admin",true,true,true,false).AdminReady,
  "original authoritative restricted SOAP form policy retained");
Console.WriteLine("R204_COMPILED_ORIGINAL_TASK_STATUS_NO_SECRET_POLICY_PASS assertions="+n);
