namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only candidate assessment. Never registers providers or claims ownership.
/// Any future write needs an independent reviewed, reversible operation.
/// </summary>
public static class StreamingEntryReadiness
{
    public sealed record Plan(string Provider,string Decision,string NextStep,
        bool CanWriteProviderConfiguration,bool RequiresSeparateApproval);

    public static Plan Review(StreamingHostDiscovery.Snapshot snapshot)
    {
        if(snapshot.Provider is not ("Apollo" or "Sunshine"))
            return new Plan(snapshot.Provider,"Unsupported",
                "No supported provider selected.",false,false);
        return snapshot.State switch
        {
            "Current" when snapshot.OwnedEntries==1 && snapshot.ExactLauncherPath =>
                new(snapshot.Provider,"CandidateMatch",
                    "Same name and exact executable path found. "+
                    (snapshot.IdentityStatus==StreamingProviderIdentity.ApolloUuidCandidate
                        ?"An Apollo app UUID is present but is NOT proof that this launcher owns it. "
                        :"No verified launcher-owned identifier is available. ")+
                    "Verify ownership and test launch in the provider UI.",false,false),
            "Missing" =>
                new(snapshot.Provider,"NeedsRegistrationReview",
                    "Readable default app list; use the registration button only after review and Windows approval.",false,true),
            "NotFound" =>
                new(snapshot.Provider,"NeedsAppListDiscovery",
                    "Default app list was not found. Host installation is not confirmed. Choose its existing custom apps.json for read-only inspection; registration stays disabled.",false,false),
            "PathConflict" =>
                new(snapshot.Provider,"Ambiguous",
                    "This launcher EXE already has another app title. No duplicate registration or automatic rename. Review the existing tile in the provider UI.",false,true),
            "Stale" =>
                new(snapshot.Provider,"NeedsManualReconciliation",
                    "A same-named entry points elsewhere. Verify ownership before any reversible repair.",false,true),
            "Duplicates" =>
                new(snapshot.Provider,"Ambiguous",
                    "Multiple candidates exist. Do not select or overwrite a target automatically.",false,true),
            _=>new(snapshot.Provider,"Unavailable",
                "Inspection is inconclusive. Keep provider configuration unchanged.",false,false)
        };
    }
}
