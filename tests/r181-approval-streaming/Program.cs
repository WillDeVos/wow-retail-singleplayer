using System.Security.Cryptography;
using System.Text.Json;
using WoWRetailLauncher.Services;
var count=0;
void Check(bool ok,string detail)
{
    if(!ok)throw new InvalidOperationException("R181_SYNTHETIC_FAILED: "+detail);
    count++;
}
LauncherApprovalStep Step(bool yes,LauncherPadAction action)
    =>LauncherApprovalPolicy.Apply(yes,action);
Check(Step(false,LauncherPadAction.None).Outcome==LauncherApprovalOutcome.None,
    "no polling action cannot approve");
Check(Step(false,LauncherPadAction.Activate).Outcome==LauncherApprovalOutcome.Refuse,
    "A on default No refuses");
Check(Step(true,LauncherPadAction.Back).Outcome==LauncherApprovalOutcome.Refuse,
    "B on selected Yes refuses");
Check(Step(false,LauncherPadAction.Back).Outcome==LauncherApprovalOutcome.Refuse,
    "B on No refuses");
Check(!Step(true,LauncherPadAction.Left).YesSelected,"left returns to No");
Check(!Step(true,LauncherPadAction.Up).YesSelected,"up returns to No");
Check(Step(false,LauncherPadAction.Right).YesSelected,"right selects Yes");
Check(Step(false,LauncherPadAction.Down).YesSelected,"down selects Yes");
Check(Step(true,LauncherPadAction.Activate).Outcome==LauncherApprovalOutcome.Approve,
    "Yes requires A on explicitly selected Yes");
Check(Step(true,LauncherPadAction.None).Outcome==LauncherApprovalOutcome.None,
    "holding focus alone cannot approve");

var pad=new LauncherPadPolicy();
Check(pad.Sample(LauncherPadPolicy.ButtonA,0)==LauncherPadAction.None,
    "held A on dialog appearance ignored");
Check(pad.Sample(0,10)==LauncherPadAction.None,"release ignored");
Check(pad.Sample(LauncherPadPolicy.ButtonA,20)==LauncherPadAction.Activate,
    "deliberate new A press activates once");
Check(pad.Sample(LauncherPadPolicy.ButtonA,50)==LauncherPadAction.None,
    "held A never repeats");
Check(pad.Sample(LauncherPadPolicy.ButtonA|LauncherPadPolicy.ButtonB,60)
    ==LauncherPadAction.Back,"B wins and cannot approve both buttons");
pad.Reset();
Check(pad.Sample(LauncherPadPolicy.ButtonB,70)==LauncherPadAction.None,
    "held B on dialog reconnect ignored");

var root=Path.Combine(Path.GetTempPath(),"r181-synthetic-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var providerDir=Path.Combine(root,"Apollo","config");
    Directory.CreateDirectory(providerDir);
    var file=Path.Combine(providerDir,"apps.json");
    var launcher=@"C:\Program Files\WoW Retail Single-Player\WoW-Retail-Singleplayer.exe";
    object Cmd(string c)=>new {name=StreamingHostDiscovery.OwnedAppName,cmd=c};
    object Other()=>new{name="Untouched other game",cmd=@"C:\Other\game.exe"};
    void Apps(params object[] entries)
        =>File.WriteAllText(file,JsonSerializer.Serialize(new{apps=entries}));
    void NoWrite(Action action,string desc)
    {
        var before=SHA256.HashData(File.ReadAllBytes(file));
        action();
        var after=SHA256.HashData(File.ReadAllBytes(file));
        Check(before.SequenceEqual(after),desc);
    }
    Apps(Other(),Cmd("\""+launcher+"\""));
    NoWrite(()=>Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Current",
        "quoted exact executable command recognized"),"quoted config remains unchanged");
    Apps(Cmd(launcher+" --unsafe"));
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Stale",
        "commands with arguments never considered exact");
    Apps(new {name=StreamingHostDiscovery.OwnedAppName,detached=new[]{launcher}});
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Current",
        "single detached exact executable recognized");
    Apps(new{name=StreamingHostDiscovery.OwnedAppName,cmd=launcher,detached=new[]{launcher}});
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Stale",
        "ambiguous cmd plus detached is not Current");
    Apps(new{name=StreamingHostDiscovery.OwnedAppName,detached=new[]{launcher,"extra.exe"}});
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Stale",
        "multiple detached programs cannot claim precise command");
    Apps(Other());
    NoWrite(()=>Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Missing",
        "unrelated app ignored"),"missing read does not modify other game");
    Apps(Cmd(launcher),Cmd(launcher));
    var duplicates=StreamingHostDiscovery.ReadAppList("Apollo",file,launcher);
    Check(duplicates.State=="Duplicates"&&duplicates.OwnedEntries==2,
        "multiple candidate launcher names flagged for review");
    Check(StreamingHostDiscovery.ScanSelected("Apollo",file,launcher).State=="Duplicates",
        "explicit selected Apollo config is read-only");
    Check(StreamingHostDiscovery.ScanSelected("Sunshine",file,launcher).State=="Duplicates",
        "explicit selected Sunshine list can be inspected without affecting Apollo");
    Check(StreamingHostDiscovery.ScanSelected("Unknown",file,launcher).State=="Unavailable",
        "unknown selected provider fails closed");
    Check(StreamingHostDiscovery.ScanSelected("Apollo",Path.Combine(root,"other.json"),launcher)
        .State=="Unavailable","wrong config filename rejected");
    Check(StreamingHostDiscovery.ScanSelected("Apollo","apps.json",launcher)
        .State=="Unavailable","relative config path rejected");
    Check(StreamingHostDiscovery.ScanSelected("Apollo","",launcher)
        .State=="Unavailable","empty file selection rejected");
    File.WriteAllText(file,"not json");
    Check(StreamingHostDiscovery.ScanSelected("Apollo",file,launcher).State=="Unavailable",
        "malformed JSON fails safely");
    File.WriteAllText(file,"{}");
    Check(StreamingHostDiscovery.ScanSelected("Apollo",file,launcher).State=="Unavailable",
        "missing app array cannot be read as no entries");
    File.WriteAllText(file,new string('X',1024*1024+1));
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Unavailable",
        "oversized provider list cannot be loaded");
    File.Delete(file);
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="NotFound",
        "missing config is not created");
    var scan=StreamingHostDiscovery.ScanDefaults(root,launcher);
    Check(scan.Count==2 && scan[0].Provider=="Apollo" && scan[1].Provider=="Sunshine"
        && scan.All(x=>x.State=="NotFound"),"provider defaults separated");
}
finally {Directory.Delete(root,true);}
Console.WriteLine("R181_NATIVE_TESTS_PASS checks="+count+
    " synthetic_only=true provider_writes=false client_io=false auth_reverse_engineering=false");
