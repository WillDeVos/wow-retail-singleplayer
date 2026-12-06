using WoWRetailLauncher.Services;

// Synthetic catalogue assertions; original production catalogue is compiled
// and executed, not duplicated. No network, files, accounts or game binary.
var checks=0;
void Check(bool ok,string description)
{
    if(!ok) throw new InvalidOperationException("R172_TASK_HUB_FAIL: "+description);
    checks++;
}
var all=LauncherTaskCatalog.All;
Check(all.Count==10,"all currently implemented launcher workflows enumerated");
Check(all.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()==all.Count,
    "one stable ID per task");
Check(all.Select(x=>x.PageIndex).Distinct().Order().SequenceEqual(Enumerable.Range(0,8)),
    "every existing workspace accessible, no fictional ninth tab");
Check(all.All(x=>x.PageIndex>=0&&x.PageIndex<8),"all destinations existing");
Check(all.All(x=>!string.IsNullOrWhiteSpace(x.Title)
    && !string.IsNullOrWhiteSpace(x.Description)
    && x.Description.Length<=70),"compact readable task names");
Check(LauncherTaskCatalog.Search(null).Count==all.Count,"null query includes all");
Check(LauncherTaskCatalog.Search("").Count==all.Count,"empty query includes all");
Check(LauncherTaskCatalog.Search("  ").Count==all.Count,"whitespace includes all");
Check(LauncherTaskCatalog.Search("BACKUP").Single().Id=="backups","case insensitive backups");
Check(LauncherTaskCatalog.Search("restore").First().Id=="backups",
    "backup restore is first, before other recovery matches");
Check(LauncherTaskCatalog.Search("restore").Any(x=>x.Id=="client"),
    "restore may also describe preserved-client recovery");
Check(LauncherTaskCatalog.Search("create copy").Single().Id=="copy",
    "search with multiple independent words");
Check(LauncherTaskCatalog.Search("retail").Any(x=>x.Id=="client"),"client version synonym");
Check(LauncherTaskCatalog.Search("ubuntu").Single().Id=="server","linux guided setup");
Check(LauncherTaskCatalog.Search("player").Any(x=>x.Id=="accounts"),"player accounts");
Check(LauncherTaskCatalog.Search("terminal").Single().PageIndex==4,"SSH console routing");
Check(LauncherTaskCatalog.Search("server").Any(x=>x.PageIndex==3),"server setup routing");
Check(LauncherTaskCatalog.Search("xyz_not_a_real_workflow").Count==0,
    "unknown task never resolves to arbitrary behavior");
Check(LauncherTaskCatalog.Search(new string('x',500)).Count==0,
    "bounded excessive query input");
Check(LauncherTaskCatalog.Find("accounts")?.PageIndex==6,"player accounts reachable");
Check(LauncherTaskCatalog.Find("settings")?.PageIndex==7,"source settings reachable");
Check(LauncherTaskCatalog.Find("CONSOLE") is null,"case-sensitive stable command IDs");
Check(LauncherTaskCatalog.Find("not-a-command") is null,"unknown command is rejected");
Check(LauncherTaskCatalog.Find(null) is null,"null command rejected");
Check(all.All(t=>!t.Title.Contains("playable",StringComparison.OrdinalIgnoreCase)
    && !t.Description.Contains("compatible",StringComparison.OrdinalIgnoreCase)),
    "no false playable build claims");
Console.WriteLine($"R172_TASK_CATALOG_PASS checks={checks} workspaces=8 synthetic_only=true client_io=false");
