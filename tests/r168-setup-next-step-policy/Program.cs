// Runs the exact launcher production policy without WPF, game files or network.
using WoWRetailLauncher.Services;

var checks = 0;
void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException("R168_POLICY_FAIL: " + message);
    checks++;
}

SetupNextAction Resolve(bool copy, bool configured, bool key, bool connected, bool inspected, bool reviewed)
    => SetupNextStepPolicy.Resolve(copy, configured, key, connected, inspected, reviewed);

var firstLaunch = Resolve(false, false, false, false, false, false);
Check(firstLaunch.Destination == SetupDestination.MyClient, "empty first-run should suggest client");
Check(firstLaunch.ButtonText == "Open my client", "first-run CTA");

var serverOnly = Resolve(false, true, false, false, false, false);
Check(serverOnly.Destination == SetupDestination.Servers, "clientless configured server must remain available");
Check(serverOnly.ButtonText == "Configure server", "clientless SSH preparation action");
Check(serverOnly.Explanation.Contains("SSH", StringComparison.Ordinal), "server identity prerequisite");

var savedKey = Resolve(false, true, true, false, false, false);
Check(savedKey.Destination == SetupDestination.Servers, "saved-key server without client");
Check(savedKey.ButtonText == "Test server connection", "verification before server work");
Check(savedKey.Explanation.Contains("pinned-key", StringComparison.Ordinal), "SSH identity preservation");

var connected = Resolve(false, true, true, true, false, false);
Check(connected.Destination == SetupDestination.Servers, "authenticated server without client");
Check(connected.ButtonText == "Scan my server", "read-only first scan");
Check(connected.Explanation.Contains("read-only", StringComparison.Ordinal), "read-only inventory");

var inspected = Resolve(false, true, true, true, true, false);
Check(inspected.Destination == SetupDestination.Servers, "inspected server without client");
Check(inspected.ButtonText == "Continue setup", "workspace preparation action");

var reviewed = Resolve(false, true, true, true, true, true);
Check(reviewed.Destination == SetupDestination.Servers, "reviewed server without client");
Check(reviewed.ButtonText == "Review server readiness", "readiness review action");
Check(reviewed.Explanation.Contains("Gameplay is not ready", StringComparison.Ordinal),
      "never assert playable compatibility");

// Copy status must not silently block secure server preparation.
var withCopy = Resolve(true, true, true, true, false, false);
Check(withCopy.Destination == connected.Destination
      && withCopy.ButtonText == connected.ButtonText,
      "client copy must not gate a verified SSH operation");
Check(Resolve(true, false, false, false, false, false).Destination == SetupDestination.Servers,
      "verified client should lead to server setup");
Check(Resolve(true, true, false, false, false, false).Destination == SetupDestination.Servers,
      "SSH key setup remains available");
Check(Resolve(true, true, true, false, false, false).ButtonText == "Test server connection",
      "unverified SSH session never treated as ready");

// Exhaustively exercise all 64 boolean combinations and ensure an actionable,
// bounded, single next step. This policy intentionally accepts no build number.
for (var bits = 0; bits < 64; bits++)
{
    var copy = (bits & 1) != 0;
    var configured = (bits & 2) != 0;
    var key = (bits & 4) != 0;
    var ssh = (bits & 8) != 0;
    var inspectedState = (bits & 16) != 0;
    var reviewedState = (bits & 32) != 0;
    var action = Resolve(copy, configured, key, ssh, inspectedState, reviewedState);
    Check(!string.IsNullOrWhiteSpace(action.Title)
          && !string.IsNullOrWhiteSpace(action.Explanation)
          && !string.IsNullOrWhiteSpace(action.ButtonText), "missing CTA " + bits);
    Check(action.Title.Length < 100 && action.Explanation.Length < 260
          && action.ButtonText.Length < 40, "UI label overflow " + bits);
    Check(action.Destination == (!copy && !configured ? SetupDestination.MyClient : SetupDestination.Servers),
          "clientless server path regression " + bits);
}
Console.WriteLine($"R168_SETUP_POLICY_PASS checks={checks} synthetic=true client_access=false network=false");
