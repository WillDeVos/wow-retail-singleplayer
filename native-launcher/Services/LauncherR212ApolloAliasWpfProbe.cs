using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Real original WPF, original read-only provider discovery and
/// original registration preflight on disposable Windows Actions apps.json.
/// Synthetic data only: never calls ApplyForCurrentProcess, UAC, network,
/// Apollo/Sunshine service restart, update install, SSH, or SOAP.</summary>
public static class LauncherR212ApolloAliasWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool ApolloAliasDetected,bool SunshineAliasDetected,
        bool NamedAndAliasAmbiguous,bool OnlyUnrelatedEntryPermitsReview,
        bool NamedCurrentIdentified,bool QuotedCommandFlagsRejected,
        bool ReadOnlyBytesPreserved,bool ConflictButtonDisabled,
        bool CustomPathWriteDisabled,bool ConcurrentUacReenablePrevented,
        bool StandardMissingCanReviewRegistration,bool ExactWpfUiGuidance,
        bool ControllerFocusAndTouchTarget,bool CachedUpdateSizeGate,
        bool NoServerOrPlayerAction);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool ProviderConfigurationModified,bool LiveProviderContacted,
        bool OwnerLauncherUpdated,bool PhysicalRp6Accepted,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           ||string.IsNullOrWhiteSpace(temp)
           ||LauncherRuntimeChannel.IsRp6PortableQa
           ||!LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException("R212 requires hosted original WPF.");
        var baseDir=Path.Combine(temp,"r212-apollo-alias-disposable");
        if(Directory.Exists(baseDir)||File.Exists(baseDir))
            throw new IOException("R212 fixture already exists; refuse overwrite.");
        Directory.CreateDirectory(baseDir);
        var scenarios=new List<Scenario>();
        try
        {
            foreach(var dpi in new[]{100,125,150})
            {
                var launcher=Path.Combine(baseDir,"original-installed-launcher.exe");
                var aliasJson=JsonSerializer.Serialize(new {
                    apps=new [] {new {name="My previous RP6 game tile",
                        cmd="\""+launcher+"\"",uuid="00000000-0000-4000-8000-000000000212"}}
                });
                var namedJson=JsonSerializer.Serialize(new {
                    apps=new [] {new {name=StreamingHostDiscovery.OwnedAppName,
                        cmd=launcher,uuid="00000000-0000-4000-8000-000000000212"}}
                });
                var dualJson=JsonSerializer.Serialize(new {
                    apps=new [] {
                        new {name=StreamingHostDiscovery.OwnedAppName,cmd=launcher},
                        new {name="Alternate owner app title",cmd=launcher}
                    }
                });
                var unrelatedJson=JsonSerializer.Serialize(new {
                    apps=new [] {new {name="Different game",cmd=@"C:\Games\Other.exe"}}
                });
                var flagsJson=JsonSerializer.Serialize(new {
                    apps=new [] {new {name="Different game",cmd=launcher+" --unsafe-arguments"}}
                });
                var root=Path.Combine(baseDir,"dpi-"+dpi);
                Directory.CreateDirectory(root);
                StreamingHostDiscovery.Snapshot Read(string provider,string kind,string json)
                {
                    var path=Path.Combine(root,provider+"-"+kind+"-apps.json");
                    File.WriteAllText(path,json);
                    var before=File.ReadAllBytes(path);
                    var scan=StreamingHostDiscovery.ReadAppList(provider,path,launcher);
                    if(!File.ReadAllBytes(path).SequenceEqual(before))
                        throw new IOException("Provider fixture changed during read-only discovery.");
                    return scan;
                }
                var apollo=Read("Apollo","alternate",aliasJson);
                var sunshine=Read("Sunshine","alternate",aliasJson);
                var dual=Read("Apollo","dual",dualJson);
                var unrelated=Read("Apollo","unrelated",unrelatedJson);
                var named=Read("Apollo","named",namedJson);
                var flagged=Read("Apollo","flags",flagsJson);
                var a=apollo.State=="PathConflict" &&apollo.OwnedEntries==0
                    &&StreamingRegistration.ReviewJson(aliasJson,launcher).Decision=="Ambiguous"
                    &&StreamingEntryReadiness.Review(apollo).Decision=="Ambiguous"
                    &&!StreamingEntryReadiness.Review(apollo).CanWriteProviderConfiguration;
                var s=sunshine.State=="PathConflict"
                    &&StreamingRegistration.ReviewJson(aliasJson,launcher).Decision=="Ambiguous";
                var d=dual.State=="PathConflict" &&dual.OwnedEntries==1
                    &&StreamingRegistration.ReviewJson(dualJson,launcher).Decision=="Ambiguous";
                var u=unrelated.State=="Missing"
                    &&StreamingRegistration.ReviewJson(unrelatedJson,launcher).Decision=="Missing";
                var n=named.State=="Current" &&named.ExactLauncherPath
                    &&StreamingRegistration.ReviewJson(namedJson,launcher).Decision=="AlreadyCurrent";
                var f=flagged.State=="Missing"
                    &&StreamingRegistration.ReviewJson(flagsJson,launcher).Decision=="Missing";
                var owner=new MainWindow(skipStartup:true)
                {
                    Width=910,Height=512,ShowInTaskbar=false,ShowActivated=false,
                    Left=-10000,Top=-10000,WindowState=WindowState.Normal
                };
                try
                {
                    owner.Show();
                    owner.MainTabs.SelectedItem=owner.SettingsTab;
                    var profile=owner.SetRp6ReadableForQa(
                        1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                    var visual=owner.WorkbenchRoot;
                    visual.Width=profile.EffectiveWidthDip;
                    visual.Height=profile.EffectiveHeightDip;
                    visual.Measure(new Size(1920,1080));
                    visual.Arrange(new Rect(0,0,1920,1080));
                    visual.UpdateLayout();
                    void Idle()=>owner.Dispatcher.Invoke(new Action(()=>{}),
                        DispatcherPriority.ApplicationIdle);
                    var beforeServer=owner.ServerLog.Text;
                    var beforePlayers=owner.AccountsLog.Text;
                    owner.PresentSyntheticStreamingReviewForQa(apollo);
                    Idle();
                    var review=owner.StreamingDiscoveryStatus.Text.Contains(
                        "ALREADY LISTED under another app title",StringComparison.Ordinal)
                        &&owner.StreamingDiscoveryStatus.Text.Contains(
                            "Do not create a duplicate",StringComparison.Ordinal);
                    var conflict=!owner.RegisterStreamingButton.IsEnabled;
                    owner.PresentSyntheticStreamingReviewForQa(sunshine);
                    Idle();
                    conflict=conflict&&!owner.RegisterStreamingButton.IsEnabled;
                    owner.PresentSyntheticStreamingReviewForQa(unrelated);
                    Idle();
                    var missing=owner.RegisterStreamingButton.IsEnabled;
                    owner.PresentSyntheticStreamingReviewForQa(named);
                    Idle();
                    conflict=conflict&&!owner.RegisterStreamingButton.IsEnabled;
                    owner.PresentSyntheticStreamingReviewForQa(unrelated,custom:true);
                    Idle();
                    var custom=!owner.RegisterStreamingButton.IsEnabled;
                    owner.PresentSyntheticStreamingReviewForQa(unrelated);
                    owner.SetSyntheticStreamingRegistrationBusyForQa(true);
                    owner.StreamingProvider.SelectedIndex=1;
                    owner.PresentSyntheticStreamingReviewForQa(sunshine);
                    Idle();
                    var busy=!owner.RegisterStreamingButton.IsEnabled;
                    owner.SetSyntheticStreamingRegistrationBusyForQa(false);
                    owner.PresentSyntheticStreamingReviewForQa(unrelated);
                    Idle();
                    var touch=owner.RegisterStreamingButton.MinHeight>=44
                        &&owner.RegisterStreamingButton.Focusable;
                    owner.SetControllerFocusForQa(owner.RegisterStreamingButton);
                    Idle();
                    var bytes=true;
                    foreach(var file in Directory.GetFiles(root,"*-apps.json"))
                    {
                        var raw=File.ReadAllBytes(file);
                        using var j=JsonDocument.Parse(raw);
                        bytes&=j.RootElement.TryGetProperty("apps",out _);
                    }
                    var cache=ReleaseClient.CachedAssetMatchesMetadata(100,100)
                        &&!ReleaseClient.CachedAssetMatchesMetadata(100,101)
                        &&!ReleaseClient.CachedAssetMatchesMetadata(-1,100)
                        &&ReleaseClient.CachedAssetMatchesMetadata(100,0);
                    var noActions=beforeServer==owner.ServerLog.Text
                        &&beforePlayers==owner.AccountsLog.Text;
                    scenarios.Add(new(dpi,a,s,d,u,n,f,bytes,conflict,custom,
                        busy,missing,review,touch,cache,noActions));
                }
                finally{owner.Close();}
            }
        }
        finally{Directory.Delete(baseDir,recursive:true);}
        return new Report(scenarios.Count==3&&scenarios.All(s=>
            s.ApolloAliasDetected&&s.SunshineAliasDetected
            &&s.NamedAndAliasAmbiguous&&s.OnlyUnrelatedEntryPermitsReview
            &&s.NamedCurrentIdentified&&s.QuotedCommandFlagsRejected
            &&s.ReadOnlyBytesPreserved&&s.ConflictButtonDisabled
            &&s.CustomPathWriteDisabled&&s.ConcurrentUacReenablePrevented
            &&s.StandardMissingCanReviewRegistration&&s.ExactWpfUiGuidance
            &&s.ControllerFocusAndTouchTarget&&s.CachedUpdateSizeGate
            &&s.NoServerOrPlayerAction),true,false,false,false,false,scenarios);
    }
}
