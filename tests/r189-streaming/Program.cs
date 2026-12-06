using System.Text.Json;
using WoWRetailLauncher.Services;

var exe = @"C:\Program Files\Fox\WoW-Retail-Singleplayer-Native-win-x64.exe";
const string own = StreamingHostDiscovery.OwnedAppName;
int passed = 0;
void Check(bool valid, string message)
{
    if (!valid) throw new Exception("R189 streaming contract: " + message);
    passed++;
}
string Review(string json) => StreamingRegistration.ReviewJson(json, exe).Decision;
string Row(string name, string command) =>
    JsonSerializer.Serialize(new { name, cmd = command });
string List(params string[] rows) => "{\"apps\":[" + string.Join(",", rows) + "],\"env\":{},\"version\":1}";
Check(Review(List()) == "Missing", "missing registration");
Check(Review(List(Row("Other", "\"C:\\Games\\other.exe\""))) == "Missing", "preserve unrelated entry");
Check(Review(List(Row(own, "\"" + exe + "\""))) == "AlreadyCurrent", "recognizes quoted exact path");
Check(Review(List(Row(own, exe))) == "AlreadyCurrent", "recognizes raw exact path");
Check(Review(List(Row(own.ToUpperInvariant(), exe))) == "AlreadyCurrent", "case insensitive own name");
Check(Review(List(Row(own, @"C:\Other\wrong.exe"))) == "Stale", "refuses stale entry");
Check(Review(List(Row(own, exe), Row(own, exe))) == "Ambiguous", "duplicate own rows");
Check(Review(List(Row("Different name", exe))) == "Ambiguous", "same exe under different name");
Check(Review(List(Row(own, exe + " --evil"))) == "Stale", "does not accept appended arguments");
Check(Review(List(Row(own, "powershell " + exe))) == "Stale", "does not accept wrappers");
Check(Review("{\"apps\":{}}") == "Invalid", "rejects object instead of app array");
Check(Review("[]") == "Invalid", "rejects non-object JSON");
Check(Review(List("{\"name\":\"" + own + "\",\"cmd\":\"" + exe.Replace(@"\", @"\\")
    + "\",\"detached\":[\"powershell.exe\"]}")) == "Stale",
    "two launch commands must never be treated as already current");
Check(Review(List("{\"name\":\"" + own + "\",\"detached\":[\""
    + exe.Replace(@"\", @"\\") + "\"]}")) == "AlreadyCurrent",
    "single exact detached command is recognized");
Check(Review(List("{\"name\":\"" + own + "\",\"detached\":[\"a\",\"b\"]}")) == "Stale",
    "multiple detached commands not exact");
Check(Review(List("{\"name\":\"" + own + "\",\"cmd\":123}")) == "Stale",
    "nonstring command not recognized");
Check(StreamingRegistration.DefaultPath("Apollo").EndsWith(@"Apollo\config\apps.json",
    StringComparison.OrdinalIgnoreCase), "Apollo canonical config path");
Check(StreamingRegistration.DefaultPath("Sunshine").EndsWith(@"Sunshine\config\apps.json",
    StringComparison.OrdinalIgnoreCase), "Sunshine canonical config path");
try { StreamingRegistration.DefaultPath("Other"); throw new Exception("Unsupported host accepted"); }
catch (ArgumentException) { passed++; }
Check(StreamingRegistration.Inspect("Other", exe).Decision == "Unavailable",
    "unsupported host is refused without configuration writes");
Check(StreamingHostStatusText.Describe(new StreamingHostDiscovery.Snapshot(
    "Apollo", "Missing", 0, false, "Old misleading no-entry message"))
    .StartsWith("Apollo detected:"), "missing OWN entry must still say Apollo detected");
Check(StreamingHostStatusText.Describe(new StreamingHostDiscovery.Snapshot(
    "Sunshine", "Missing", 0, false, ""))
    .Contains("NOT REGISTERED"), "sunshine detected but app missing");
Check(StreamingHostStatusText.Describe(new StreamingHostDiscovery.Snapshot(
    "Apollo", "Current", 1, true, ""))
    .Contains("launcher entry points to this executable"), "Apollo entry current");
Check(StreamingHostStatusText.Describe(new StreamingHostDiscovery.Snapshot(
    "Apollo", "NotFound", 0, false, ""))
    .Contains("standard location"), "not found distinct from missing entry");
Check(StreamingHostStatusText.Describe(new StreamingHostDiscovery.Snapshot(
    "Apollo", "Duplicates", 2, false, ""))
    .Contains("multiple launcher entries"), "duplicate stays blocked");
Console.WriteLine("R190_APOLLO_DETECTED_VS_APP_UNREGISTERED_SOURCE_PASS assertions=" + passed);var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
var apolloTarget = StreamingHostRestart.Resolve("Apollo", programFiles);
var sunshineTarget = StreamingHostRestart.Resolve("Sunshine", programFiles);
Check(apolloTarget?.ServiceName == "ApolloService", "Apollo service exact name");
Check(sunshineTarget?.ServiceName == "SunshineService", "Sunshine service exact name");
Check(apolloTarget?.ServiceExecutable.EndsWith(@"Apollo\tools\sunshinesvc.exe",
    StringComparison.OrdinalIgnoreCase) == true, "Apollo installed service exe");
Check(sunshineTarget?.ServiceExecutable.EndsWith(@"Sunshine\tools\sunshinesvc.exe",
    StringComparison.OrdinalIgnoreCase) == true, "Sunshine installed service exe");
Check(StreamingHostRestart.Resolve("Other", programFiles) is null, "unsupported provider rejected");
Check(StreamingHostRestart.Resolve("", programFiles) is null, "blank provider rejected");
Check(StreamingHostRestart.Resolve("Apollo", @"not-a-fully-qualified-path") is null,
    "relative program-files base rejected");
Check(StreamingHostRestart.MatchesServiceExecutable(apolloTarget!.ServiceExecutable,
    apolloTarget.ServiceExecutable), "exact service binary");
Check(StreamingHostRestart.MatchesServiceExecutable("\"" + apolloTarget.ServiceExecutable + "\"",
    apolloTarget.ServiceExecutable), "quoted service binary");
Check(!StreamingHostRestart.MatchesServiceExecutable(
    apolloTarget.ServiceExecutable + " --badflag", apolloTarget.ServiceExecutable),
    "reject arbitrary service arguments");
Check(!StreamingHostRestart.MatchesServiceExecutable(
    sunshineTarget!.ServiceExecutable, apolloTarget.ServiceExecutable),
    "reject Sunshine binary when Apollo expected");
Check(!StreamingHostRestart.MatchesServiceExecutable(
    "powershell " + apolloTarget.ServiceExecutable, apolloTarget.ServiceExecutable),
    "reject service wrapper");
Check(!StreamingHostRestart.MatchesServiceExecutable(
    @"\Windows\System32\cmd.exe", apolloTarget.ServiceExecutable),
    "reject incomplete paths");
Check(!new StreamingHostRestart.Check("Unregistered", "not registered").CanRestart,
    "cannot restart before registration");
Check(new StreamingHostRestart.Check("Ready", "verified").CanRestart,
    "only ready service can restart");

var liveExe = Environment.GetEnvironmentVariable("R191_LIVE_LAUNCHER_EXE");
if (!string.IsNullOrWhiteSpace(liveExe))
{
    var live = StreamingHostRestart.Inspect("Apollo", liveExe);
    Check(live.CanRestart,
        "real Apollo must be installed, registered, exact-binary and running: " +
        live.State + ": " + live.Guidance);
    var stoppedOther = StreamingHostRestart.Inspect("Sunshine", liveExe);
    Check(!stoppedOther.CanRestart, "inactive Sunshine must never be restarted: " +
        stoppedOther.State);
    Console.WriteLine("R191_READ_ONLY_LIVE_APOLLO_SERVICE_PROOF_PASS");
}
Console.WriteLine("R191_COMPILED_ORIGINAL_WIN32_SERVICE_POLICY_PASS assertions=" + passed);
Console.WriteLine("R189_ORIGINAL_PRODUCTION_STREAMING_POLICY_PASS assertions=" + passed);
