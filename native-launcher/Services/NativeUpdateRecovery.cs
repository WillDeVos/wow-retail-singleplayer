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

    // Source of truth for the WPF Install label, explicit owner action and
    // last pre-shutdown helper launch gate. Never start a second transaction
    // while ANY committed/orphaned/unreadable receipt needs recovery review.
    // Read-only: never removes fragments or attempts an automatic rollback.
    public sealed record StartReadiness(bool CanBegin,string State,string Guidance);
    public static StartReadiness ReviewBeforeNewUpdate(string? installed)
    {
        if(string.IsNullOrWhiteSpace(installed))
            return new(false,"refused",
                "Installed launcher path is unknown. No update is permitted.");
        try
        {
            var path=Path.GetFullPath(installed);
            if(!Path.IsPathFullyQualified(path)
               ||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
               ||!File.Exists(path)
               ||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                return new(false,"refused",
                    "Installed native launcher executable cannot be verified. No update is permitted.");
            var state=Inspect(JournalFor(path));
            if(state.State!="none")
                return new(false,state.State,
                    "An unfinished native launcher update needs read-only recovery review ("
                    +state.State+"). The installed EXE has not been changed by this check. "
                    +"Use the existing native recovery guidance before retrying built-in self-update; "
                    +"do not install a second copy.");
            return new(true,"ready",
                "No pending native updater receipt; explicit built-in update may be checked.");
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException)
        {
            return new(false,"refused",
                "Native recovery state cannot be safely inspected. Preserve the existing launcher; no update started.");
        }
    }

    public static string Prepare(string destination,string backup,
        string originalSha256,string incomingSha256,string helperPath,
        Action<string>? qaAfterFlushedTemporaryReceipt=null)
    {
        var path=JournalFor(destination);
        var receipt=new Receipt(1,Path.GetFullPath(destination),
            Path.GetFullPath(backup),originalSha256,incomingSha256,
            Path.GetFullPath(helperPath));
        // An abrupt process kill can leave an uncommitted *.writing-* file.
        // Never start a second update until the owner reviews that fragment.
        var directory=Path.GetDirectoryName(path)!;
        var stale=Directory.Exists(directory)
            && Directory.EnumerateFiles(directory,
                Path.GetFileName(path)+".writing-*",SearchOption.TopDirectoryOnly).Any();
        if(!Valid(receipt,path) || File.Exists(path) || stale ||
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
            // Production provides no callback. A HOSTED WPF test can kill
            // this native helper *here*; finally then never runs and the
            // original installed executable is guaranteed untouched.
            qaAfterFlushedTemporaryReceipt?.Invoke(temp);
            File.Move(temp,path,overwrite:false);
            return path;
        }
        finally { if(File.Exists(temp))File.Delete(temp); }
    }

    public static Review Inspect(string journal)
    {
        if(!File.Exists(journal))
        {
            try
            {
                var parent=Path.GetDirectoryName(Path.GetFullPath(journal))!;
                if(Directory.Exists(parent)
                    && Directory.EnumerateFiles(parent,
                        Path.GetFileName(journal)+".writing-*",
                        SearchOption.TopDirectoryOnly).Any())
                    return new("orphaned",false,false,
                        "An interrupted temporary update receipt exists, but the verified transaction was never committed. Preserve the running original launcher and request manual review; no recovery command is safe.");
            }
            catch(Exception)
            {
                return new("refused",false,false,
                    "Unable to inspect unfinished update records; no files were changed.");
            }
            return new("none",false,false,"No interrupted native update receipt.");
        }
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

    public sealed record OwnerInstructions(string State,bool CanCopy,
        string Guidance,string Command);
    public sealed record OwnerDiagnostic(bool CanCopy,string Text);
    // Safe to copy on a deliberate user gesture: intentionally contains no
    // file path, receipt content, hash, username, credential or command.
    public static OwnerDiagnostic DescribeOrphanedDiagnostic(string journal)
    {
        if(Inspect(journal).State!="orphaned")
            return new(false,"");
        return new(true,
            "WoW Retail Single-Player / native launcher update diagnostic"+
            Environment.NewLine+"State: unfinished temporary receipt (not committed)"+
            Environment.NewLine+"Recovery command: NONE"+
            Environment.NewLine+"What happened: the updater stopped before recording a verified replacement."+
            Environment.NewLine+"Keep the existing launcher and temporary update fragment for manual review."+
            Environment.NewLine+"Do not remove the fragment, run a replacement helper or retry an update until it is reviewed."+
            Environment.NewLine+"This report contains no local paths, private settings or passwords.");
    }

    // The SAME original-helper gate is shared by the read-only UI and actual
    // manual helper path. No replacement EXE is considered an original helper
    // merely because its filename matches. Reject reparse-point escapes.
    private static bool VerifiedOriginalHelper(Receipt r)
    {
        var path=Path.GetFullPath(r.HelperPath);
        var root=Path.GetFullPath(Path.Combine(LocalSettings.Home,"updater"))
            .TrimEnd(Path.DirectorySeparatorChar);
        var prefix=root+Path.DirectorySeparatorChar;
        if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)
            || !Path.GetFileName(path).Equals("WoWRS-update-helper.exe",
                StringComparison.OrdinalIgnoreCase)
            || !File.Exists(path))return false;
        for(var part=path;;)
        {
            if((File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)
                return false;
            if(part.Equals(root,StringComparison.OrdinalIgnoreCase))break;
            var parent=Path.GetDirectoryName(part);
            if(string.IsNullOrEmpty(parent)
                || !part.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
                return false;
            part=parent;
        }
        return Digest(path).Equals(r.PreviousSha256,
            StringComparison.OrdinalIgnoreCase);
    }
    public static bool IsVerifiedOriginalHelper(string journal)
    {
        try{return VerifiedOriginalHelper(Read(journal));}
        catch(Exception){return false;}
    }

    // Read-only second authorization checkpoint. Re-read the exact receipt
    // and rehash the ORIGINAL staged helper immediately before any recovery
    // mutation. A stale copied command is never sufficient authorization.
    // These checks narrow, but do not claim to eliminate, filesystem races.
    private static bool ReceiptUnchanged(string journal,Receipt expected)
    {
        try {return Read(journal)==expected;}
        catch(Exception){return false;}
    }
    public static bool IsManualRecoveryAuthorizationCurrent(
        string journal,Receipt expected)
    {
        return ReceiptUnchanged(journal,expected)
            && VerifiedOriginalHelper(expected);
    }


    // Non-destructive manual recovery instructions. The command is made
    // available ONLY when the original staged helper is present, in the
    // private updater tree, and its own bytes match the OLD executable.
    // No password, SSH, SOAP or private server settings are read.
    public static OwnerInstructions DescribeOwnerAction(string journal)
    {
        var review=Inspect(journal);
        if(review.State=="none")
            return new("none",false,"No pending native update recovery.","");
        if(review.State=="orphaned")
            return new("orphaned",false,
                "An unfinished temporary update fragment exists; the authoritative recovery receipt was never committed. Preserve your existing launcher and the temporary fragment. Do not retry the update, delete files or run a replacement helper. Copy the read-only diagnostic for manual review. No recovery command is available.","");
        // Even a safe fully committed/prepared transaction retains its
        // receipt after a killed helper: allow a verified manual FINALIZE
        // command, which only clears the receipt and never replaces an EXE.
        var finalizable=review.State is "complete" or "restored" or "prepared";
        if(!review.CanRecover && !finalizable)
            return new(review.State,false,review.Guidance+
                " Keep the previous executable and the receipt for manual review.","");
        try
        {
            var r=Read(journal);
            var path=Path.GetFullPath(r.HelperPath);
            if(!VerifiedOriginalHelper(r))
                return new("refused",false,
                    "Original staged update helper is unavailable, replaced, reparse-linked or unverified. Keep the receipt and backup; do not run a replacement helper.","");
            if(!ReceiptUnchanged(journal,r))
                return new("refused",false,
                    "Update receipt changed while preparing instructions. Preserve it for independent review; no command is safe.","");
            // PowerShell single-quoted arguments are escaped safely; Windows
            // paths cannot contain single quote? They can, so double them.
            static string Literal(string value)=>"'"+value.Replace("'","''")+"'";
            var cmd="& "+Literal(path)+" --recover-native-update "
                +Literal(Path.GetFullPath(journal));
            var instruction=finalizable
                ? " Your installed EXE is already checksum-valid; the command will ONLY finalize and remove the verified pending receipt, not restore or replace an executable."
                : " The command verifies the old SHA-256 and quarantines any incomplete new executable before restoring the original.";
            return new(review.State,true,review.Guidance+
                " On your own Windows computer, close the launcher. Open PowerShell as your normal user. Run the copied command ONLY if you explicitly approve this action."
                + instruction+" Start the launcher afterward.",cmd);
        }
        catch(Exception)
        {
            return new("refused",false,
                "Recovery instructions cannot verify the preserved helper. Do not run any command.","");
        }
    }

    public static string Recover(string journal,string expectedHelper,
        bool isolatedQa=false)
    {
        // A normal recovery must execute through the original staged
        // WoWRS-update-helper.exe; a hosted test additionally requires a
        // dedicated private runner sandbox, never an owner path.
        var receipt=Read(journal);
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
            var root199=Path.GetFullPath(Path.Combine(runner,"r199-disposable-updater"))
                +Path.DirectorySeparatorChar;
            var root200=Path.GetFullPath(Path.Combine(runner,"r200-disposable-updater"))
                +Path.DirectorySeparatorChar;
            if(!(Path.GetFullPath(journal).StartsWith(root199,StringComparison.OrdinalIgnoreCase)
                 && helper.StartsWith(root199,StringComparison.OrdinalIgnoreCase))
               && !(Path.GetFullPath(journal).StartsWith(root200,StringComparison.OrdinalIgnoreCase)
                 && helper.StartsWith(root200,StringComparison.OrdinalIgnoreCase)))
                return "refused";
        }
        else
        {
            if(!VerifiedOriginalHelper(receipt))
                return "refused";
        }
        var state=Inspect(journal);
        // No file move, deletion, or finalization when the receipt changed
        // since it was read, or its originally verified helper changed.
        // Hosted R199/R200 recovery uses its own strictly isolated sandbox.
        if(!ReceiptUnchanged(journal,receipt)
            || (!isolatedQa && !VerifiedOriginalHelper(receipt)))
            return "refused";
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
