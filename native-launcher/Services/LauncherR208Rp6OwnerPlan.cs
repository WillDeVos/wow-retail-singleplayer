namespace WoWRetailLauncher.Services;

/// <summary>Source-only owner handoff for a *separate* portable QA executable.
/// This never creates, replaces, registers or restarts an Apollo/Sunshine entry.
/// Report text is deliberately nonsecret and contains no host or account path.</summary>
public static class LauncherR208Rp6OwnerPlan
{
    public const string QaAppTitle="WoW Retail Single-Player R208 QA";
    public const string QaExeFile="WoW-Retail-Singleplayer-R208-RP6-QA.exe";

    public sealed record Plan(string Provider,string Decision,string Guidance,
        bool AutomaticRegistrationAllowed,bool AutomaticRestartAllowed,
        bool InPlaceUpdateAllowed,bool OwnerApprovalRequired);

    public static Plan Review(string provider,StreamingHostDiscovery.Snapshot? scan)
    {
        if(provider is not ("Apollo" or "Sunshine"))
            return new(provider,"Unsupported","Choose Apollo or Sunshine.",
                false,false,false,true);
        var status=scan?.State switch
        {
            "Current"=>"An existing standard launcher entry points to this test executable; this is not independently verified ownership.",
            "Duplicates"=>"Multiple same-named standard launcher entries: do NOT add or change an entry until manually reconciled.",
            "PathConflict"=>"This launcher executable already appears under another app title: do NOT register a duplicate or overwrite it.",
            "Stale"=>"The standard launcher entry points elsewhere: preserve it and do not overwrite.",
            "Missing"=>"The standard launcher entry is missing in the inspected list; this does not prove the host is unconfigured.",
            "NotFound"=>"No default application list found. The host may use a custom path.",
            "Unavailable"=>"The host application list could not be verified read-only.",
            _=>"The app list has not been inspected in this test session."
        };
        return new(provider,"OwnerManualOnly",
            "R208 isolated RP6 QA: app settings are separate; self-update, automatic registration and host restart are OFF. "+
            status+" To test later, after separate owner approval, extract the private QA artifact "+
            "into a NEW directory on LENOVO (not the existing launcher or C:/F game folders), "+
            "verify its SHA-256, then open the QA executable using an existing Apollo desktop stream. "+
            "For direct Artemis/Moonlight launching, manually add a SEPARATELY NAMED "+
            QaAppTitle+" entry in the chosen provider UI; never replace the installed launcher entry. "+
            "Do not restart a live stream remotely: confirm access to LENOVO first. "+
            "Server setup and player buttons have separate authentication gates; "+
            "this test build does not enable TrinityCore 71240 gameplay.",
            false,false,false,true);
    }
}
