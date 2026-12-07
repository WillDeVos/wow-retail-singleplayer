namespace WoWRetailLauncher.Services;
/// <summary>Separates an installed provider from a missing launcher entry.</summary>
public static class StreamingHostStatusText
{
    public static string Describe(StreamingHostDiscovery.Snapshot state) => state.State switch
    {
        "Missing" => state.Provider + " detected: application list is readable. " +
            "The WoW launcher is NOT REGISTERED yet. Select " + state.Provider +
            " and use 'Register WoW launcher (Windows UAC)' below.",
        "Current" => state.Provider + " detected: launcher entry points to this executable. " +
            "Check the app in Artemis/Moonlight after refreshing the host.",
        "PathConflict" => state.Provider + " detected: this exact launcher EXE is ALREADY LISTED under another app title. " +
            "Do not create a duplicate or change the existing Apollo/Sunshine entry. Review it in the provider UI.",
        "Stale" => state.Provider + " detected: a same-named launcher entry points elsewhere. " +
            "Automatic replacement is blocked. Review in the provider UI.",
        "Duplicates" => state.Provider + " detected: multiple launcher entries exist. " +
            "Automatic registration is blocked to protect existing apps.",
        "NotFound" => state.Provider + " app list not found at its standard location. " +
            "If installed in a custom folder, select apps.json using the read-only browser.",
        _ => state.Provider + " could not be verified; no registration attempted. " +
            state.Guidance
    };
}
