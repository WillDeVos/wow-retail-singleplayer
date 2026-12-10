using WoWRetailLauncher.Services;
var count=0;
void Check(bool valid,string reason)
{
    if(!valid)throw new Exception("R194 original player-readiness policy failed: "+reason);
    count++;
}
LauncherPlayerReadinessPolicy.Review Review(string admin,bool secret,bool player,
    bool remote=false,bool busy=false)=>
    LauncherPlayerReadinessPolicy.Evaluate(admin,secret,player,remote,busy);
var empty=Review("",false,false);
Check(!empty.CanList && !empty.CanMutate,"all operations disabled before any credentials");
Check(empty.AdminGuidance.StartsWith("Step 1:"),"first missing action shown");
Check(!Review("admin",false,true).CanList,"password is required");
Check(!Review("bad name!",true,true).CanList,"invalid admin username blocked");
Check(!Review("a",true,true).CanList,"short admin username blocked");
Check(!Review(new string('a',65),true,true).CanList,"long admin username blocked");
Check(Review("a2",true,false).CanList,"valid admin permits read-only list");
Check(!Review("admin",true,false).CanMutate,"player fields still needed for writes");
Check(Review("admin",true,true).CanMutate,"valid credentials allow explicit write button");
Check(Review("admin",true,true).CanList,"valid credentials allow list");
Check(!Review("admin",true,true,busy:true).CanList,"busy blocks repeated list");
Check(!Review("admin",true,true,busy:true).CanMutate,"busy blocks repeated mutation");
Check(Review("admin",true,true,busy:true).AdminGuidance.Contains("Repeated taps"),
    "single-flight progress explained");
Check(Review("admin",true,true,remote:true).TransportGuidance.Contains("SSH identity"),
    "remote trusted transport explained");
Check(Review("admin",true,true).TransportGuidance.Contains("127.0.0.1:7878"),
    "local SOAP loopback explained");
Check(Review("admin",true,true,remote:true).TransportGuidance.Contains("No connection"),
    "no false verification claim");
Check(Review("admin",true,false).PlayerGuidance.Contains("Step 2"),
    "player format guidance persists");
Check(Review("admin",true,true).AdminGuidance.Contains("not yet authenticated"),
    "no false successful server login claim");
Check(!Review("ab!",true,true).AdminReady,"admin invalid punctuation rejected");
Check(Review("A_-.",true,true).AdminReady,"approved account username characters");
foreach(var token in new[]{"synthetic-secret-abcd","adminpassword","123456789"})
{
    var status=Review("admin",true,true,remote:true);
    Check(!status.AdminGuidance.Contains(token) && !status.PlayerGuidance.Contains(token)
        && !status.TransportGuidance.Contains(token),"never echo secret");
}
var noCopyCompatibility=LauncherCompatibilityStatus.Describe(null,"70961");
Check(noCopyCompatibility.Contains("Client/server version unsupported")
    &&noCopyCompatibility.Contains("no upstream-verified supported pairing"),
    "no-copy state plainly identifies unsupported client/server version");
Check(noCopyCompatibility.Contains("Safe server preparation remains available")
    &&noCopyCompatibility.Contains("gameplay is not verified"),
    "unsupported state preserves safe setup and makes no gameplay claim");
var mismatchCompatibility=LauncherCompatibilityStatus.Describe("12.1.7.71240","70961");
Check(mismatchCompatibility.Contains("12.1.7.71240")
    &&mismatchCompatibility.Contains("70961")
    &&mismatchCompatibility.Contains("Client/server version unsupported"),
    "reported synthetic observed versions remain diagnostic only");
var equalCompatibility=LauncherCompatibilityStatus.Describe("70961","70961");
Check(equalCompatibility.Contains("Client/server version unsupported")
    &&!equalCompatibility.Contains("build number matches"),
    "equal build numbers alone never imply upstream support");
var noClientServerSetup=SetupNextStepPolicy.Resolve(
    false,true,false,false,false,false);
Check(noClientServerSetup.Destination==SetupDestination.Servers
    &&noClientServerSetup.Explanation.Contains("Prepare your private server independently"),
    "safe server setup remains available without a verified client");
Console.WriteLine("R194_COMPILED_ORIGINAL_PLAYER_READINESS_POLICY_PASS assertions="+count);
