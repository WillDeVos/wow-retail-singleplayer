namespace WoWRetailLauncher.Services;

/// <summary>Second READ-ONLY check after a real owner approval modal and
/// BEFORE Windows UAC. This supplements, but never replaces, the original
/// elevated helper's exact provider validation and fail-closed writes.</summary>
public static class StreamingApprovalRecheck
{
    public sealed record Decision(bool Allowed,string Guidance);
    public static Decision Registration(
        StreamingRegistration.Review approved,StreamingRegistration.Review now,
        bool defaultReviewed,bool sameProvider)
    {
        if(!sameProvider)
            return new(false,"Selected streaming provider changed during approval. "
                +"No Windows UAC requested. Select the intended provider and recheck.");
        if(!defaultReviewed)
            return new(false,"Custom apps.json review is read-only. "
                +"No Windows UAC requested; recheck the selected default provider.");
        if(approved.Decision!="Missing" || now.Decision!="Missing")
            return new(false,"Application registration status changed or is not Missing "
                +"after approval ("+now.Decision+"). No Windows UAC requested; "
                +"recheck the exact selected host to avoid a duplicate or stale entry.");
        return new(true,"The same default host still has a missing launcher entry; "
            +"a separately approved Windows UAC request may proceed.");
    }

    public static Decision Restart(
        StreamingHostRestart.Check approved,StreamingHostRestart.Check now,
        bool defaultReviewed,bool sameProvider)
    {
        if(!sameProvider)
            return new(false,"Selected streaming provider changed during approval. "
                +"No Windows UAC restart requested.");
        if(!defaultReviewed)
            return new(false,"Custom apps.json review is read-only. "
                +"No Windows UAC restart requested.");
        if(!approved.CanRestart || !now.CanRestart)
            return new(false,"The exact streaming host or launcher registration "
                +"is no longer verified Ready ("+now.State+"). "
                +"No Windows UAC restart requested. Recheck the selected host.");
        return new(true,"Verified original selected streaming service is still Ready; "
            +"a separately approved Windows UAC restart may proceed.");
    }
}
