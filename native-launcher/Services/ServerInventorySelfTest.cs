using System.Text.Json;

namespace WoWRetailLauncher.Services;

public static class ServerInventorySelfTest
{
    public sealed record Report(bool Passed,int TestsChecked,bool ExistingServiceDetected,
        bool MissingServiceNotFalselyDetected,bool SecretsIgnored,
        bool CompatibilityIndependent,string Detail);

    public static Report Run()
    {
        const string existing="os=Linux\narch=x86_64\ncpus=8\nfree=125G\n"+
            "world_process=running\nbnet_process=not-seen\n"+
            "user_world=active\nuser_bnet=not-found\n"+
            "system_world=not-found\nsystem_bnet=not-found\n"+
            "db_service=active\ndb_tools=found\n"+
            "world_binary=found\nbnet_binary=not-seen\n"+
            "password=DO-NOT-REPORT\n";
        var found=ServerInventoryProbe.ParseLinux(existing);
        var absent=ServerInventoryProbe.ParseLinux(
            "os=Linux\nuser_world=not-found\nuser_bnet=not-found\n"+
            "system_world=not-found\nsystem_bnet=not-found\n");
        var existingFound=found.ManagedServiceDetected && found.WorldProcess=="running";
        var noFalsePositive=!absent.ManagedServiceDetected;
        var secretsIgnored=!found.Summary().Contains("DO-NOT-REPORT",
            StringComparison.OrdinalIgnoreCase);
        var compatibilityIndependent=!ServerInventoryProbe.FixedLinuxCommand.Contains(
            "client",StringComparison.OrdinalIgnoreCase)
            && !ServerInventoryProbe.FixedLinuxCommand.Contains("sudo",
                StringComparison.OrdinalIgnoreCase)
            && !ServerInventoryProbe.FixedLinuxCommand.Contains("mkdir",
                StringComparison.OrdinalIgnoreCase);
        var normalizedShell=ServerInventoryProbe.FixedLinuxCommand.IndexOf('\r')<0
            && ServerInventoryProbe.FixedLinuxCommand.Contains("bash -lc '")
            && ServerInventoryProbe.FixedLinuxCommand.Contains("fi'")
            && !ServerInventoryProbe.FixedLinuxCommand.Contains("sudo ");
        var success=existingFound&&noFalsePositive&&secretsIgnored
            &&compatibilityIndependent&&normalizedShell;
        return new Report(success,5,existingFound,noFalsePositive,secretsIgnored,
            compatibilityIndependent,success?"Safe parsing and read-only inventory semantics passed":
            "Server inspection parser or read-only constraint failed");
    }
}
