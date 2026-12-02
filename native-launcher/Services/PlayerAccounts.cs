using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Renci.SshNet;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>TrinityCore owner SOAP account operations, loopback-only even when remote.</summary>
public sealed class PlayerAccounts
{
    private static readonly Regex Account = new(@"^[a-zA-Z0-9._-]{3,30}$",RegexOptions.Compiled);
    private static readonly Regex PlayerPassword = new(@"^[a-zA-Z0-9!@#$%^&*_+=-]{8,64}$",RegexOptions.Compiled);

    public static void ValidatePlayer(string username,string password)
    {
        if (!Account.IsMatch(username) || !PlayerPassword.IsMatch(password))
            throw new InvalidOperationException("Username must be 3–30 safe characters; password 8–64 safe characters, no spaces or commands.");
    }

    private static async Task<string> SoapAsync(
        string command,string adminName,string adminPassword,int port,CancellationToken ct)
    {
        if (port is < 1 or > 65535 ||
            !Regex.IsMatch(adminName,@"^[a-zA-Z0-9._-]{2,64}$") ||
            string.IsNullOrEmpty(adminPassword))
            throw new InvalidOperationException("Restricted owner SOAP administration credentials are required.");
        // Admin password stays in memory; no remote cleartext HTTP is ever used.
        var envelope=new XDocument(
            new XElement(XName.Get("Envelope","http://schemas.xmlsoap.org/soap/envelope/"),
                new XElement(XName.Get("Body","http://schemas.xmlsoap.org/soap/envelope/"),
                    new XElement(XName.Get("executeCommand","urn:TC"),
                        new XElement("command",command)))));
        using var http=new HttpClient { Timeout=TimeSpan.FromSeconds(15) };
        var credential=Convert.ToBase64String(Encoding.UTF8.GetBytes(adminName+":"+adminPassword));
        using var request=new HttpRequestMessage(HttpMethod.Post,
            new Uri($"http://127.0.0.1:{port}/"));
        request.Headers.Authorization=new AuthenticationHeaderValue("Basic",credential);
        request.Headers.TryAddWithoutValidation("SOAPAction","urn:TC#executeCommand");
        request.Content=new StringContent(envelope.ToString(SaveOptions.DisableFormatting),
            Encoding.UTF8,"text/xml");
        using var response=await http.SendAsync(request,ct);
        var body=await response.Content.ReadAsStringAsync(ct);
        response.EnsureSuccessStatusCode();
        if (body.Length>8192) body=body[..8192];
        var result=XDocument.Parse(body);
        var fault=result.Descendants().FirstOrDefault(e=>e.Name.LocalName=="faultstring");
        if (fault is not null)
            throw new InvalidOperationException("Account service rejected the command: "+fault.Value[..Math.Min(120,fault.Value.Length)]);
        return result.Descendants().FirstOrDefault(e=>
            e.Name.LocalName is "result" or "executeCommandResult")?.Value
            ?? "Command accepted; no textual result returned.";
    }

    /// <summary>Remote operation always forwards bound 127.0.0.1 through a PINNED SSH session.</summary>
    public async Task<string> RunAsync(string command,
        string adminName,string adminPassword, RemoteProfile? remote,CancellationToken ct)
    {
        if (remote is null)
            return await SoapAsync(command,adminName,adminPassword,7878,ct);
        return await Task.Run(async () =>
        {
            using var ssh=new SshClient(RemoteServer.Info(remote));
            RemoteServer.Pin(ssh,remote);
            ssh.Connect();
            // The chosen local port is ephemeral, accessible ONLY on loopback.
            using var forward=new ForwardedPortLocal("127.0.0.1",0,"127.0.0.1",7878);
            ssh.AddForwardedPort(forward);
            forward.Start();
            try
            {
                return await SoapAsync(command,adminName,adminPassword,(int)forward.BoundPort,ct);
            }
            finally
            {
                forward.Stop();
            }
        },ct);
    }

    public async Task<string> CreateAsync(string username,string password,
        string adminName,string adminPassword, RemoteProfile? remote,CancellationToken ct)
    {
        ValidatePlayer(username,password);
        var result=await RunAsync("account create "+username+" "+password,
            adminName,adminPassword,remote,ct);
        // Never echo a player credential back into a UI log.
        return result.Replace(password,"[hidden]",StringComparison.Ordinal)
            +" (password never saved by launcher)";
    }

    public async Task<string> ResetPasswordAsync(string username,string newPassword,
        string adminName,string adminPassword, RemoteProfile? remote,CancellationToken ct)
    {
        ValidatePlayer(username,newPassword);
        var result=await RunAsync("account set password "+username+" "+newPassword+" "+newPassword,
            adminName,adminPassword,remote,ct);
        return result.Replace(newPassword,"[hidden]",StringComparison.Ordinal)
            +" (password never saved by launcher)";
    }

    public Task<string> ListAsync(string adminName,string adminPassword,
        RemoteProfile? remote,CancellationToken ct) =>
        RunAsync("account list",adminName,adminPassword,remote,ct);
}
