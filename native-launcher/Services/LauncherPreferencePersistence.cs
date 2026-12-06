using System.Security;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Converts expected local preference-write failures into recoverable UI
/// guidance. The current-session presentation change remains active.
/// </summary>
public static class LauncherPreferencePersistence
{
    public const string SaveFailureMessage =
        "This view is active for this session, but its preference could not be saved. Check the launcher settings folder permissions and try again.";

    public static bool TrySave(Action save, out string message)
    {
        ArgumentNullException.ThrowIfNull(save);
        try
        {
            save();
            message = "";
            return true;
        }
        catch (Exception ex) when (ex is IOException
            or UnauthorizedAccessException or SecurityException)
        {
            // Do not surface filesystem paths or exception text in the UI.
            message = SaveFailureMessage;
            return false;
        }
    }
}
