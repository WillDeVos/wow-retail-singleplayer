namespace WoWRetailLauncher.Services;

internal readonly record struct ClientCopyResumeCapacity(
    long RemainingBytes,
    long RequiredFreeBytes,
    long AvailableFreeBytes)
{
    internal bool CanResume => AvailableFreeBytes >= RequiredFreeBytes;
}

/// <summary>
/// Pure disk-capacity decision for resuming a partial copy. The verified byte
/// count is derived from its checked manifest, never from untrusted UI input.
/// </summary>
internal static class ClientCopyResumePolicy
{
    internal static ClientCopyResumeCapacity Evaluate(
        long totalBytes, long verifiedBytes, long reserveBytes, long availableFreeBytes)
    {
        if (totalBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(totalBytes));
        if (verifiedBytes < 0 || verifiedBytes > totalBytes)
            throw new ArgumentOutOfRangeException(nameof(verifiedBytes));
        if (reserveBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(reserveBytes));
        if (availableFreeBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(availableFreeBytes));

        var remaining = totalBytes - verifiedBytes;
        var required = checked(remaining + reserveBytes);
        return new(remaining, required, availableFreeBytes);
    }
}
