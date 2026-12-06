using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Sunshine local API. The only possible remote origin is HTTPS localhost
/// port 47990. Never persist credentials, accept redirects, or bypass TLS
/// identity without an explicit user-approved SHA-256 certificate pin.
/// Apollo's cookie/session API is intentionally NOT impersonated as Basic.
/// </summary>
internal sealed class StreamingHostApi : IDisposable
{
    internal static readonly Uri Origin=new("https://localhost:47990/");
    private readonly string _pin;
    private readonly HttpClient _client;

    internal static string HashCertificate(X509Certificate certificate) =>
        Convert.ToHexString(SHA256.HashData(certificate.GetRawCertData()));

    // Fetches certificate identity ONLY, before any credentials are sent.
    internal static async Task<string> ObserveCertificateAsync(CancellationToken ct)
    {
        using var tcp=new TcpClient();
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        await tcp.ConnectAsync("localhost",47990,timeout.Token);
        using var ssl=new SslStream(tcp.GetStream(),false,(_,_,_,_)=>true);
        await ssl.AuthenticateAsClientAsync(
            new SslClientAuthenticationOptions{TargetHost="localhost"},timeout.Token);
        if(ssl.RemoteCertificate is null)
            throw new InvalidOperationException("No local host TLS certificate was presented.");
        return HashCertificate(ssl.RemoteCertificate);
    }

    internal StreamingHostApi(string approvedCertificateSha256)
    {
        if(approvedCertificateSha256.Length!=64
            || !approvedCertificateSha256.All(Uri.IsHexDigit))
            throw new InvalidOperationException("Approve a 64-digit local TLS certificate fingerprint first.");
        _pin=approvedCertificateSha256.ToUpperInvariant();
        var handler=new HttpClientHandler
        {
            AllowAutoRedirect=false,
            UseCookies=false,
            UseProxy=false,
            ServerCertificateCustomValidationCallback=(_,cert,_,_)=>
                cert is not null &&
                CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(HashCertificate(cert)),
                    Convert.FromHexString(_pin))
        };
        _client=new HttpClient(handler){BaseAddress=Origin,Timeout=TimeSpan.FromSeconds(12)};
    }

    private HttpRequestMessage Request(HttpMethod method,string path,
        string user,string password,string? json=null)
    {
        if(string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password)
            || user.Length>256 || password.Length>1024)
            throw new InvalidOperationException("Enter the streaming host's Web UI credentials.");
        var request=new HttpRequestMessage(method,new Uri(Origin,path));
        request.Headers.Authorization=new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(user+":"+password)));
        if(json is not null) request.Content=new StringContent(json,Encoding.UTF8,"application/json");
        // No Origin/Referer supplied: official Sunshine non-browser API.
        return request;
    }

    internal async Task<string> GetAppsAsync(
        string user,string password,CancellationToken ct)
    {
        using var request=Request(HttpMethod.Get,"api/apps",user,password);
        using var response=await _client.SendAsync(request,
            HttpCompletionOption.ResponseHeadersRead,ct);
        if(!response.IsSuccessStatusCode)
            throw new InvalidOperationException(response.StatusCode==HttpStatusCode.Unauthorized
                ?"Sunshine rejected these Web UI credentials."
                :"Local streaming host did not accept the read-only app list.");
        var text=await response.Content.ReadAsStringAsync(ct);
        if(text.Length>1024*1024)
            throw new InvalidDataException("Host application list is unexpectedly large.");
        _=StreamingEntryPolicy.ExistingIndex(text); // Validate documented structure.
        return text;
    }

    internal async Task SaveVerifiedAsync(StreamingEntryPlan plan,int reviewedIndex,
        string user,string password,CancellationToken ct)
    {
        if(!StreamingHostElevation.IsAdministrator())
            throw new UnauthorizedAccessException("Windows UAC approval is required to change host entries.");
        if(!plan.Ready || plan.Provider!="Sunshine")
            throw new InvalidOperationException("Unsupported provider or unsafe launcher entry.");
        // Refuse to overwrite an entry if the list changed since preview.
        var current=await GetAppsAsync(user,password,ct);
        var (actual,conflict)=StreamingEntryPolicy.ExistingIndex(current);
        if(conflict || actual!=reviewedIndex)
            throw new InvalidOperationException("Host app list changed. Read the list again before applying.");
        var json=StreamingEntryPolicy.CreateSunshinePayload(plan,reviewedIndex);
        using var request=Request(HttpMethod.Post,"api/apps",user,password,json);
        using var response=await _client.SendAsync(request,ct);
        if(!response.IsSuccessStatusCode)
            throw new InvalidOperationException("Sunshine refused the application update. Nothing else was changed.");
        // A successful POST is not proof that the entry was saved as desired.
        var after=await GetAppsAsync(user,password,ct);
        using var parsed=System.Text.Json.JsonDocument.Parse(after);
        var matches=parsed.RootElement.GetProperty("apps").EnumerateArray()
            .Where(item=>item.GetProperty("name").GetString()==StreamingEntryPolicy.Name)
            .ToArray();
        if(matches.Length!=1
            || !matches[0].TryGetProperty("cmd",out var command)
            || command.GetString()!=plan.Command)
            throw new InvalidOperationException("Host response needs manual verification; entry was not confirmed.");
    }

    public void Dispose()=>_client.Dispose();
}
