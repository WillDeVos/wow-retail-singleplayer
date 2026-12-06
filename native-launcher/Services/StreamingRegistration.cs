using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoWRetailLauncher.Services;

/// <summary>Single scoped Apollo/Sunshine app registration. Never restarts a provider,
/// edits another entry, changes streaming settings, or elevates the GUI.</summary>
public static class StreamingRegistration
{
    private const int MaxBytes = 1024 * 1024;
    private const string AppName = StreamingHostDiscovery.OwnedAppName;

    public static string DefaultPath(string provider)
    {
        if (provider is not ("Apollo" or "Sunshine"))
            throw new ArgumentException("Unsupported streaming host.", nameof(provider));
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            provider, "config", "apps.json");
    }

    public sealed record Review(string Decision, string Detail);
    public static Review ReviewJson(string json, string executable)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 20 });
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("apps", out var apps)
            || apps.ValueKind != JsonValueKind.Array)
            return new("Invalid", "Provider application list is invalid.");
        var named = 0;
        var matching = false;
        var pathElsewhere = false;
        foreach (var item in apps.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                return new("Invalid", "Provider contains an invalid entry.");
            var name = item.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String
                ? n.GetString() : null;
            var hasCmd = item.TryGetProperty("cmd", out var cmd)
                && cmd.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(cmd.GetString());
            var hasDetached = item.TryGetProperty("detached", out var detached)
                && detached.ValueKind == JsonValueKind.Array
                && detached.GetArrayLength() > 0;
            // Do not identify a row as current when another launch action is present.
            var exact = !(hasCmd && hasDetached)
                && ((hasCmd && ExactText(cmd.GetString(), executable))
                    || (hasDetached && detached.GetArrayLength() == 1
                        && detached[0].ValueKind == JsonValueKind.String
                        && ExactText(detached[0].GetString(), executable)));
            if (string.Equals(name, AppName, StringComparison.OrdinalIgnoreCase))
            {
                named++;
                matching |= exact;
            }
            else pathElsewhere |= exact;
        }
        if (named > 1) return new("Ambiguous", "Multiple same-named entries: manual review required.");
        if (named == 1) return matching
            ? new("AlreadyCurrent", "Matching launcher entry already exists.")
            : new("Stale", "Same-named entry has a different launch command. No overwrite permitted.");
        if (pathElsewhere) return new("Ambiguous",
            "Executable already registered under another name. No duplicate created.");
        return new("Missing", "Ready for one new launcher application entry.");
    }

    private static bool ExactText(string? text, string executable)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var s = text.Trim();
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"') s = s[1..^1];
        return string.Equals(s, executable, StringComparison.OrdinalIgnoreCase);
    }

    public static Review Inspect(string provider, string executable)
    {
        try
        {
            return ReviewJson(ReadBounded(DefaultPath(provider)), executable);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or JsonException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            return new("Unavailable", "Provider configuration could not be inspected.");
        }
    }

    private static string ReadBounded(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length < 2 || info.Length > MaxBytes
            || (info.Attributes & FileAttributes.ReparsePoint) != 0
            || (new DirectoryInfo(info.DirectoryName!).Attributes & FileAttributes.ReparsePoint) != 0
            || (new DirectoryInfo(info.DirectoryName!).Parent!.Attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Missing, linked or oversized provider application list.");
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var buffer = new MemoryStream();
        var data = new byte[8192];
        int n;
        while ((n = stream.Read(data, 0, data.Length)) != 0)
        {
            if (buffer.Length + n > MaxBytes)
                throw new IOException("Provider application list exceeds limit.");
            buffer.Write(data, 0, n);
        }
        return new UTF8Encoding(false, true).GetString(buffer.ToArray());
    }

    // Only called from the separately UAC-elevated SAME launcher executable.
    // 0=registered, 10=already current, nonzero otherwise.
    public static int ApplyForCurrentProcess(string provider)
    {
        if (LauncherRuntimeChannel.IsRp6PortableQa) return 8;
        if (provider is not ("Apollo" or "Sunshine")) return 2;
        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)
            || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || (File.GetAttributes(exe) & FileAttributes.ReparsePoint) != 0)
            return 3;
        try
        {
            var path = DefaultPath(provider);
            var original = ReadBounded(path);
            var review = ReviewJson(original, exe);
            if (review.Decision == "AlreadyCurrent") return 10;
            if (review.Decision != "Missing") return 4;

            var root = JsonNode.Parse(original, new JsonNodeOptions { PropertyNameCaseInsensitive = false },
                new JsonDocumentOptions { MaxDepth = 20 })?.AsObject();
            var apps = root?["apps"] as JsonArray;
            if (apps == null) return 4;
            var app = new JsonObject
            {
                ["name"] = AppName,
                ["cmd"] = "\"" + exe + "\"",
                ["working-dir"] = Path.GetDirectoryName(exe),
                ["elevated"] = false,
                ["auto-detach"] = false,
                ["wait-all"] = false
            };
            if (provider == "Apollo")
            {
                app["uuid"] = Guid.NewGuid().ToString("D");
                app["virtual-display"] = true;
            }
            apps.Add(app);
            var serialized = root!.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            if (Encoding.UTF8.GetByteCount(serialized) > MaxBytes) return 5;

            // Fail closed on concurrent changes, preserve independent provider apps and
            // recoverable original bytes. File.Replace is an NTFS atomic replacement.
            var dir = Path.GetDirectoryName(path)!;
            var nonce = Guid.NewGuid().ToString("N");
            var staging = Path.Combine(dir, ".wowrs-registration-" + nonce + ".tmp");
            var backup = Path.Combine(dir, "apps.json.wowrs-backup-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss")
                + "-" + nonce + ".bak");
            try
            {
                using (var stream = new FileStream(staging, FileMode.CreateNew, FileAccess.Write,
                    FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    var bytes = new UTF8Encoding(false).GetBytes(serialized);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }
                if (!string.Equals(ReadBounded(path), original, StringComparison.Ordinal))
                    return 6;
                File.Replace(staging, path, backup, ignoreMetadataErrors: false);
                return 0;
            }
            finally
            {
                if (File.Exists(staging)) File.Delete(staging);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
            or JsonException or ArgumentException or InvalidOperationException
            or NotSupportedException)
        {
            return 7;
        }
    }

    public static Process StartElevated(string provider)
    {
        if (provider is not ("Apollo" or "Sunshine"))
            throw new ArgumentException("Unsupported streaming provider.", nameof(provider));
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
            throw new InvalidOperationException("Launcher executable is not available.");
        var start = new ProcessStartInfo(exe)
        {
            UseShellExecute = true,
            Verb = "runas",
            WorkingDirectory = Path.GetDirectoryName(exe)!
        };
        start.ArgumentList.Add("--register-streaming-provider");
        start.ArgumentList.Add(provider);
        return Process.Start(start) ??
            throw new InvalidOperationException("UAC approval process could not be started.");
    }
}
