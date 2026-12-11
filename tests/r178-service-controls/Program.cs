using WoWRetailLauncher.Services;

// Production policy compiled on the GitHub-hosted Windows runner.
// No external connectivity or game/owner file operations are permitted.
var checks=0;
var now=new DateTimeOffset(2026,12,6,12,0,0,TimeSpan.Zero);
void Check(bool ok,string name)
{
    if(!ok) throw new InvalidOperationException("R178_SERVICE_POLICY_FAIL: "+name);
    checks++;
}
ServiceObservation Observation(string service="worldserver",
    string platform="Linux",bool system=false,string state="running")
    =>new(service,platform,system,state,now);
ServiceActionReadiness Decide(ServiceObservation? last=null,
    bool auth=true,bool same=true,bool busy=false,
    string service="worldserver",string platform="Linux",bool sudo=false)
    =>ServerServiceActionPolicy.Review(auth,same,busy,service,platform,sudo,last,now);
void NoChanges(ServiceActionReadiness plan,string name)
    =>Check(!plan.CanStart&&!plan.CanStop&&!plan.CanRestart,name);

var noStatus=Decide();
Check(noStatus.CanCheck,"verified identity allows read-only status");
NoChanges(noStatus,"no status means no service mutations");
Check(noStatus.Heading=="Check the service first","plain-language next step");

var running=Decide(Observation());
Check(running.CanCheck,"status refresh remains available while running");
Check(!running.CanStart && running.CanStop && running.CanRestart,
    "running allows only stop or restart after review");
Check(running.Guidance.Contains("separate confirmation",StringComparison.Ordinal),
    "mutation requires approval");
var stopped=Decide(Observation(state:"stopped"));
Check(stopped.CanCheck && stopped.CanStart && !stopped.CanStop && !stopped.CanRestart,
    "stopped allows only start");
Check(stopped.Guidance.Contains("refresh Status",StringComparison.Ordinal),
    "must verify actual state again");
var failed=Decide(Observation(state:"unexpected"));
Check(failed.CanCheck,"unknown status may be queried again");
NoChanges(failed,"unknown service state blocks all mutation");
NoChanges(Decide(Observation(),auth:false),"unverified SSH blocks change");
Check(!Decide(auth:false).CanCheck,"unverified SSH blocks remote status");
NoChanges(Decide(Observation(),same:false),"changed pinned identity blocks change");
Check(!Decide(same:false).CanCheck,"changed SSH identity blocks remote status");
NoChanges(Decide(Observation(),busy:true),"busy state blocks changes");
Check(!Decide(busy:true).CanCheck,"busy state blocks duplicate status");
NoChanges(Decide(Observation("bnetserver")),"observation for another service ignored");
NoChanges(Decide(Observation(platform:"Windows")),"observation for another OS ignored");
NoChanges(Decide(Observation(system:true)),"observation for other sudo scope ignored");
Check(Decide(Observation(),service:"bnetserver").CanCheck,
    "alternate supported service can request status");
NoChanges(Decide(Observation(),service:"bnetserver"),
    "alternate service cannot reuse other status");
NoChanges(Decide(Observation(),service:"unknown"),
    "unknown service refused");
Check(!Decide(service:"unknown").CanCheck,"unknown service cannot request status");
Check(!Decide(platform:"Solaris").CanCheck,"unknown OS cannot query");
Check(!Decide(platform:"Windows",sudo:true).CanCheck,
    "sudo not offered on Windows");
var windows=Decide(Observation("bnetserver","Windows",false,"stopped"),
    service:"bnetserver",platform:"Windows");
Check(windows.CanStart && !windows.CanStop && !windows.CanRestart,
    "Windows stopped service may start after explicit approval");
var sudoLinux=Decide(Observation("worldserver","Linux",true,"running"),sudo:true);
Check(sudoLinux.CanStop && sudoLinux.CanRestart && !sudoLinux.CanStart,
    "separate Linux system scope status accepted only in its scope");

Check(!ServerServiceActionPolicy.Review(true,true,false,"worldserver","Linux",false,
    Observation() with { CheckedAtUtc=now.AddMinutes(-3) },now).CanStart,
    "service status expired after two minutes");
Check(!ServerServiceActionPolicy.Review(true,true,false,"worldserver","Linux",false,
    Observation() with { CheckedAtUtc=now.AddSeconds(1) },now).CanStop,
    "future observation refused");
Check(ServerServiceActionPolicy.Review(true,true,false,"worldserver","Linux",false,
    Observation() with { CheckedAtUtc=now.AddMinutes(-2) },now).CanStop,
    "exact two-minute observation remains valid");

// The Linux status command reports BOTH LoadState and ActiveState. A unit that
// isn't loaded cannot be used as evidence for safe start/stop.
string? Parse(string? output,string platform="Linux") =>
    ServerServiceActionPolicy.ReadServiceState(output,platform);
Check(Parse("LoadState=loaded\nActiveState=active")=="running",
    "Linux installed active service recognized");
Check(Parse("ActiveState=inactive\nLoadState=loaded")=="stopped",
    "Linux loaded inactive recognized regardless of field order");
Check(Parse("LoadState=loaded\r\nActiveState=failed\n")=="stopped",
    "Linux failed installed service recognized with CRLF");
Check(Parse("LoadState=not-found\nActiveState=inactive") is null,
    "missing Linux unit cannot be treated as installed");
Check(Parse("LoadState=masked\nActiveState=inactive") is null,
    "masked Linux unit cannot be started");
Check(Parse("LoadState=loaded\nActiveState=activating") is null,
    "transitional status blocked");
Check(Parse("LoadState=loaded\nActiveState=deactivating") is null,
    "pending shutdown blocked");
Check(Parse("LoadState=loaded\nActiveState=active\nExtra=bad") is null,
    "malformed output blocked");
Check(Parse("ActiveState=active") is null,
    "bare active state without loaded unit rejected");
Check(Parse("LoadState=loaded\nLoadState=loaded") is null,
    "duplicate load without active state rejected");
Check(Parse("LoadState=loaded\nActiveState=active\nActiveState=failed") is null,
    "ambiguous double state rejected");
Check(Parse("LoadState=loaded\nActiveState=active","Windows") is null,
    "systemd status not accepted as Windows PowerShell output");
Check(Parse("Running","Windows")=="running",
    "Windows Get-Service Running recognized");
Check(Parse("Stopped","Windows")=="stopped",
    "Windows Get-Service Stopped recognized");
Check(Parse("Starting","Windows") is null,
    "Windows transient state blocked");
Check(Parse("StopPending","Windows") is null,
    "Windows pending state blocked");
Check(Parse("running","Windows") is null,
    "Windows status parse is explicit, never substring guessing");
Check(Parse("Running\nStopped","Windows") is null,
    "multiple Windows states rejected");
Check(Parse("","Windows") is null,
    "empty output refused");
Check(Parse(null) is null,"null status refused");
Check(Parse("Running","Unknown") is null,
    "unknown platform can't supply service state");
var boundary=new ProvisionedServiceBoundary();
var known="SHA256:"+new string('A',43);
var other="SHA256:"+new string('B',43);
Check(boundary.Review(known,"Linux",running)==running,"legacy path unchanged before provisioning");
boundary.Begin(known);
var pending=boundary.Review(known,"Linux",running);
Check(!pending.CanCheck,"pending provisioning blocks legacy status");
NoChanges(pending,"pending provisioning blocks all legacy changes");
boundary.RecordReceipt(known,"wowrs_0000000000000000");
var provisioned=boundary.Review(known,"Linux",stopped);
Check(!provisioned.CanCheck&&provisioned.Guidance.Contains("wowrs_0000000000000000"),
    "receipt names instance but cannot authorize legacy service controls");
NoChanges(provisioned,"database receipt does not establish service readiness");
Check(boundary.Review(other,"Linux",running)==running,"unrelated pinned host unchanged");
Check(boundary.Review(known,"Windows",windows)==windows,"Windows legacy policy unchanged");
bool invalidReceipt=false;
try{boundary.RecordReceipt(other,"wowrs_0000000000000000");}
catch(InvalidOperationException){invalidReceipt=true;}
Check(invalidReceipt,"unbound receipt rejected");
boundary.Begin(known);
Check(!boundary.Review(known,"Linux",stopped).CanStart,"second uncertain attempt stays blocked");
var temp=Path.Combine(Path.GetTempPath(),"r235-local-policy-"+Guid.NewGuid().ToString("N"));
try
{
    var store=new ProvisionedServiceBoundary(temp);
    store.Begin(known);
    NoChanges(new ProvisionedServiceBoundary(temp).Review(known,"Linux",running),
        "pending record survives restart");
    store.RecordReceipt(known,"wowrs_0000000000000000");
    var afterRestart=new ProvisionedServiceBoundary(temp);
    var restored=afterRestart.Review(known,"Linux",stopped);
    Check(!restored.CanCheck&&restored.Guidance.Contains("wowrs_0000000000000000"),
        "receipt identity survives restart");
    NoChanges(restored,"persisted receipt cannot authorize service actions");
    Check(afterRestart.Review(other,"Linux",running)==running,"unrelated host unaffected");
    var marker=Directory.GetFiles(temp,"*.guard").Single();
    Check(!File.ReadAllText(marker).Contains(known),"record does not contain raw fingerprint");
    File.AppendAllText(marker,"partial-record");
    NoChanges(new ProvisionedServiceBoundary(temp).Review(known,"Linux",running),
        "malformed trailing record remains blocked");
    // A malformed history must not be rescued by a plausible-looking tail.
    const string first="wowrs_0000000000000000";
    const string second="wowrs_1111111111111111";
    void CheckJournal(string contents,string? expected,string name)
    {
        File.WriteAllText(marker,contents);
        var plan=new ProvisionedServiceBoundary(temp).Review(known,"Linux",running);
        Check(!plan.CanCheck&&!plan.CanStart&&!plan.CanStop&&!plan.CanRestart,
            name+": all legacy controls blocked");
        Check(expected is null
            ?!plan.Guidance.Contains("wowrs_",StringComparison.Ordinal)
                &&plan.Guidance.Contains("outcome needs review",StringComparison.Ordinal)
            :plan.Guidance.Contains(expected,StringComparison.Ordinal),
            name+": only justified instance identity displayed");
    }
    CheckJournal("pending\n"+first+"\n",first,"complete receipt");
    CheckJournal("pending\n"+first,null,"torn receipt lacking terminal newline");
    CheckJournal(first+"\n",null,"receipt without preceding intent");
    CheckJournal("invalid\npending\n"+first+"\n",null,"malformed historical entry");
    CheckJournal("pending\n\n"+first+"\n",null,"unexpected empty journal entry");
    CheckJournal("pending\npending\n"+first+"\n",null,"overlapping attempts");
    CheckJournal("pending\n"+first+"\n"+second+"\n",null,"duplicate completion");
    CheckJournal("pending\n"+first+"\npending\n",null,"latest attempt uncertain");
    CheckJournal("pending\n"+first+"\npending\n"+second+"\n",second,"sequential complete attempts");
    var recordedSnapshot=new ProvisionedServiceBoundary(temp).Inspect(known,"Linux");
    Check(recordedSnapshot.State==InstanceOwnershipState.Recorded&&recordedSnapshot.Instance==second,
        "readiness model restores latest complete receipt");
    var report=recordedSnapshot.Report(true);
    Check(report.Contains(second)&&report.Contains("current state not checked")
        &&report.Contains("Database migrations: not verified")
        &&report.Contains("instance-specific readiness not verified")
        &&report.Contains("backup target: not verified"),
        "receipt report distinguishes database import from service/player/backup readiness");
    Check(!report.Contains(known)&&!report.Contains(temp)&&!report.Contains(first),
        "diagnostic excludes raw pin, local path and superseded identity");
    Check(!recordedSnapshot.Report(false).Contains(second),
        "unverified connection cannot display receipt identity");
    Check(new ProvisionedServiceBoundary(temp).Inspect(other,"Linux").State==InstanceOwnershipState.None,
        "unrelated host does not inherit receipt");
    Check(new ProvisionedServiceBoundary(temp).Inspect(known,"Windows").State==InstanceOwnershipState.None,
        "Linux local record not represented as Windows evidence");
    File.WriteAllText(marker,"pending\n");
    var uncertainSnapshot=new ProvisionedServiceBoundary(temp).Inspect(known,"Linux");
    Check(uncertainSnapshot.State==InstanceOwnershipState.Uncertain&&uncertainSnapshot.Instance is null,
        "uncertain outcome represented independently");
    Check(uncertainSnapshot.Report(true).Contains("do not retry")
        &&!uncertainSnapshot.Report(true).Contains("wowrs_"),
        "uncertain report directs review, not retry or inferred identity");
    var invalid=Path.Combine(temp,"not-a-directory");
    File.WriteAllText(invalid,"fixture");
    var unavailable=new ProvisionedServiceBoundary(invalid);
    bool writeRefused=false;
    try{unavailable.Begin(other);}
    catch(InvalidOperationException){writeRefused=true;}
    Check(writeRefused,"unavailable storage refuses provisioning intent");
    NoChanges(unavailable.Review(other,"Linux",running),"write failure remains blocked");
    var unavailableSnapshot=unavailable.Inspect(other,"Linux");
    Check(unavailableSnapshot.State==InstanceOwnershipState.Unavailable
        &&unavailableSnapshot.Report(true).Contains("do not assume"),
        "storage error is explicit, never ready");
}
finally
{
    if(Directory.Exists(temp))Directory.Delete(temp,true);
}
Console.WriteLine($"R178_SERVER_SERVICE_POLICY_PASS checks={checks} synthetic=true network=false client_io=false");
