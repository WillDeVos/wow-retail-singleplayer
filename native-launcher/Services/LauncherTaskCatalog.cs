namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only catalogue of existing launcher workspaces. The hub navigates to
/// already available owner-controlled UI, which retains its own approvals.
/// Searching never executes actions. Deliberate SSH selection can open the
/// existing pinned-key connector after its normal verification gate.
/// Do not advertise absent game features or unsupported Retail compatibility.
/// </summary>
internal sealed record LauncherTask(
    string Id, string Title, string Description, string Group,
    int PageIndex, string Keywords);

internal static class LauncherTaskCatalog
{
    private static readonly IReadOnlyList<LauncherTask> Tasks = Array.AsReadOnly(
        new[]
        {
            new LauncherTask("overview","My readiness","See current setup and the next safe step",
                "Home",0,"status progress summary play compatibility"),
            new LauncherTask("client","My client versions","Choose or recover a preserved client copy",
                "Game",1,"game copies vault retail restore choose versions"),
            new LauncherTask("copy","Create or resume a copy","Manage copies of your existing game safely",
                "Game",1,"copy preserve disk storage pause resume verified"),
            new LauncherTask("updates","Downloads and updates","Review verified launcher and server packages",
                "Software",2,"github releases binaries checksum installer"),
            new LauncherTask("server","Set up my server","Use the guided Windows or Linux setup",
                "Server",3,"ssh windows ubuntu linux setup host connection"),
            new LauncherTask("services","Manage server services","Inspect services after secure sign-in",
                "Server",3,"worldserver bnetserver restart start stop health"),
            new LauncherTask("console","SSH terminal","Open the protected in-app Linux console",
                "Server",4,"terminal shell linux pinned key"),
            new LauncherTask("backups","Backups and restore","Review backups and safe recovery options",
                "Safety",5,"restore snapshot archive database roll back"),
            new LauncherTask("accounts","Player accounts","Manage authorized private-server players",
                "Players",6,"player password create reset account"),
            new LauncherTask("account-list","List player accounts","Review existing accounts using administrator credentials only",
                "Players",6,"list roster read-only SOAP administrator accounts"),
            new LauncherTask("settings","Settings and source","Paths, source code and launcher preferences",
                "Help",7,"preferences config about documentation version Apollo Sunshine Artemis Moonlight RP6 streaming registration apps.json"),
        });

    internal static IReadOnlyList<LauncherTask> All => Tasks;

    internal static LauncherTask? Find(string? id) =>
        Tasks.FirstOrDefault(x=>string.Equals(x.Id,id,StringComparison.Ordinal));

    internal static IReadOnlyList<LauncherTask> Search(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Tasks;
        // Bound both UI typing cost and pathological synthetic input.
        var tokens=query.Trim()[..Math.Min(query.Trim().Length,80)]
            .Split(' ',StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length==0)
            return Tasks;

        bool Matches(LauncherTask t) =>
            tokens.All(token =>
                t.Title.Contains(token,StringComparison.OrdinalIgnoreCase)
                || t.Description.Contains(token,StringComparison.OrdinalIgnoreCase)
                || t.Group.Contains(token,StringComparison.OrdinalIgnoreCase)
                || t.Keywords.Contains(token,StringComparison.OrdinalIgnoreCase));

        return Tasks.Where(Matches)
            .OrderBy(t => t.Title.StartsWith(tokens[0],StringComparison.OrdinalIgnoreCase)?0:
                t.Title.Contains(tokens[0],StringComparison.OrdinalIgnoreCase)?1:2)
            .ThenBy(t => t.Title,StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
