namespace WoWRetailLauncher.Services;

/// <summary>One-host-only original WPF Settings status presentation.
/// Pure, read-only and provider-scoped: no UAC, filesystem or service access.</summary>
public static class StreamingProviderPresentation
{
    public static string Describe(string provider,
        StreamingHostDiscovery.Snapshot? state,bool custom,string? outcome)
    {
        if(provider is not ("Apollo" or "Sunshine"))
            return "Choose Apollo or Sunshine. No provider action was started.";
        // A stored state from a different host must NEVER be displayed as
        // evidence for the selected one (especially on small RP6 streams).
        var summary=state is null || !state.Provider.Equals(provider,
                StringComparison.OrdinalIgnoreCase)
            ?provider+": default app entries have not been inspected. "
                +"Choose Recheck host entries (read-only) first."
            :StreamingHostStatusText.Describe(state)
                +"\nReview: "+StreamingEntryReadiness.Review(state).NextStep;
        if(custom)summary+="\nCustom apps.json is read-only. "
            +"Recheck the default host entries before any registration.";
        if(string.IsNullOrWhiteSpace(outcome))return summary;
        return outcome+"\n\nCurrent read-only "+provider+" state:\n"+summary;
    }
}
