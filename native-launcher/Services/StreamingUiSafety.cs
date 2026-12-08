namespace WoWRetailLauncher.Services;

/// <summary>Pure fail-closed WPF streaming control policy. This does not read
/// provider files, restart a service, elevate, register or contact any host.
/// The handlers still revalidate live default configuration before approval.</summary>
public static class StreamingUiSafety
{
    // An unknown/not found/unavailable/linked file is NOT registration-ready.
    public static bool CanRegister(string? defaultState,bool defaultReviewed,
        bool registrationBusy,bool restartBusy,bool portableQa,
        bool launcherUpdateBusy=false)
        => !portableQa && defaultReviewed && !registrationBusy && !restartBusy
            && !launcherUpdateBusy
            && defaultState=="Missing";

    public static bool CanRestart(bool exactServiceReady,bool defaultReviewed,
        bool registrationBusy,bool restartBusy,bool portableQa,
        bool launcherUpdateBusy=false)
        => !portableQa && defaultReviewed && !registrationBusy && !restartBusy
            && !launcherUpdateBusy
            && exactServiceReady;
}
