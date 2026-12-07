using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Xml;

namespace WoWRetailLauncher.Services;

/// <summary>Fixed, actionable player-account failure guidance. Exception messages,
/// endpoints, credentials, key paths, and SOAP bodies are never exposed.</summary>
public sealed record PlayerAccountFailureNotice(string Code,string Guidance);

public static class PlayerAccountFailureSummary
{
    public static PlayerAccountFailureNotice Describe(Exception error)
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

        if(chain.Any(item=>item is TimeoutException)
            || Has("SshOperationTimeoutException"))
            return new("ACCOUNT_REQUEST_TIMEOUT",
                "The account service did not respond in time. Check that the selected server and service are available, then retry.");
        if(chain.Any(item=>item is OperationCanceledException))
            return new("ACCOUNT_CANCELLED",
                "The account request was cancelled. No success is confirmed; review the account list before retrying.");
        if(chain.OfType<HttpRequestException>().Any(item=>
            item.StatusCode==HttpStatusCode.Unauthorized
            || item.StatusCode==HttpStatusCode.Forbidden))
            return new("ACCOUNT_ADMIN_REJECTED",
                "The service rejected the restricted SOAP administrator. Check its username, password, and account permissions.");
        if(chain.OfType<HttpRequestException>().Any(item=>item.StatusCode==HttpStatusCode.TooManyRequests))
            return new("ACCOUNT_RATE_LIMITED",
                "The account service is limiting requests. Wait briefly before retrying; review the account list first if a change may have started.");
        if(chain.OfType<HttpRequestException>().Any(item=>item.StatusCode is HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout))
            return new("ACCOUNT_GATEWAY_TEMPORARY_FAILURE",
                "The account service gateway could not reach its service. Wait briefly, then review the account list before retrying if a change may have started.");
        if(chain.OfType<HttpRequestException>().Any(item=>item.StatusCode==HttpStatusCode.ServiceUnavailable))
            return new("ACCOUNT_SERVICE_UNAVAILABLE",
                "The account service is temporarily unavailable. Wait briefly, then check the account list before retrying if a change may have started.");
        if(chain.OfType<HttpRequestException>().Any(item=>item.StatusCode is not null))
            return new("ACCOUNT_SERVICE_ERROR",
                "The account service returned an error response. Check the service status and review its local logs.");

        if(Has("SshHostKeyException"))
            return new("ACCOUNT_IDENTITY_UNVERIFIED",
                "The selected server identity could not be verified. Compare the saved host fingerprint with a trusted source.");
        if(Has("SshAuthenticationException"))
            return new("ACCOUNT_SSH_LOGIN_REJECTED",
                "The server rejected the selected SSH login. Check the saved SSH user, key, and server access policy.");
        if(chain.Any(item=>item is SocketException)
            || chain.Any(item=>item is HttpRequestException)
            || Has("SshConnectionException"))
            return new("ACCOUNT_SERVICE_UNREACHABLE",
                "The account service could not be reached. Check the local service or remote server connection, then retry.");
        if(chain.Any(item=>item is XmlException or FormatException))
            return new("ACCOUNT_RESPONSE_INVALID",
                "The account service returned a response the launcher could not read. Check the service version and review its local logs.");
        if(chain.Any(item=>item is UnauthorizedAccessException))
            return new("ACCOUNT_ACCESS_REFUSED",
                "The current account operation was denied. Check the selected administrator permissions.");
        if(chain.Any(item=>item is InvalidOperationException))
            return new("ACCOUNT_SAFETY_CHECK_BLOCKED",
                "A local account safety check stopped the request. Review the selected account and server settings.");
        return new("ACCOUNT_REQUEST_FAILED",
            "The account service operation failed. Sensitive technical details were withheld; review the selected server and try again.");
    }

    public static string Format(string action,PlayerAccountFailureNotice notice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(notice);
        return action+" was not completed ("+notice.Code+"). "+notice.Guidance;
    }
}
