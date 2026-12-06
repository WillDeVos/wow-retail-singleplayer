using System.Security.Cryptography;
using System.Text.Json;
using WoWRetailLauncher.Services;

var checks=0;
void Check(bool condition,string description)
{
    if(!condition) throw new InvalidOperationException("R180_SYNTHETIC_FAIL: "+description);
    checks++;
}
var policy=new LauncherPadPolicy();
Check(policy.Sample(0,0)==LauncherPadAction.None,"first polling baseline cannot activate");
Check(policy.Sample(LauncherPadPolicy.ButtonA,10)==LauncherPadAction.Activate,"A rising edge");
Check(policy.Sample(LauncherPadPolicy.ButtonA,20)==LauncherPadAction.None,"held A never repeats");
Check(policy.Sample(LauncherPadPolicy.ButtonA,500)==LauncherPadAction.None,"long-held A never repeats");
Check(policy.Sample(0,510)==LauncherPadAction.None,"release is not activation");
Check(policy.Sample(LauncherPadPolicy.ButtonA,520)==LauncherPadAction.Activate,"second A press is one action");
Check(policy.Sample(0,530)==LauncherPadAction.None,"release after second press");
Check(policy.Sample(LauncherPadPolicy.ButtonB|LauncherPadPolicy.ButtonA,540)
    ==LauncherPadAction.Back,"B wins over A on simultaneous press");
Check(policy.Sample(LauncherPadPolicy.ButtonB|LauncherPadPolicy.ButtonA,550)
    ==LauncherPadAction.None,"held B does not repeatedly return");
policy.Reset();
Check(policy.Sample(LauncherPadPolicy.ButtonB,600)==LauncherPadAction.None,
    "already-held B on reconnect cannot back");
Check(policy.Sample(0,610)==LauncherPadAction.None,"reconnect release harmless");
Check(policy.Sample(LauncherPadPolicy.ButtonB,620)==LauncherPadAction.Back,
    "fresh B after reconnect returns once");
policy.Reset();
Check(policy.Sample(LauncherPadPolicy.DpadDown,700)==LauncherPadAction.None,
    "connected with held Dpad does not instantly move");
Check(policy.Sample(LauncherPadPolicy.DpadDown,730)==LauncherPadAction.None,
    "held Dpad only repeats after initial guard interval");
Check(policy.Sample(LauncherPadPolicy.DpadDown,1041)==LauncherPadAction.Down,
    "held Dpad resumes at bounded repeat delay");
policy.Reset();
Check(policy.Sample(0,0)==LauncherPadAction.None,"fresh Dpad baseline");
Check(policy.Sample(LauncherPadPolicy.DpadDown,10)==LauncherPadAction.Down,"first Dpad down");
Check(policy.Sample(LauncherPadPolicy.DpadDown,100)==LauncherPadAction.None,
    "Dpad rate-limited before delay");
Check(policy.Sample(LauncherPadPolicy.DpadDown,351)==LauncherPadAction.Down,
    "Dpad repeats after initial delay");
Check(policy.Sample(LauncherPadPolicy.DpadDown,430)==LauncherPadAction.None,
    "repeated Dpad uses second delay");
Check(policy.Sample(LauncherPadPolicy.DpadDown,522)==LauncherPadAction.Down,
    "Dpad sustained repeat rate-limited");
Check(policy.Sample(0,550)==LauncherPadAction.None,"Dpad release clears repeat");
Check(policy.Sample(LauncherPadPolicy.DpadLeft,560)==LauncherPadAction.Left,"left separate");
Check(policy.Sample(LauncherPadPolicy.DpadRight,565)==LauncherPadAction.Right,"right separate");
Check(policy.Sample(LauncherPadPolicy.DpadUp,570)==LauncherPadAction.Up,"up separate");

var grid=new LauncherFocusTarget[]
{
    new(0,0,true), new(100,0,true), new(0,100,true), new(100,100,true),
    new(0,200,false), new(double.NaN,200,true)
};
int Next(int from,LauncherPadAction act)=>LauncherPadPolicy.ChooseNext(grid,from,act);
Check(Next(-1,LauncherPadAction.Down)==0,"missing focus starts at visible top-left");
Check(Next(0,LauncherPadAction.Right)==1,"right follows row");
Check(Next(0,LauncherPadAction.Down)==2,"down follows column");
Check(Next(3,LauncherPadAction.Left)==2,"left follows row");
Check(Next(3,LauncherPadAction.Up)==1,"up follows column");
Check(Next(2,LauncherPadAction.Down)==2,"edge retains current instead of disabled row");
Check(Next(3,LauncherPadAction.Right)==3,"edge right retains focus");
Check(LauncherPadPolicy.ChooseNext(new[]{new LauncherFocusTarget(0,0,false)},
    0,LauncherPadAction.Down)==-1,"no enabled targets fail safe");
Check(LauncherPadPolicy.ChooseNext(Array.Empty<LauncherFocusTarget>(),0,
    LauncherPadAction.Down)==-1,"empty view fail safe");

var testFolder=Path.Combine(Path.GetTempPath(),"r180-fixtures-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testFolder);
try
{
    var providerRoot=Path.Combine(testFolder,"Apollo","config");
    Directory.CreateDirectory(providerRoot);
    var file=Path.Combine(providerRoot,"apps.json");
    var launcher=@"C:\Program Files\WoW Retail Single-Player\WoW-Retail-Singleplayer.exe";
    void WriteApps(params object[] entries)
        =>File.WriteAllText(file,JsonSerializer.Serialize(new{apps=entries}));
    object Owned(string cmd)=>new {name=StreamingHostDiscovery.OwnedAppName,cmd};
    object Other()=>new{name="Not our game",cmd=@"C:\Games\Other.exe"};
    WriteApps(Other(),Owned("\""+launcher+"\""));
    var before=SHA256.HashData(File.ReadAllBytes(file));
    var current=StreamingHostDiscovery.ReadAppList("Apollo",file,launcher);
    var after=SHA256.HashData(File.ReadAllBytes(file));
    Check(before.SequenceEqual(after),"inspection does not mutate app list");
    Check(current.State=="Current" && current.ExactLauncherPath
        && current.OwnedEntries==1,"one precise owned entry identified");
    Check(!File.Exists(Path.Combine(providerRoot,"sunshine_state.json")),
        "does not read or create pairing credentials");
    WriteApps(Other());
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Missing",
        "unrelated apps do not count as ours");
    WriteApps(Owned(@"C:\Old\Launcher.exe"));
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Stale",
        "moved launcher flagged for review");
    WriteApps(Owned(launcher),Owned(launcher));
    var duplicates=StreamingHostDiscovery.ReadAppList("Apollo",file,launcher);
    Check(duplicates.State=="Duplicates" && duplicates.OwnedEntries==2,
        "duplicates detected but not modified");
    File.WriteAllText(file,"not json");
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Unavailable",
        "malformed JSON fails closed without leaking parser detail");
    File.WriteAllText(file,"{}");
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Unavailable",
        "missing apps array is not interpreted as empty");
    File.WriteAllText(file,new string('X',1024*1024+1));
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="Unavailable",
        "large configs not read into memory");
    File.Delete(file);
    Check(StreamingHostDiscovery.ReadAppList("Apollo",file,launcher).State=="NotFound",
        "missing default location never creates a provider config");
    Check(StreamingHostDiscovery.ReadAppList("Unknown",file,launcher).State=="Unavailable",
        "unknown provider rejected");
    var both=StreamingHostDiscovery.ScanDefaults(testFolder,launcher);
    Check(both.Count==2 && both[0].Provider=="Apollo" && both[1].Provider=="Sunshine"
        && both.All(x=>x.State=="NotFound"),"both known default locations inspected independently");
}
finally
{
    // Tests use only a newly created disposable random temp folder.
    Directory.Delete(testFolder,recursive:true);
}
Console.WriteLine("R180_NATIVE_NAVIGATION_STREAMING_TESTS_PASS checks="+checks+
    " synthetic_only=true provider_writes=false game_client_access=false");
