namespace WoWRetailLauncher.Services;

/// <summary>
/// Compile-time channel selection. An RP6 test build cannot accidentally
/// share the installed launcher data directory or replace its executable.
/// Only user-initiated features can contact a private SSH/SOAP server.
/// </summary>
public static class LauncherRuntimeChannel
{
#if RP6_PORTABLE_QA
    public const bool IsRp6PortableQa=true;
    public const bool AllowInPlaceUpdate=false;
    public const string DataDirectoryName="WoW-Retail-Singleplayer-RP6-QA";
    public const string ChannelLabel="R208 RP6 PORTABLE QA — 1920x1080 stream";
#else
    public const bool IsRp6PortableQa=false;
    public const bool AllowInPlaceUpdate=true;
    public const string DataDirectoryName="WoW-Retail-Singleplayer";
    public const string ChannelLabel="Standard native launcher";
#endif
}
