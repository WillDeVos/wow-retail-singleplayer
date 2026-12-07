using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>Genuine R208 0.3.13 -> R209 0.3.14 source-built Windows WPF
/// executables through the ORIGINAL SelfUpdater.ApplyCore, in ONE disposable
/// Windows Actions sandbox. No owner app, servers, clients or providers opened.</summary>
public static class LauncherR209RealInPlaceUpgradeProbe
{
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool RealPreviousStandardExe,bool RealNewStandardExe,
        bool SyntheticPublishedReleaseContractSelected,
        bool MissingAndInvalidDigestRefused,bool SizeAndStreamingBoundsRefused,bool SameInstalledPath,
        bool ExactNewExeDigest,bool PreviousExeBackupPreserved,
        bool RealNewExeRelaunched,bool CorruptDigestRefused,
        bool InterruptedUpdateRolledBack,bool OutsideSandboxRejected,
        bool ApolloFixtureBytesUntouched,bool SunshineFixtureBytesUntouched,
        bool BothProviderPathsStillCurrent,bool NoLiveOwnerActions,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
        int ApplyCode,int CorruptCode,int InterruptedCode,int EscapeCode);

    public static Report Run(string previousExe)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           ||LauncherRuntimeChannel.IsRp6PortableQa
           ||!LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException("R209 requires hosted original standard WPF.");
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP")
            ??throw new InvalidOperationException("No Windows runner sandbox.");
        var self=Environment.ProcessPath
            ??throw new InvalidOperationException("Missing current original WPF executable.");
        var prefix=Path.GetFullPath(temp).TrimEnd(Path.DirectorySeparatorChar)
            +Path.DirectorySeparatorChar;
        var old=Path.GetFullPath(previousExe);
        if(!old.Equals(Path.Combine(temp,"r209-prior-binary",
              "WoW-Retail-Singleplayer.exe"),StringComparison.OrdinalIgnoreCase)
           ||!File.Exists(old)
           ||!Path.GetFullPath(self).StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Previous/current executable not source-bounded.");
        var oldVersion=FileVersionInfo.GetVersionInfo(old).ProductVersion??"";
        var newVersion=FileVersionInfo.GetVersionInfo(self).ProductVersion??"";
        var versions=oldVersion.StartsWith("0.3.13",StringComparison.Ordinal)
            &&newVersion.StartsWith("0.3.14",StringComparison.Ordinal);
        var sandbox=Path.Combine(temp,"r209-disposable-updater");
        if(File.Exists(sandbox)||Directory.Exists(sandbox))
            throw new IOException("R209 sandbox already exists; refuse overwrite.");
        var packages=Path.Combine(sandbox,"packages");
        var installed=Path.Combine(sandbox,"installed");
        var fault=Path.Combine(sandbox,"fault");
        Directory.CreateDirectory(packages);
        Directory.CreateDirectory(installed);
        Directory.CreateDirectory(fault);
        try
        {
            const string assetName="WoW-Retail-Singleplayer-Native-win-x64.exe";
            const string tag="v0.3.14-native-preview";
            var dest=Path.Combine(installed,assetName);
            var asset=Path.Combine(packages,assetName);
            File.Copy(old,dest);
            File.Copy(self,asset);
            var oldHash=Hash(old);
            var newHash=Hash(asset);
            // The very same typed release model and selection method used
            // by the installed original native WPF update button. This fixture
            // does NOT publish or spoof a real GitHub release.
            var releaseAsset=new ReleaseAsset(assetName,new FileInfo(asset).Length,
                "https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"
                    +tag+"/"+assetName,newHash,"Launcher","Windows");
            var release=new ProjectRelease(tag,"Synthetic published-release model",
                true,DateTimeOffset.UtcNow,"",new[]{releaseAsset});
            var selected=ReleaseClient.FindLatestNativeUpdate(
                new[]{release},"0.3.13-native-preview");
            var selectedRight=selected?.Release.Tag==tag
                &&selected.Asset.Sha256==newHash
                &&ReleaseClient.FindLatestNativeUpdate(
                    new[]{release},"0.3.14-native-preview") is null
                &&SelfUpdater.IsNewerNativePreview(tag,"0.3.13-native-preview");
            var missing=new ReleaseAsset(assetName,releaseAsset.Size,
                releaseAsset.Url,null,"Launcher","Windows");
            var malformed=new ReleaseAsset(assetName,releaseAsset.Size,
                releaseAsset.Url,new string('X',64),"Launcher","Windows");
            var badLocation=new ReleaseAsset(assetName,releaseAsset.Size,
                "https://attacker.example/"+assetName,newHash,"Launcher","Windows");
            var impossibleSize=new ReleaseAsset(assetName,0,
                releaseAsset.Url,newHash,"Launcher","Windows");
            var absentRejected=ReleaseClient.FindLatestNativeUpdate(
                new[]{new ProjectRelease(tag,"Missing hash",true,
                    DateTimeOffset.UtcNow,"",new[]{missing})},
                "0.3.13-native-preview") is null
                &&ReleaseClient.FindLatestNativeUpdate(
                    new[]{new ProjectRelease(tag,"Invalid hash",true,
                        DateTimeOffset.UtcNow,"",new[]{malformed})},
                    "0.3.13-native-preview") is null
                &&ReleaseClient.FindLatestNativeUpdate(
                    new[]{new ProjectRelease(tag,"Untrusted URL",true,
                        DateTimeOffset.UtcNow,"",new[]{badLocation})},
                    "0.3.13-native-preview") is null
                &&ReleaseClient.FindLatestNativeUpdate(
                    new[]{new ProjectRelease(tag,"Impossible file size",true,
                        DateTimeOffset.UtcNow,"",new[]{impossibleSize})},
                    "0.3.13-native-preview") is null;
            // Exercise the real compiled update selection and overflow-safe
            // streaming rule: a hostile release cannot allocate unbounded disk.
            var oversized=new ReleaseAsset(assetName,
                ReleaseClient.MaxNativeLauncherAssetBytes+1,
                releaseAsset.Url,newHash,"Launcher","Windows");
            var sizesRefused=ReleaseClient.FindLatestNativeUpdate(
                    new[]{new ProjectRelease(tag,"Too large",true,
                        DateTimeOffset.UtcNow,"",new[]{oversized})},
                    "0.3.13-native-preview") is null
                &&ReleaseClient.FitsDeclaredDownloadSize(10,4,14)
                &&!ReleaseClient.FitsDeclaredDownloadSize(10,5,14)
                &&!ReleaseClient.FitsDeclaredDownloadSize(long.MaxValue-1,4,long.MaxValue)
                &&!ReleaseClient.FitsDeclaredDownloadSize(-1,1,14)
                &&!ReleaseClient.FitsDeclaredDownloadSize(0,1,0);
            // Purely synthetic Apollo/Sunshine apps.json: unchanged EXE path
            // makes existing entries remain exact without re-registration.
            var appList=JsonSerializer.Serialize(new
            {
                apps=new[]{new {name=StreamingHostDiscovery.OwnedAppName,
                    cmd=dest,uuid="00000000-0000-4000-8000-000000000209"}}
            });
            var apollo=Path.Combine(sandbox,"apollo-apps.json");
            var sunshine=Path.Combine(sandbox,"sunshine-apps.json");
            File.WriteAllText(apollo,appList);
            File.WriteAllText(sunshine,appList);
            var apolloBytes=File.ReadAllBytes(apollo);
            var sunshineBytes=File.ReadAllBytes(sunshine);
            var apolloBefore=StreamingHostDiscovery.ReadAppList(
                "Apollo",apollo,dest);
            var sunshineBefore=StreamingHostDiscovery.ReadAppList(
                "Sunshine",sunshine,dest);
            var ack=Path.Combine(sandbox,"r209-relaunch-receipt.txt");
            var parameters=new[]{"--apply-native-update","2147483000",
                dest,asset,newHash};
            var updated=SelfUpdater.ApplyDisposableForQa(
                parameters,packages,sandbox,relaunchAck:ack);
            var backups=Directory.GetFiles(installed,
                assetName+".previous-*.exe");
            var newOk=updated==0 &&Hash(dest)==newHash;
            var oldKept=backups.Length==1 &&Hash(backups[0])==oldHash;
            var acknowledged=File.Exists(ack)
                &&File.ReadAllText(ack)=="R209_ORIGINAL_STANDARD_0.3.14_RELAUNCH_OK";
            var pathKept=Path.GetFullPath(dest).Equals(
                Path.Combine(installed,assetName),StringComparison.OrdinalIgnoreCase);
            var apolloAfter=StreamingHostDiscovery.ReadAppList(
                "Apollo",apollo,dest);
            var sunshineAfter=StreamingHostDiscovery.ReadAppList(
                "Sunshine",sunshine,dest);
            var apolloUnmodified=File.ReadAllBytes(apollo).SequenceEqual(apolloBytes);
            var sunshineUnmodified=File.ReadAllBytes(sunshine).SequenceEqual(sunshineBytes);
            var bothCurrent=apolloBefore.State=="Current"
                &&sunshineBefore.State=="Current"
                &&apolloAfter.State=="Current"
                &&sunshineAfter.State=="Current"
                &&StreamingRegistration.ReviewJson(appList,dest).Decision
                    =="AlreadyCurrent";
            // Corrupt digest must leave the genuine old executable unchanged.
            var target=Path.Combine(fault,assetName);
            File.Copy(old,target);
            var corrupt=SelfUpdater.ApplyDisposableForQa(
                new[]{"--apply-native-update","2147483000",
                    target,asset,new string('a',64)},packages,sandbox);
            var corruptRefused=corrupt==6 &&Hash(target)==oldHash;
            var interrupted=SelfUpdater.ApplyDisposableForQa(
                new[]{"--apply-native-update","2147483000",
                    target,asset,newHash},packages,sandbox,failAfterCopy:true);
            var rolled=interrupted==7 &&Hash(target)==oldHash
                &&Directory.GetFiles(fault,"*.previous-*.exe").Length==0;
            var forbidden=Path.Combine(temp,"r209-forbidden-exe.exe");
            var escaped=SelfUpdater.ApplyDisposableForQa(
                new[]{"--apply-native-update","2147483000",
                    forbidden,asset,newHash},packages,sandbox);
            var escapeRefused=escaped==9 &&!File.Exists(forbidden);
            var all=versions&&selectedRight&&absentRejected&&sizesRefused&&pathKept
                &&newOk&&oldKept&&acknowledged&&corruptRefused&&rolled
                &&escapeRefused&&apolloUnmodified&&sunshineUnmodified&&bothCurrent;
            return new(all,true,oldVersion.StartsWith("0.3.13"),
                newVersion.StartsWith("0.3.14"),selectedRight,
                absentRejected,sizesRefused,pathKept,newOk,oldKept,acknowledged,
                corruptRefused,rolled,escapeRefused,apolloUnmodified,
                sunshineUnmodified,bothCurrent,true,false,false,
                updated,corrupt,interrupted,escaped);
        }
        finally { Directory.Delete(sandbox,recursive:true); }
    }

    private static string Hash(string filename)
    {
        using var stream=File.OpenRead(filename);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
