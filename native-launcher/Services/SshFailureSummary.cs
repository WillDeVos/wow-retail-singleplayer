namespace WoWRetailLauncher.Services;

/// <summary>
/// Converts SSH exceptions into fixed, actionable, nonsecret user guidance.
/// Exception messages are never copied because they may include endpoints,
/// usernames, local key paths, remote command details, or credential-adjacent data.
/// </summary>
public sealed record SshFailureNotice(string Code,string Guidance);

public static class SshFailureSummary
{
    public static SshFailureNotice Describe(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        var chain=new List<Exception>();
        Exception? current=error;
        while(current is not null && chain.Count<8)
        {
            chain.Add(current);
            current=current.InnerException;
        }

        bool Has(string typeName)=>chain.Any(item=>item.GetType().Name==typeName
            || item.GetType().FullName==typeName);
        if(chain.Any(item=>item is OperationCanceledException))
            return new("SSH_CANCELLED","The SSH operation was cancelled. You can retry when ready.");
        if(Has("SshAuthenticationException"))
            return new("SSH_AUTH_REJECTED","The server rejected the selected SSH login method. Check the account, key selection, and server access policy.");
        if(Has("SshHostKeyException"))
            return new("SSH_IDENTITY_UNVERIFIED","The server identity could not be verified. Compare its fingerprint with a trusted source before changing the saved pin.");
        if(chain.Any(item=>item is TimeoutException) || Has("SshOperationTimeoutException"))
            return new("SSH_TIMEOUT","The SSH response timed out. Check server availability, the selected port, and network reachability.");
        if(chain.Any(item=>item is System.Net.Sockets.SocketException))
            return new("SSH_UNREACHABLE","The SSH endpoint could not be reached. Check the server address, port, and network route.");
        if(chain.Any(item=>item is FileNotFoundException or DirectoryNotFoundException))
            return new("SSH_KEY_MISSING","The selected SSH key file is missing. Choose the correct private-key file again.");
        if(chain.Any(item=>item is UnauthorizedAccessException))
            return new("SSH_KEY_ACCESS","Windows could not read the selected SSH key. Check local file permissions.");
        if(Has("SshConnectionException"))
            return new("SSH_CONNECTION_FAILED","SSH could not establish a session. Check the server address, port, and whether SSH is available.");
        if(chain.Any(item=>item is InvalidOperationException))
            return new("SSH_SETUP_REVIEW","A local SSH safety check stopped this operation. Review the saved server identity and connection settings.");
        if(Has("SshException") || chain.Any(item=>item is IOException))
            return new("SSH_TRANSPORT_FAILED","The SSH transport failed. Check the key file and server connection, then retry.");
        return new("SSH_FAILED","The SSH operation failed. Review the server and key settings, then retry. Sensitive technical details were withheld.");
    }
}
