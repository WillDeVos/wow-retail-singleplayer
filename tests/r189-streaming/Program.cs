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
Console.WriteLine("R189_ORIGINAL_PRODUCTION_STREAMING_POLICY_PASS assertions=" + passed);
