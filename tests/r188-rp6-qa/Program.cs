using WoWRetailLauncher.Services;
var count=0;
void Check(bool ok,string name)
{
    if(!ok)throw new InvalidOperationException("RP6_QA_ISOLATION_FAIL "+name);
    count++;
}
#if RP6_PORTABLE_QA
Check(LauncherRuntimeChannel.IsRp6PortableQa,"QA channel must be active");
Check(!LauncherRuntimeChannel.AllowInPlaceUpdate,"QA refuses self-updates");
Check(LauncherRuntimeChannel.DataDirectoryName=="WoW-Retail-Singleplayer-RP6-QA",
    "QA local settings must not touch the installed appdata");
Check(LauncherRuntimeChannel.DataDirectoryName!="WoW-Retail-Singleplayer",
    "separate original installed v0.2.9 settings");
Check(LauncherRuntimeChannel.ChannelLabel.Contains("1920x1080"),
    "physical RP6 stream pixel target");
#else
Check(!LauncherRuntimeChannel.IsRp6PortableQa,"original launcher unaffected");
Check(LauncherRuntimeChannel.AllowInPlaceUpdate,"original policy unchanged");
Check(LauncherRuntimeChannel.DataDirectoryName=="WoW-Retail-Singleplayer",
    "production home retains original path");
#endif
Console.WriteLine("RP6_QA_CHANNEL_PASS tests="+count+
    " isolated="+LauncherRuntimeChannel.IsRp6PortableQa+
    " updates_allowed="+LauncherRuntimeChannel.AllowInPlaceUpdate+
    " home="+LauncherRuntimeChannel.DataDirectoryName);
