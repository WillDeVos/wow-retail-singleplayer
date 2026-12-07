using System.Net;
using System.Net.Http;
using System.Xml;
using WoWRetailLauncher.Services;
var count=0;
void Check(bool valid,string reason)
{
    if(!valid)throw new Exception("R196 original player-readiness policy failed: "+reason);
    count++;
}
LauncherPlayerReadinessPolicy.Review Review(string admin,bool secret,bool player,
    bool remote=false,bool busy=false,bool list=false)=>
    LauncherPlayerReadinessPolicy.Evaluate(admin,secret,player,remote,busy,list);
var empty=Review("",false,false);
Check(!empty.CanList && !empty.CanMutate,"all operations disabled before any credentials");
Check(empty.AdminGuidance.StartsWith("Step 1:"),"first missing action shown");
Check(!Review("admin",false,true).CanList,"password is required");
Check(!Review("bad name!",true,true).CanList,"invalid admin username blocked");
Check(!Review("a",true,true).CanList,"short admin username blocked");
Check(!Review(new string('a',65),true,true).CanList,"long admin username blocked");
Check(Review("a2",true,false).CanList,"valid admin permits read-only list");
Check(!Review("admin",true,false).CanMutate,"player fields still needed for writes");
Check(!Review("admin",true,true).CanMutate,"local field validity alone cannot enable mutation");
Check(Review("admin",true,true).PlayerGuidance.Contains("Step 3"),
    "read-only list is the clear next action");
Check(Review("admin",true,true,list:true).CanMutate,
    "fresh read-only list plus valid fields enables the explicit write button");
Check(Review("admin",true,true).CanList,"valid credentials allow list");
Check(!Review("admin",true,true,busy:true).CanList,"busy blocks repeated list");
Check(!Review("admin",true,true,busy:true).CanMutate,"busy blocks repeated mutation");
Check(Review("admin",true,true,busy:true).AdminGuidance.Contains("Repeated taps"),
    "single-flight progress explained");
Check(Review("admin",true,true,remote:true).TransportGuidance.Contains("verified SSH identity"),
    "remote trusted transport explained");
Check(Review("admin",true,true).TransportGuidance.Contains("127.0.0.1:7878"),
    "local SOAP loopback explained");
Check(Review("admin",true,true,remote:true).TransportGuidance.Contains("No connection"),
    "no false verification claim");
var now=DateTimeOffset.Parse("2026-12-07T00:00:00Z");
Check(LauncherPlayerReadinessPolicy.IsReadOnlyListFresh(true,now.AddSeconds(-120),now),
    "two-minute boundary remains fresh");
Check(!LauncherPlayerReadinessPolicy.IsReadOnlyListFresh(true,now.AddSeconds(-121),now),
    "expired read-only list is blocked");
Check(!LauncherPlayerReadinessPolicy.IsReadOnlyListFresh(true,now.AddSeconds(1),now),
    "future read-only observation is blocked");
Check(!LauncherPlayerReadinessPolicy.IsReadOnlyListFresh(false,now,now),
    "failed list cannot authorize a mutation");
Check(LauncherPlayerReadinessPolicy.ReadOnlyListExpiryGuidance(now,now)
    =="Read-only review expires in 2:00.","fresh review shows full remaining time");
Check(LauncherPlayerReadinessPolicy.ReadOnlyListExpiryGuidance(
    now.AddSeconds(-1),now)=="Read-only review expires in 1:59.",
    "visible countdown updates to the next second");
Check(LauncherPlayerReadinessPolicy.ReadOnlyListExpiryGuidance(
    now.AddSeconds(-120),now)=="Read-only review expires in 0:00.",
    "boundary remains accurate at expiry");
Check(LauncherPlayerReadinessPolicy.ReadOnlyListExpiryGuidance(
    now.AddSeconds(-121),now) is null,"expired review has no active countdown");
Check(LauncherPlayerReadinessPolicy.ReadOnlyListExpiryGuidance(
    now.AddSeconds(1),now) is null,"future-dated review has no countdown");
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
var secretText="synthetic-admin-password-and-private-key-path-7841";
void CheckFailure(Exception error,string expectedCode,string label)
{
    var notice=PlayerAccountFailureSummary.Describe(error);
    Check(notice.Code==expectedCode,label+" receives safe code");
    Check(!notice.Code.Contains(secretText) && !notice.Guidance.Contains(secretText),
        label+" never exposes exception text");
}
CheckFailure(new HttpRequestException(secretText,null,HttpStatusCode.Unauthorized),
    "ACCOUNT_ADMIN_REJECTED","unauthorized SOAP response");
CheckFailure(new HttpRequestException(secretText,null,HttpStatusCode.InternalServerError),
    "ACCOUNT_SERVICE_ERROR","service returned an HTTP error response");
CheckFailure(new HttpRequestException(secretText,null,HttpStatusCode.TooManyRequests),
    "ACCOUNT_RATE_LIMITED","rate-limited account request");
var rateLimit=PlayerAccountFailureSummary.Describe(new HttpRequestException(
    secretText,null,HttpStatusCode.TooManyRequests));
Check(rateLimit.Guidance.Contains("Wait briefly",StringComparison.Ordinal),
    "rate limit guidance tells the player when to retry");
foreach(var gatewayStatus in new[]{HttpStatusCode.BadGateway,HttpStatusCode.GatewayTimeout})
{
    var gateway=PlayerAccountFailureSummary.Describe(new HttpRequestException(
        secretText,null,gatewayStatus));
    CheckFailure(new HttpRequestException(secretText,null,gatewayStatus),
        "ACCOUNT_GATEWAY_TEMPORARY_FAILURE",gatewayStatus+" gets distinct safe gateway guidance");
    Check(gateway.Guidance.Contains("Wait briefly",StringComparison.Ordinal)
        && gateway.Guidance.Contains("review the account list",StringComparison.Ordinal),
        gatewayStatus+" advises wait and review before a possible retry");
}
CheckFailure(new HttpRequestException(secretText),
    "ACCOUNT_SERVICE_UNREACHABLE","transport failure");
CheckFailure(new TaskCanceledException(secretText,new TimeoutException(secretText)),
    "ACCOUNT_REQUEST_TIMEOUT","HTTP request timed out");
CheckFailure(new TaskCanceledException(secretText),
    "ACCOUNT_CANCELLED","cancelled request");
CheckFailure(new XmlException(secretText),
    "ACCOUNT_RESPONSE_INVALID","invalid SOAP response");
CheckFailure(new InvalidOperationException(secretText),
    "ACCOUNT_SAFETY_CHECK_BLOCKED","local safety rejection");
CheckFailure(new Exception(secretText),"ACCOUNT_REQUEST_FAILED","unknown failure");
CheckFailure(new HttpRequestException(secretText,null,HttpStatusCode.ServiceUnavailable),
    "ACCOUNT_SERVICE_UNAVAILABLE","temporarily unavailable account service");
var unavailable=PlayerAccountFailureSummary.Describe(new HttpRequestException(
    secretText,null,HttpStatusCode.ServiceUnavailable));
Check(unavailable.Guidance.Contains("temporarily unavailable",StringComparison.Ordinal),
    "service outage guidance describes the temporary failure");
var formatted=PlayerAccountFailureSummary.Format("Read-only account list",
    PlayerAccountFailureSummary.Describe(new HttpRequestException(
        secretText,null,HttpStatusCode.Unauthorized)));
Check(!formatted.Contains(secretText),"visible message never includes raw exception text");
Console.WriteLine("R198_COMPILED_PLAYER_FAILURE_POLICY_PASS assertions="+count);
