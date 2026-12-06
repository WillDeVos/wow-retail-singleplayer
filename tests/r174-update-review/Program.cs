// R174: first-party original .NET staging and recovery policies.
// All data are synthetic release records and disposable launcher-lookalike files.
using WoWRetailLauncher.Services;

var checks=0;
void Check(bool ok,string name)
{
    if(!ok) throw new InvalidOperationException("R174_UPDATE_REVIEW_FAIL: "+name);
    checks++;
}
const string rootUrl="https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/";
const string tag="v0.2.4-native-preview";
var hash=new string('a',64);
ReleaseAsset Asset(string name="wowrs-server-runtime-windows.zip",string? sha=null,
    string component="Server",string platform="Windows",long bytes=100,string? url=null)
    =>new(name,bytes,url??rootUrl+tag+"/"+name,sha??hash,component,platform);
ProjectRelease Release(ReleaseAsset asset,bool preview=true,string? releaseTag=null)
    =>new(releaseTag??tag,"Synthetic",preview,DateTimeOffset.UtcNow,
        "https://github.com/WillDeVos/wow-retail-singleplayer/releases",
        new[]{asset});
ReleaseStageReview Review(ProjectRelease? rel,ReleaseAsset? asset,
    string? platform="Windows",bool fresh=true) =>
    ReleaseStagePolicy.Inspect(rel,asset,platform,fresh);

var server=Asset();
var release=Release(server);
var ok=Review(release,server);
Check(ok.CanStage,"valid metadata allows private download staging");
Check(ok.Heading=="Ready to download and verify","clear readiness label");
Check(ok.Explanation.Contains("NOT yet verified",StringComparison.Ordinal),
    "published checksum presence is not accepted as downloaded-byte proof");
Check(ok.NextAction.Contains("Back up files and databases separately",StringComparison.Ordinal),
    "separate server backup and database expectations");
Check(ok.Explanation.Contains("Preview release",StringComparison.Ordinal),
    "preview release visibly cautioned");
Check(!Review(release,server,fresh:false).CanStage,"stale metadata blocks action");
Check(!Review(null,server).CanStage,"missing release blocks action");
Check(!Review(release,null).CanStage,"missing selection blocks action");
Check(!Review(release,Asset()).CanStage,"asset not in selected release blocked");
Check(!Review(release,server,platform:"Linux").CanStage,
    "platform mismatch blocked");
Check(Review(release,server,platform:"All").CanStage,
    "explicit All allows a correctly attributed asset");
Check(!Review(release,server,platform:"NoSuchPlatform").CanStage,
    "unknown platform blocks action");
var badHash=Asset(sha:"f");
Check(!Review(Release(badHash),badHash).CanStage,"unverified SHA-256 blocked");
var zero=Asset(bytes:0);
Check(!Review(Release(zero),zero).CanStage,"missing release size blocked");
var evilHost=Asset(url:"https://github.invalid/WillDeVos/release.zip");
Check(!Review(Release(evilHost),evilHost).CanStage,"untrusted host refused");
var evilHttp=Asset(url:"http://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"+tag+"/bad.zip");
Check(!Review(Release(evilHttp),evilHttp).CanStage,"insecure HTTP refused");
var otherRepo=Asset(url:"https://github.com/OtherOwner/other-repo/releases/download/"+tag+"/bad.zip");
Check(!Review(Release(otherRepo),otherRepo).CanStage,"different repository refused");
var otherTag=Asset(url:rootUrl+"v0.2.1-native-preview/x.zip");
Check(!Review(Release(otherTag),otherTag).CanStage,"asset URL from other tag blocked");
var badName=Asset(name:"../../fake.exe");
Check(!Review(Release(badName),badName).CanStage,"unsafe filename rejected");
var badTagRelease=Release(server,releaseTag:"../unsafe");
Check(!Review(badTagRelease,server).CanStage,"unsafe release tag rejected");
var checksum=Asset(component:"Checksums");
Check(!Review(Release(checksum),checksum).CanStage,"checksum-only package blocked");
var unknown=Asset(component:"Other");
Check(!Review(Release(unknown),unknown).CanStage,"unknown component blocked");
var launcher=Asset(name:"WoW-Retail-Singleplayer-Native-win-x64.exe",
    component:"Launcher");
Check(Review(Release(launcher),launcher).NextAction.Contains(
    "separate step",StringComparison.Ordinal),"launcher update not conflated with staging");
var addons=Asset(name:"wowrs-addons-windows.zip",component:"Addons");
Check(Review(Release(addons),addons).NextAction.Contains(
    "no automatic addon installation",StringComparison.Ordinal),
    "addon install not claimed");
var stable=Release(server,preview:false);
Check(Review(stable,server).CanStage,"stable package reviewed");
Check(!Review(stable,server).Explanation.Contains("Preview release",
    StringComparison.Ordinal),"stable not mislabeled preview");

var temp=Path.Combine(Path.GetTempPath(),"wowrs-r174-synthetic-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
try
{
    var current=Path.Combine(temp,"WoW-Retail-Singleplayer.exe");
    File.WriteAllBytes(current,"FAKE-BINARY-NOT-EXECUTABLE"u8.ToArray());
    var none=LauncherRollbackInspector.Inspect(current);
    Check(none.CandidateCount==0 && !none.AutomaticRollbackReady,
        "no previous copies means no automatic recovery");
    Check(none.Explanation.Contains("No previous launcher",StringComparison.Ordinal),
        "clear no-backup state");
    var previous=current+".previous-20261201072015.exe";
    File.WriteAllBytes(previous,"FAKE-OLD-ONE"u8.ToArray());
    var latest=current+".previous-20261205082000.exe";
    File.WriteAllBytes(latest,"FAKE-OLD-TWO"u8.ToArray());
    File.WriteAllBytes(current+".previous-INVALID.exe","FAKE"u8.ToArray());
    File.WriteAllBytes(current+".previous-20261206000000.exe",Array.Empty<byte>());
    var found=LauncherRollbackInspector.Inspect(current);
    Check(found.CandidateCount==2,"only nonempty matching previous EXEs counted");
    Check(found.LatestFileName==Path.GetFileName(latest),
        "latest timestamped prior EXE selected for preview");
    Check(!found.AutomaticRollbackReady,"presence never implies safe automatic rollback");
    Check(found.Explanation.Contains("NOT been SHA-256 verified",StringComparison.Ordinal),
        "backup file presence clearly distinguished from digest verification");
    Check(!LauncherRollbackInspector.Inspect("relative.exe").AutomaticRollbackReady,
        "relative executable refused");
    Check(LauncherRollbackInspector.Inspect(Path.Combine(temp,"missing.exe")).CandidateCount==0,
        "missing installed launcher refused");
    Check(File.Exists(current)&&File.Exists(latest)&&File.Exists(previous),
        "recovery inspection does not write or delete any files");
}
finally {Directory.Delete(temp,true);}
Console.WriteLine($"R174_UPDATE_REVIEW_PASS checks={checks} synthetic_only=true network=false client_io=false");
