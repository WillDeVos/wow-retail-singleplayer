using WoWRetailLauncher.Services;

// Synthetic *strings* only; no file, SSH, DB, process, game or network access.
// Compile and test the original production C# staging decision policy.
var count=0;
void Check(bool ok,string name)
{
    if(!ok) throw new InvalidOperationException("R177_STAGE_POLICY_FAIL: "+name);
    count++;
}
const string tag="r177-synthetic";
const string name="synthetic-server-linux.zip";
var root=Path.Combine(Path.GetTempPath(),"wowrs-r177-fixtures","packages");
var full=Path.Combine(root,tag,name);
ReleaseAsset Asset(string component="Server",string platform="Linux",
    string? sha=null,string assetName=name)
    =>new(assetName,1234,
        "https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"
          +tag+"/"+assetName,sha??new string('a',64),component,platform);
ServerStageDecision Plan(ReleaseAsset? asset=null,string? downloaded=null,
    string? release=tag,string? packageRoot=null,string platform="Linux",
    string folder="r177-private",bool verified=true,
    bool authenticated=true,bool sameIdentity=true)
    =>ServerStagePolicy.Review(asset??Asset(),downloaded??full,release,
        packageRoot??root,platform,folder,verified,authenticated,sameIdentity);

var good=Plan();
Check(good.CanStage,"verified native Linux server package can be staged");
Check(good.Heading=="Ready for private server staging","clear player status");
Check(good.Explanation.Contains("SFTP transfer will recheck SHA-256",StringComparison.Ordinal),
    "real transfer rehash must not be confused with policy");
Check(good.NextAction.Contains("NOT a server installation",StringComparison.Ordinal),
    "stage never advertised as installing");
Check(!Plan(verified:false).CanStage,"not-verified downloaded bytes rejected");
Check(!ServerStagePolicy.Review(null,full,tag,root,"Linux","r177-private",true,true,true).CanStage,
    "no selected package rejected");
Check(!ServerStagePolicy.Review(Asset(),null,tag,root,"Linux","r177-private",true,true,true).CanStage,
    "missing local download path rejected");
Check(!Plan(authenticated:false).CanStage,"no authenticated session rejected");
Check(!Plan(sameIdentity:false).CanStage,"changed SSH host/pin rejected");
Check(!Plan(platform:"Windows").CanStage,"wrong server OS rejected");
Check(!Plan(asset:Asset(platform:"Windows")).CanStage,"Windows asset cannot stage to Linux");
Check(Plan(asset:Asset(platform:"Universal")).CanStage,"universal asset allowed");
Check(Plan(asset:Asset(component:"Configuration")).CanStage,"configuration allowed");
Check(Plan(asset:Asset(component:"Database")).CanStage,"database package allowed (no DB install)");
Check(Plan(asset:Asset(component:"Extractors")).CanStage,"extractors package allowed");
Check(!Plan(asset:Asset(component:"Launcher")).CanStage,"launcher executable remote stage blocked");
Check(!Plan(asset:Asset(component:"Addons")).CanStage,"addons not remote server binary");
Check(!Plan(asset:Asset(component:"Other")).CanStage,"unclassified archive rejected");
Check(!Plan(asset:Asset(component:"Checksums")).CanStage,"checksums file cannot stage");
Check(!Plan(asset:Asset(sha:"BAD")).CanStage,"invalid hash rejected");
Check(!Plan(asset:Asset(assetName:"../escape.zip")).CanStage,"filename traversal rejected");
Check(!Plan(asset:Asset(assetName:"a..zip")).CanStage,"ambiguous dotdot filename rejected");
Check(!Plan(release:"../escape").CanStage,"unsafe release rejected");
Check(!Plan(release:"other").CanStage,"cross-release downloaded path rejected");
Check(!Plan(downloaded:Path.Combine(root,"other",name)).CanStage,"different staged release rejected");
Check(!Plan(downloaded:Path.Combine(root,tag,"other.zip")).CanStage,"filename mismatch rejected");
Check(!Plan(downloaded:Path.Combine(root,tag,name+".part")).CanStage,"partial download cannot stage");
Check(!Plan(downloaded:"relative-file.zip").CanStage,"relative path rejected");
Check(!Plan(packageRoot:"relative-packages").CanStage,"relative trusted root rejected");
Check(!Plan(downloaded:Path.Combine(root,tag,name)+"-other").CanStage,"prefix path spoof rejected");
Check(!Plan(folder:"").CanStage,"empty staging folder rejected");
Check(!Plan(folder:".").CanStage,"current-folder stage rejected");
Check(!Plan(folder:"..").CanStage,"parent-folder stage rejected");
Check(!Plan(folder:"foo/bar").CanStage,"nested remote folder rejected");
Check(!Plan(folder:"foo\\bar").CanStage,"remote Windows traversal rejected");
Check(!Plan(folder:"foo..bar").CanStage,"ambiguous remote folder rejected");
Check(!Plan(folder:new string('a',121)).CanStage,"oversized remote folder rejected");
Check(!Plan(platform:"NoSuchOS").CanStage,"unknown platform rejected");
Check(Plan(folder:"new-dedicated-staging").CanStage,
    "valid private stage folder accepted when identity unchanged");
Console.WriteLine($"R177_SERVER_STAGE_PASS checks={count} synthetic_only=true network=false client_io=false");
