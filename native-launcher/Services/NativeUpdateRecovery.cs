using System.Security.Cryptography;
using System.Text.Json;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Durable, source-bound recovery receipt for a user-approved native EXE
/// replacement. It is not a generic filesystem restore or silent updater.
/// Recovery is an explicit action through the preserved original helper.
/// </summary>
public static class NativeUpdateRecovery
{
    public sealed record Receipt(int Schema,string Destination,string Backup,
        string PreviousSha256,string IncomingSha256,string HelperPath);
    public sealed record Review(string State,bool CanRecover,bool IsCommitted,
        string Guidance);

    private static bool ValidSha(string value) =>
        value.Length==64 && value.All(Uri.IsHexDigit);

    public static string JournalFor(string destination) =>
        Path.GetFullPath(destination)+".native-update-pending.json";

    private static string Digest(string path)
    {
        using var stream=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    public static string? ReceiptSha256(string journal)
    {
        try
        {
            if(!File.Exists(journal) || new FileInfo(journal).Length>8192)return null;
            return Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(journal))).ToLowerInvariant();
        }
        catch(Exception){return null;}
    }

    private static bool Valid(Receipt r,string journal)
    {
        if(r.Schema!=1 || !ValidSha(r.PreviousSha256)
            || !ValidSha(r.IncomingSha256) || !Path.IsPathFullyQualified(r.Destination)
            || !Path.IsPathFullyQualified(r.Backup)
            || !Path.IsPathFullyQualified(r.HelperPath))
            return false;
        var dest=Path.GetFullPath(r.Destination);
        return dest.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
            && Path.GetFullPath(journal).Equals(JournalFor(dest),
                StringComparison.OrdinalIgnoreCase)
            && Path.GetFullPath(r.Backup).StartsWith(
                dest+".previous-",StringComparison.OrdinalIgnoreCase)
            && r.Backup.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
            && !Path.GetFullPath(r.Backup).Equals(dest,StringComparison.OrdinalIgnoreCase);
    }

    private static Receipt Read(string journal)
    {
        if(!File.Exists(journal) || new FileInfo(journal).Length>8192)
            throw new InvalidDataException("No bounded native recovery receipt.");
        var receipt=JsonSerializer.Deserialize<Receipt>(File.ReadAllText(journal))
            ??throw new InvalidDataException("Invalid update receipt.");
        if(!Valid(receipt,journal))
            throw new InvalidDataException("Update receipt paths/hash rejected.");
        return receipt;
    }

    public static string Prepare(string destination,string backup,
        string originalSha256,string incomingSha256,string helperPath)
    {
        var path=JournalFor(destination);
        var receipt=new Receipt(1,Path.GetFullPath(destination),
            Path.GetFullPath(backup),originalSha256,incomingSha256,
            Path.GetFullPath(helperPath));
        if(!Valid(receipt,path) || File.Exists(path) ||
            !File.Exists(destination) || Digest(destination)!=originalSha256)
            throw new InvalidDataException("Cannot overwrite or forge an interrupted update receipt.");
        var temp=path+".writing-"+Guid.NewGuid().ToString("N");
        try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,
                FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough))
            {
                JsonSerializer.Serialize(file,receipt);
                file.Flush(flushToDisk:true);
            }
            File.Move(temp,path,overwrite:false);
            return path;
        }
        finally { if(File.Exists(temp))File.Delete(temp); }
    }

    public static Review Inspect(string journal)
    {
        if(!File.Exists(journal))
            return new("none",false,false,"No interrupted native update receipt.");
        try
        {
            var r=Read(journal);
            if(!File.Exists(r.Backup))
            {
                if(File.Exists(r.Destination) &&
                   Digest(r.Destination).Equals(r.PreviousSha256,
                       StringComparison.OrdinalIgnoreCase))
                    return new("prepared",false,false,
                        "Update was interrupted before replacing the original executable.");
                return new("refused",false,false,
                    "Verified previous executable backup not available. No changes were made.");
            }
            if(!Digest(r.Backup).Equals(r.PreviousSha256,
                   StringComparison.OrdinalIgnoreCase))
                return new("refused",false,false,
                    "Previous executable checksum mismatch. Do not overwrite any file.");
            if(!File.Exists(r.Destination))
                return new("missing",true,false,
                    "Original executable missing; verified previous version is available for explicit recovery.");
            var current=Digest(r.Destination);
            if(current.Equals(r.IncomingSha256,StringComparison.OrdinalIgnoreCase))
                return new("complete",false,true,
                    "New executable verified; previous version retained. No recovery required.");
            if(current.Equals(r.PreviousSha256,StringComparison.OrdinalIgnoreCase))
                return new("restored",false,false,
                    "Original executable already present; no recovery required.");
            return new("partial",true,false,
                "Unverified interrupted executable; restore only after explicit approval and retain quarantine.");
        }
        catch(Exception) { return new("refused",false,false,
            "Recovery receipt could not be verified. No changes were made."); }
    }

    /// <summary>
    /// Returns the original staged helper only for a currently recoverable
    /// receipt and only when its path and bytes match the recorded prior EXE.
    /// This is a read-only UI gate; Recover rechecks the same trust conditions.
    /// </summary>
    public static bool HasActionableRecovery(Review review) =>
        review.CanRecover || review.State=="prepared"
            || review.State=="complete" || review.State=="restored";

    public static string? VerifiedRecoveryHelperPath(string journal)
    {
        try
        {
            var receipt=Read(journal);
            if(!HasActionableRecovery(Inspect(journal)))return null;
            var helper=Path.GetFullPath(receipt.HelperPath);
            var allowed=Path.GetFullPath(Path.Combine(LocalSettings.Home,"updater"))
                +Path.DirectorySeparatorChar;
            if(!helper.StartsWith(allowed,StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(helper).Equals("WoWRS-update-helper.exe",
                    StringComparison.OrdinalIgnoreCase)
                || !File.Exists(helper)
                || !Digest(helper).Equals(receipt.PreviousSha256,
                    StringComparison.OrdinalIgnoreCase))
                return null;
            return helper;
        }
        catch(Exception){return null;}
    }

    public static string Recover(string journal,string expectedHelper,
        bool isolatedQa=false,string? expectedReceiptSha256=null)
    {
        // A normal recovery must execute through the original staged
        // WoWRS-update-helper.exe; a hosted test additionally requires a
        // dedicated private runner sandbox, never an owner path.
        Receipt receipt;
        try
        {
            var bytes=File.ReadAllBytes(journal);
            if(bytes.Length>8192
                || (expectedReceiptSha256 is not null
                    && (expectedReceiptSha256.Length!=64
                        || !Convert.ToHexString(SHA256.HashData(bytes)).Equals(
                            expectedReceiptSha256,StringComparison.OrdinalIgnoreCase))))
                return "refused";
            receipt=JsonSerializer.Deserialize<Receipt>(bytes)
                ??throw new InvalidDataException("Invalid update receipt.");
            if(!Valid(receipt,journal))return "refused";
        }
        catch(Exception){return "refused";}
        var helper=Path.GetFullPath(expectedHelper);
        if(!helper.Equals(Path.GetFullPath(receipt.HelperPath),
                StringComparison.OrdinalIgnoreCase))
            return "refused";
        if(isolatedQa)
        {
            var runner=Environment.GetEnvironmentVariable("RUNNER_TEMP");
            if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
                || string.IsNullOrWhiteSpace(runner))
                return "refused";
            var root=Path.GetFullPath(Path.Combine(runner,"r199-disposable-updater"))
                +Path.DirectorySeparatorChar;
            if(!Path.GetFullPath(journal).StartsWith(root,StringComparison.OrdinalIgnoreCase)
               || !helper.StartsWith(root,StringComparison.OrdinalIgnoreCase))
                return "refused";
        }
        else
        {
            var helpers=Path.GetFullPath(Path.Combine(LocalSettings.Home,"updater"))
                +Path.DirectorySeparatorChar;
            if(!helper.StartsWith(helpers,StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(helper).Equals("WoWRS-update-helper.exe",
                    StringComparison.OrdinalIgnoreCase)
                || !File.Exists(helper)
                || Digest(helper)!=receipt.PreviousSha256)
                return "refused";
        }
        var state=Inspect(journal);
        if(state.State=="complete" || state.State=="restored" || state.State=="prepared")
        {
            File.Delete(journal);
            return state.State;
        }
        if(!state.CanRecover) return "refused";
        var quarantined="";
        try
        {
            if(File.Exists(receipt.Destination))
            {
                quarantined=receipt.Destination+".incomplete-"+
                    Guid.NewGuid().ToString("N")+".exe";
                File.Move(receipt.Destination,quarantined,overwrite:false);
            }
            File.Move(receipt.Backup,receipt.Destination,overwrite:false);
            if(Digest(receipt.Destination)!=receipt.PreviousSha256)
                throw new IOException("Recovered executable checksum mismatch.");
            File.Delete(journal);
            return quarantined.Length>0?"restored-partial":"restored-missing";
        }
        catch
        {
            if(quarantined.Length>0 && File.Exists(quarantined)
               && !File.Exists(receipt.Destination))
                File.Move(quarantined,receipt.Destination,overwrite:false);
            return "refused";
        }
    }

    public static void ClearAfterManagedRollback(string journal,
        string restoredDestination,string originalSha256)
    {
        if(File.Exists(journal) && File.Exists(restoredDestination)
           && Digest(restoredDestination)==originalSha256)
            File.Delete(journal);
    }

    public static void ClearAfterVerifiedSuccess(string journal,
        string installedDestination,string incomingSha256)
    {
        if(File.Exists(journal) && File.Exists(installedDestination)
           && Digest(installedDestination)==incomingSha256)
            File.Delete(journal);
    }
}
