using WoWRetailLauncher.Services;

// Synthetic local folders ONLY. No owner's C:/F: clients, DELL, or SSH access.
var checks=0;
void Check(bool ok,string name)
{
    if (!ok) throw new InvalidOperationException("R173_BACKUP_PREFLIGHT_FAIL: "+name);
    checks++;
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r173-synthetic-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    var server=Path.Combine(root,"isolated-server");
    var backups=Path.Combine(root,"private-backups");
    var restored=Path.Combine(root,"new-isolated-restore");
    var original=Path.Combine(root,"original-client-do-not-read");
    var vault=Path.Combine(root,"verified-game-vault-do-not-read");
    Directory.CreateDirectory(server);
    Directory.CreateDirectory(backups);
    Directory.CreateDirectory(original);
    Directory.CreateDirectory(vault);
    var protectedRoots=new string?[]{original,vault};
    var archive=Path.Combine(backups,"synthetic-only.zip");
    File.WriteAllBytes(archive,"FAKE-ARCHIVE-NOT-VALID-FOR-RESTORE"u8.ToArray());
    File.WriteAllText(archive+".sha256","placeholder-not-a-verified-hash");
    BackupReadiness B(string? from,string? to) =>
        ServerBackupPreflight.Backup(from,to,protectedRoots);
    BackupReadiness R(string? zip,string? to) =>
        ServerBackupPreflight.Restore(zip,to,server,backups,protectedRoots);
    var backup=B(server,backups);
    Check(backup.Ready,"ordinary isolated backup may be reviewed");
    Check(backup.Explanation.Contains("SQL databases are NOT included",StringComparison.Ordinal),
        "database files never implied in server-file ZIP");
    Check(!B(original,backups).Ready,"original client can never be archived as server");
    Check(!B(vault,backups).Ready,"vault cannot be archived as server");
    Check(!B(root,backups).Ready,"ancestor of original/vault cannot be backed up");
    Check(!B(server,original).Ready,"backup destination cannot be original client");
    Check(!B(server,Path.Combine(vault,"extra")).Ready,"backup cannot be nested in vault");
    Check(!B(server,root).Ready,"backup target ancestor of original and source refused");
    Check(!B(server,Path.Combine(server,"nested")).Ready,"backup destination inside source");
    Check(!B(server,Path.GetDirectoryName(server)).Ready,"backup destination parent of source");
    Check(!B(Path.Combine(root,"missing-server"),backups).Ready,"missing source rejected");
    Check(!B(archive,Path.Combine(root,"another")).Ready,"file not a server directory");
    Check(!B("",backups).Ready,"empty server path rejected");
    Check(!B(server,"").Ready,"empty backup destination rejected");
    Check(!B(server,"relative-folder").Ready,"relative destination rejected");
    Check(!B(server,archive).Ready,"existing file as destination rejected");
    Check(B(server,Path.Combine(root,"new-private-backup-directory")).Ready,
        "new backup folder allowed when disjoint");
    Check(Directory.Exists(server),"preflight doesn't remove source");
    Check(Directory.Exists(vault)&&Directory.Exists(original),
        "preflight doesn't remove protected fixtures");

    var restore=R(archive,restored);
    Check(restore.Ready,"isolated new restore folder review allowed");
    Check(restore.Explanation.Contains("verifies ZIP SHA-256",StringComparison.Ordinal),
        "preflight does not claim hash has been checked");
    Check(!Directory.Exists(restored),"readiness preview has no write side effects");
    Check(!R(archive,original).Ready,"cannot restore over original client");
    Check(!R(archive,vault).Ready,"cannot restore over vault");
    Check(!R(archive,Path.Combine(vault,"new")).Ready,"cannot restore inside vault");
    Check(!R(archive,root).Ready,"cannot restore to ancestor of protected roots");
    Check(!R(archive,server).Ready,"cannot restore to active server folder");
    Check(!R(archive,Path.Combine(server,"new")).Ready,"cannot restore inside server");
    Check(!R(archive,backups).Ready,"cannot restore into backup directory");
    Check(!R(archive,Path.Combine(backups,"new")).Ready,"cannot restore inside backup folder");
    // Add occupied directory then check the existing destination gate.
    var occupied=Path.Combine(root,"occupied");
    Directory.CreateDirectory(occupied);
    Check(!R(archive,occupied).Ready,"existing restore destination rejected");
    Check(!R(archive,archive).Ready,"archive cannot become destination");
    Check(!R(archive,"relative-folder").Ready,"relative restore destination rejected");
    Check(!R("relative-archive.zip",restored).Ready,"relative archive rejected");
    Check(!R(Path.Combine(root,"missing.zip"),restored).Ready,"missing ZIP rejected");
    var noReceipt=Path.Combine(root,"unsigned.zip");
    File.WriteAllBytes(noReceipt,"FAKE"u8.ToArray());
    Check(!R(noReceipt,restored).Ready,"missing SHA-256 receipt rejected");
    Check(!R(Path.Combine(backups,"other.txt"),restored).Ready,"non-zip refused");
    Check(!R(Path.Combine(original,"protected.zip"),restored).Ready,
        "protected archive path always refused");
    Check(!Directory.Exists(restored),"preflight never creates a restore folder");
    Console.WriteLine($"R173_BACKUP_PREFLIGHT_PASS checks={checks} synthetic=true network=false client_access=false");
}
finally
{
    Directory.Delete(root,true);
}
