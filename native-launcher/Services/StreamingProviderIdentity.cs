namespace WoWRetailLauncher.Services;

/// <summary>
/// Classifies provider-reported app identifiers. No UUID by itself proves
/// application ownership, and numeric GameStream IDs are not stable keys.
/// Pure: does not read app files, provider APIs, credentials or registry.
/// </summary>
public static class StreamingProviderIdentity
{
    public const string ApolloUuidCandidate="ProviderUuidPresentUnverified";
    public const string NoVerifiedOwner="OwnerNotEstablished";
    public const string Ambiguous="AmbiguousEntryIdentity";

    public static string Classify(string provider,IReadOnlyList<string?> sameNamedEntryUuids)
    {
        if(provider!="Apollo" && provider!="Sunshine")return NoVerifiedOwner;
        if(sameNamedEntryUuids.Count!=1)return sameNamedEntryUuids.Count>1
            ?Ambiguous:NoVerifiedOwner;
        // A provider UUID is metadata, not our persisted ownership marker.
        // Sunshine has not been verified to provide a stable launcher-owned UUID.
        if(provider!="Apollo")return NoVerifiedOwner;
        var raw=sameNamedEntryUuids[0];
        return Guid.TryParse(raw,out var parsed) && parsed!=Guid.Empty
            ?ApolloUuidCandidate:NoVerifiedOwner;
    }

    public static bool CanInferOwnedRegistration(string provider,string identityStatus)
        =>false; // No trusted owner receipt or documented safe mutation yet.
}
