using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;

// Compile and invoke ONLY the actual original v0.3.3 release selection API.
// No old updater helper, download, application launch, settings or host contact.
if(args.Length!=4||Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
    return 2;
var candidate=Path.GetFullPath(args[0]);
var source=args[1];
var legacy=args[2];
var receipt=args[3];
const string legacyPin="6b44fa35c7c07570c1f3f6f7de143b90ff1b5877";
if(legacy!=legacyPin||LauncherConstants.AppVersion!="0.3.3-native-preview"
    ||!LauncherRuntimeChannel.AllowInPlaceUpdate) return 3;
using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(candidate,"RELEASE-METADATA-PREVIEW.json")));
var meta=doc.RootElement;
string Get(string k)=>meta.GetProperty(k).GetString()??"";
var tag=Get("release_tag");
var name=Get("asset_name");
if(Get("source_commit")!=source||tag!="v0.3.15-native-preview"
    ||name!="WoW-Retail-Singleplayer-Native-win-x64.exe"
    ||meta.GetProperty("publish_authorized").GetBoolean()
    ||meta.GetProperty("github_release_created").GetBoolean()
    ||meta.GetProperty("installed_on_owner").GetBoolean())return 4;
var exe=Path.Combine(candidate,name);
using var file=File.OpenRead(exe);
var digest=Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
var exact=Get("github_asset_digest")=="sha256:"+digest;
var url="https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"+tag+"/"+name;
var asset=new ReleaseAsset(name,file.Length,url,digest,ReleaseClient.ComponentOf(name),ReleaseClient.PlatformOf(name));
ProjectRelease Release(ReleaseAsset a)=>new(tag,"Synthetic published-release model",true,DateTimeOffset.UtcNow,"",new[]{a});
var selected=ReleaseClient.FindLatestNativeUpdate(new[]{Release(asset)},LauncherConstants.AppVersion);
var accepted=selected?.Release.Tag==tag&&selected.Asset.Sha256==digest&&selected.Asset.Url==url
    &&SelfUpdater.IsNewerNativePreview(tag,LauncherConstants.AppVersion);
var missing=ReleaseClient.FindLatestNativeUpdate(new[]{Release(asset with { Sha256=null })},LauncherConstants.AppVersion) is null;
var invalid=ReleaseClient.FindLatestNativeUpdate(new[]{Release(asset with { Sha256=new string('x',64) })},LauncherConstants.AppVersion) is null;
var same=ReleaseClient.FindLatestNativeUpdate(new[]{Release(asset)},"0.3.15-native-preview") is null;
var passed=exact&&accepted&&missing&&invalid&&same;
File.WriteAllText(receipt,JsonSerializer.Serialize(new{Passed=passed,SourceCommit=source,LegacyCommit=legacy,
    LegacyVersion=LauncherConstants.AppVersion,CandidateTag=tag,NativeSha256=digest,Bytes=file.Length,
    ActualLegacySelectorAccepted=accepted,ExactCandidateDigest=exact,MissingDigestRefused=missing,
    InvalidDigestRefused=invalid,SameVersionRefused=same,NetworkContacted=false,LegacyUpdaterExecuted=false,
    Published=false,Installed=false}));
return passed?0:5;
