using WoWRetailLauncher.Services;
using System.Text.Json;

var checks=0;
void Check(bool ok,string reason)
{
    if(!ok) throw new InvalidOperationException("R180_STREAMING_CONTROLLER_FAIL: "+reason);
    checks++;
}
const string installed=@"C:\Program Files\WoW Retail Single-Player\WoW-Retail-Singleplayer.exe";
var sunshine=StreamingEntryPolicy.Review("Sunshine",installed);
var apollo=StreamingEntryPolicy.Review("Apollo",installed);
Check(sunshine.Ready && apollo.Ready,"known streaming hosts permit reviewed native launcher entry");
Check(sunshine.Command=="\""+installed+"\"","quoted program files path");
Check(apollo.Explanation.Contains("cookie-authenticated",StringComparison.Ordinal),
    "Apollo not treated as Basic-auth Sunshine");
Check(sunshine.Explanation.Contains("authenticated application API",StringComparison.Ordinal),
    "Sunshine can use documented local API");
Check(!StreamingEntryPolicy.Review("SomeUntrustedHost",installed).Ready,
    "only Apollo and Sunshine allowed");
Check(!StreamingEntryPolicy.Review("Sunshine",null).Ready,"missing installed launcher blocked");
Check(!StreamingEntryPolicy.Review("Apollo",@"F:\Games\World of Warcraft\Wow.exe").Ready,
    "original retail game exe cannot be streamed by this entry");
Check(!StreamingEntryPolicy.Review("Sunshine",@"\\untrusted\share\WoW-Retail-Singleplayer.exe").Ready,
    "remote network executable refused");
Check(!StreamingEntryPolicy.Review("Sunshine",@"relative\WoW-Retail-Singleplayer.exe").Ready,
    "relative executable refused");
Check(StreamingEntryPolicy.Name=="WoW Retail Single-Player","stable unique title");
Check(StreamingEntryPolicy.LocalWebUi=="https://localhost:47990/",
    "local HTTPS host fixed");

var none=StreamingEntryPolicy.ExistingIndex("""{"apps":[{"name":"Desktop","index":1}]}""");
Check(none.Index==-1 && !none.Conflict,"no same name means add only");
var exists=StreamingEntryPolicy.ExistingIndex(
    """{"apps":[{"name":"Desktop","index":1},{"name":"WoW Retail Single-Player","index":27}]}""");
Check(exists.Index==27 && !exists.Conflict,"update only exact existing app index");
var duplicate=StreamingEntryPolicy.ExistingIndex(
    """{"apps":[{"name":"WoW Retail Single-Player","index":1},{"name":"wow retail single-player","index":3}]}""");
Check(duplicate.Conflict,"ambiguous duplicate app names block updates");
try
{
    StreamingEntryPolicy.ExistingIndex("""{"apps":[{"name":"WoW Retail Single-Player"}]}""");
    throw new Exception("missing existing id accepted");
}
catch(InvalidDataException) { checks++; }
try
{
    StreamingEntryPolicy.ExistingIndex("""{"not_apps":[]}""");
    throw new Exception("unexpected API response accepted");
}
catch(InvalidDataException) { checks++; }
var json=StreamingEntryPolicy.CreateSunshinePayload(sunshine,-1);
using(var payload=JsonDocument.Parse(json))
{
    var root=payload.RootElement;
    Check(root.GetProperty("cmd").GetString()==sunshine.Command,
        "official Sunshine field uses installed launcher command");
    Check(root.GetProperty("working-dir").GetString()==sunshine.WorkingDirectory,
        "correct working directory");
    Check(root.GetProperty("name").GetString()==StreamingEntryPolicy.Name,
        "stable app entry name");
    Check(root.GetProperty("index").GetInt32()==-1,"new app index -1");
    Check(!root.GetProperty("elevated").GetBoolean(),
        "streamed launcher is not auto-elevated");
    Check(root.GetProperty("prep-cmd").GetArrayLength()==0,
        "no pre/post shell command injection");
    Check(root.GetProperty("detached").GetArrayLength()==0,
        "no arbitrary detached commands");
}
var update=StreamingEntryPolicy.CreateSunshinePayload(sunshine,27);
using(var payload=JsonDocument.Parse(update))
    Check(payload.RootElement.GetProperty("index").GetInt32()==27,
        "only confirmed matching index updated");
try
{
    StreamingEntryPolicy.CreateSunshinePayload(apollo,-1);
    throw new Exception("Apollo incorrectly sent to Basic Sunshine API");
}
catch(InvalidOperationException) { checks++; }
try
{
    StreamingEntryPolicy.CreateSunshinePayload(sunshine,-2);
    throw new Exception("invalid index accepted");
}
catch(InvalidOperationException) { checks++; }

ControllerAction Step(ushort previous,ushort current) =>
    ControllerNavigationPolicy.Next(previous,current);
const ushort up=ControllerNavigationPolicy.Up, down=ControllerNavigationPolicy.Down,
    left=ControllerNavigationPolicy.Left,right=ControllerNavigationPolicy.Right,
    a=ControllerNavigationPolicy.A,b=ControllerNavigationPolicy.B;
Check(Step(0,up)==ControllerAction.PreviousButton,"D-pad up cycles backwards");
Check(Step(0,left)==ControllerAction.PreviousButton,"D-pad left cycles backwards");
Check(Step(0,down)==ControllerAction.NextButton,"D-pad down cycles forward");
Check(Step(0,right)==ControllerAction.NextButton,"D-pad right cycles forward");
Check(Step(0,a)==ControllerAction.Activate,"A clicks the focused button");
Check(Step(0,b)==ControllerAction.Back,"B returns to previous page");
Check(Step(a,a)==ControllerAction.None,"held A never repeats");
Check(Step(b,b)==ControllerAction.None,"held B never repeats");
Check(Step(down,down)==ControllerAction.None,"held d-pad never repeats");
Check(Step(a,0)==ControllerAction.None,"button release does not click");
Check(Step(down,a|down)==ControllerAction.Activate,"new A overrides held navigation");
Check(Step(up|b,up|b)==ControllerAction.None,"held B never retriggers");
Check(Step(0,a|b)==ControllerAction.Back,"Back wins over activate on simultaneous press");
Check(Step(0,up|down)==ControllerAction.PreviousButton,
    "simultaneous directions deterministic");
Check(Step(0,0)==ControllerAction.None,"idle no action");
Console.WriteLine($"R180_STREAMING_CONTROLLER_PASS checks={checks} synthetic=true network=false host_changes=false client_io=false");
