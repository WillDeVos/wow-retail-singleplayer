using System.Security.Cryptography;
using System.Text.Json;
using WoWRetailLauncher.Services;

var checks=0;
void Check(bool ok,string name)
{
    if(!ok)throw new InvalidOperationException("R183_TEST_FAILED: "+name);
    checks++;
}
var widths=new[]{910d,1044d,1049d,1050d,1199d,1200d,1536d,1920d};
foreach(var width in widths)
{
    var p=LauncherWorkspaceLayoutPolicy.ForWidth(width);
    Check(p.StackPanels==(width<1200),"stack threshold "+width);
    Check(p.ScrollWorkspaces==p.StackPanels,"viewport matches stack "+width);
    Check(p.SidebarDip==(width<1050?162:190),"sidebar policy "+width);
    Check(p.OverviewColumns==(width<1200?1:3),"overview layout "+width);
}
Check(LauncherWorkspaceLayoutPolicy.MinimumWidthDip==910,"minimum 910 DIP");
Check(LauncherWorkspaceLayoutPolicy.MinimumHeightDip==512,"minimum 512 DIP");
foreach(var width in new[]{double.NaN,double.PositiveInfinity,double.NegativeInfinity,0,-1})
{
    try{_ =LauncherWorkspaceLayoutPolicy.ForWidth(width);Check(false,"reject invalid viewport");}
    catch(ArgumentOutOfRangeException){Check(true,"invalid viewport fail closed");}
}
string uuid="24826EAD-965A-B026-9C8D-F77F5862D05B";
Check(StreamingProviderIdentity.Classify("Apollo",new[]{uuid})
    ==StreamingProviderIdentity.ApolloUuidCandidate,"Apollo UUID is only candidate metadata");
Check(StreamingProviderIdentity.Classify("Apollo",new[]{Guid.NewGuid().ToString()})
    ==StreamingProviderIdentity.ApolloUuidCandidate,"random valid UUID still not owned");
Check(StreamingProviderIdentity.Classify("Apollo",new[]{"not-a-uuid"})
    ==StreamingProviderIdentity.NoVerifiedOwner,"malformed provider UUID not verified");
Check(StreamingProviderIdentity.Classify("Apollo",new[]{Guid.Empty.ToString()})
    ==StreamingProviderIdentity.NoVerifiedOwner,"empty UUID rejected");
Check(StreamingProviderIdentity.Classify("Sunshine",new[]{uuid})
    ==StreamingProviderIdentity.NoVerifiedOwner,"Sunshine UUID never proves app owner");
Check(StreamingProviderIdentity.Classify("Apollo",Array.Empty<string?>())
    ==StreamingProviderIdentity.NoVerifiedOwner,"missing provider candidate");
Check(StreamingProviderIdentity.Classify("Apollo",new[]{uuid,uuid})
    ==StreamingProviderIdentity.Ambiguous,"multiple same-name matches are ambiguous");
Check(StreamingProviderIdentity.Classify("Unknown",new[]{uuid})
    ==StreamingProviderIdentity.NoVerifiedOwner,"unsupported provider not identified");
foreach(var provider in new[]{"Apollo","Sunshine","Unknown"})
    foreach(var status in new[]{
        StreamingProviderIdentity.ApolloUuidCandidate,
        StreamingProviderIdentity.NoVerifiedOwner,
        StreamingProviderIdentity.Ambiguous})
        Check(!StreamingProviderIdentity.CanInferOwnedRegistration(provider,status),
            "no metadata allows automated ownership: "+provider+"/"+status);
var folder=Path.Combine(Path.GetTempPath(),"r183-apps-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    var path=Path.Combine(folder,"apps.json");
    var launcher=@"C:\Program Files\WoW Retail Single-Player\WoW-Retail-Singleplayer.exe";
    void WriteApps(params object[] entries)
        =>File.WriteAllText(path,JsonSerializer.Serialize(new{apps=entries}));
    object Owned(string uuidValue)
        =>new{name=StreamingHostDiscovery.OwnedAppName,cmd=launcher,uuid=uuidValue};
    object Other()=>new{name="Untouched Game",cmd=@"C:\Other\game.exe",uuid=uuid};
    WriteApps(Other(),Owned(uuid));
    var before=SHA256.HashData(File.ReadAllBytes(path));
    var apollo=StreamingHostDiscovery.ReadAppList("Apollo",path,launcher);
    var sunshine=StreamingHostDiscovery.ReadAppList("Sunshine",path,launcher);
    var after=SHA256.HashData(File.ReadAllBytes(path));
    Check(before.SequenceEqual(after),"read-only parsing preserves app list bytes");
    Check(apollo.State=="Current" && apollo.OwnedEntries==1,
        "provider name/path only candidate");
    Check(apollo.IdentityStatus==StreamingProviderIdentity.ApolloUuidCandidate,
        "Apollo UUID exposed only as metadata classification");
    Check(sunshine.IdentityStatus==StreamingProviderIdentity.NoVerifiedOwner,
        "Sunshine provider owner never assumed");
    var next=StreamingEntryReadiness.Review(apollo);
    Check(!next.CanWriteProviderConfiguration,"candidate cannot write");
    Check(next.NextStep.Contains("NOT proof"),"UI warning preserves unverified ownership");
    WriteApps(Owned(uuid),Owned(uuid));
    var dup=StreamingHostDiscovery.ReadAppList("Apollo",path,launcher);
    Check(dup.State=="Duplicates"
        && dup.IdentityStatus==StreamingProviderIdentity.Ambiguous,
        "duplicate UUID/name cannot authorize overwrite");
    WriteApps(Owned("bad-uuid"));
    Check(StreamingHostDiscovery.ReadAppList("Apollo",path,launcher).IdentityStatus
        ==StreamingProviderIdentity.NoVerifiedOwner,
        "malformed Apollo provider UUID not trusted");
    File.Delete(path);
    Check(StreamingHostDiscovery.ReadAppList("Apollo",path,launcher).State=="NotFound",
        "missing app list never auto-created");
}
finally {Directory.Delete(folder,true);}
Console.WriteLine("R183_NATIVE_LAYOUT_IDENTITY_PASS checks="+checks+
    " synthetic_only=true provider_writes=false client_io=false auth_reverse_engineering=false");
