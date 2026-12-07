using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

public sealed class ReleaseClient
{
    private static readonly HttpClient Http = new() {
        Timeout = TimeSpan.FromSeconds(30)
    };
    static ReleaseClient()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("WoW-Retail-Singleplayer-native-launcher/0.2");
        Http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    }
    private const string ApiRoot = "https://api.github.com/repos/WillDeVos/wow-retail-singleplayer";
    private static readonly Regex ShaPattern=new("^[a-fA-F0-9]{64}$",RegexOptions.Compiled);
    private static readonly Regex SafeFileName = new("^[a-zA-Z0-9._-]{1,160}$",RegexOptions.Compiled);

    public static string ComponentOf(string name)
    {
        var lower = name.ToLowerInvariant();
        if (lower.Contains("launcher") || lower.EndsWith(".exe") && lower.StartsWith("wow-retail"))
            return "Launcher";
        if (lower.Contains("extractor") || lower.Contains("mapextract")) return "Extractors";
        if (lower.Contains("worldserver") || lower.Contains("bnetserver") || lower.Contains("server-runtime"))
            return "Server";
        if (lower.Contains("addon") || lower.Contains("consoleport") || lower.Contains("tomtom"))
            return "Addons";
        if (lower.Contains("database") || lower.Contains("migration") || lower.Contains("tdb"))
            return "Database";
        if (lower.Contains("config")) return "Configuration";
        if (lower.Contains("sha256") || lower.Contains("manifest")) return "Checksums";
        return "Other";
    }

    public static string PlatformOf(string name)
    {
        var lower=name.ToLowerInvariant();
        if (lower.Contains("ubuntu") || lower.Contains("linux")) return "Linux";
        if (lower.Contains("windows") || lower.EndsWith(".exe") || lower.Contains("win-x64"))
            return "Windows";
        return "Universal";
    }

    /// <summary>
    /// Only recommend a strictly newer, exact-name native Windows executable with GitHub
    /// asset SHA-256 metadata. Source-only, Python and unverified assets never qualify.
    /// </summary>
    // Before even showing an update, require the same trusted URL and
    // checksum-backed executable contract that DownloadVerifiedAsync enforces.
    // A plausible filename alone is not proof of an installable native EXE.
    public static bool IsExactNativeUpdateAsset(ProjectRelease release,ReleaseAsset asset)
    {
        const string filename="WoW-Retail-Singleplayer-Native-win-x64.exe";
        if(!string.Equals(asset.Name,filename,StringComparison.OrdinalIgnoreCase)
           ||asset.Platform!="Windows" || asset.Component!="Launcher"
           ||asset.Size<1_000_000 ||asset.Sha256 is null
           ||!ShaPattern.IsMatch(asset.Sha256)
           ||!Uri.TryCreate(asset.Url,UriKind.Absolute,out var url)
           ||url.Scheme!="https" ||url.Host!="github.com"
           ||url.Query.Length!=0 ||url.Fragment.Length!=0)
            return false;
        return url.AbsolutePath.Equals(
            "/WillDeVos/wow-retail-singleplayer/releases/download/"
                +Uri.EscapeDataString(release.Tag)+"/"+filename,
            StringComparison.OrdinalIgnoreCase);
    }

    public static NativeLauncherUpdate? FindLatestNativeUpdate(
        IEnumerable<ProjectRelease> releases,string installedVersion)
    {
        return releases
            .Where(r=>SelfUpdater.IsNewerNativePreview(r.Tag,installedVersion))
            .OrderByDescending(r=>SelfUpdater.NativePreviewVersion(r.Tag))
            .Select(r=>new NativeLauncherUpdate(r,r.Assets.FirstOrDefault(a=>
                IsExactNativeUpdateAsset(r,a))!))
            .FirstOrDefault(candidate=>candidate.Asset is not null);
    }

    public static string DescribePublishedComponents(IEnumerable<ProjectRelease> releases)
    {
        var components=new [] { "Server", "Extractors", "Addons", "Database", "Configuration" };
        var available=releases.SelectMany(r=>r.Assets)
            .Where(a=>a.Sha256 is not null && ShaPattern.IsMatch(a.Sha256))
            .Select(a=>a.Component).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var published=components.Where(available.Contains).ToArray();
        return published.Length>0
            ?"Verified published components: "+string.Join(", ",published)+"."
            :"No verified server, extractor, addon or database packages published yet.";
    }

    public async Task<IReadOnlyList<ProjectRelease>> GetReleasesAsync(CancellationToken ct)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,ApiRoot+"/releases?per_page=25");
        using var response=await Http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        response.EnsureSuccessStatusCode();
        await using var stream=await response.Content.ReadAsStreamAsync(ct);
        using var json=await JsonDocument.ParseAsync(stream,cancellationToken:ct);
        var releases=new List<ProjectRelease>();
        foreach(var element in json.RootElement.EnumerateArray())
        {
            if (element.TryGetProperty("draft",out var draft) && draft.GetBoolean()) continue;
            var tag=element.GetProperty("tag_name").GetString()??"";
            var title=element.GetProperty("name").GetString()??tag;
            var published=element.TryGetProperty("published_at",out var date) &&
                         date.ValueKind==JsonValueKind.String &&
                         DateTimeOffset.TryParse(date.GetString(),out var parsed)
                         ?parsed:DateTimeOffset.MinValue;
            var assets=new List<ReleaseAsset>();
            if (element.TryGetProperty("assets",out var collection))
            foreach(var asset in collection.EnumerateArray())
            {
                var name=asset.GetProperty("name").GetString()??"";
                if (!SafeFileName.IsMatch(name)) continue;
                var url=asset.GetProperty("browser_download_url").GetString()??"";
                if (!Uri.TryCreate(url,UriKind.Absolute,out var link)
                    || link.Scheme!="https" || link.Host!="github.com"
                    || !link.AbsolutePath.StartsWith("/WillDeVos/wow-retail-singleplayer/releases/download/",
                         StringComparison.OrdinalIgnoreCase))
                    continue;
                var digest=asset.TryGetProperty("digest",out var hash)
                    ?hash.GetString():null;
                var sha=digest?.StartsWith("sha256:",StringComparison.OrdinalIgnoreCase)==true
                    ?digest[7..]:null;
                if (sha is not null && !ShaPattern.IsMatch(sha)) sha=null;
                assets.Add(new ReleaseAsset(name,asset.GetProperty("size").GetInt64(),
                    url,sha,ComponentOf(name),PlatformOf(name)));
            }
            releases.Add(new ProjectRelease(tag,title,
                element.GetProperty("prerelease").GetBoolean(),published,
                element.GetProperty("html_url").GetString()??"",assets));
        }
        return releases;
    }

    public async Task<string> DownloadVerifiedAsync(
        ReleaseAsset asset, string releaseTag,
        IProgress<double>? percent, CancellationToken ct)
    {
        if (!SafeFileName.IsMatch(asset.Name) || !SafeFileName.IsMatch(releaseTag)
            || asset.Name.Contains("..",StringComparison.Ordinal)
            || releaseTag.Contains("..",StringComparison.Ordinal)
            || !Uri.TryCreate(asset.Url,UriKind.Absolute,out var uri)
            || uri.Scheme!="https" || uri.Host!="github.com"
            || !uri.AbsolutePath.Equals(
                "/WillDeVos/wow-retail-singleplayer/releases/download/"
                  +Uri.EscapeDataString(releaseTag)+"/"+Uri.EscapeDataString(asset.Name),
                StringComparison.OrdinalIgnoreCase)
            || asset.Sha256 is null || !ShaPattern.IsMatch(asset.Sha256))
            throw new InvalidOperationException("The selected release asset lacks trusted GitHub SHA-256 provenance.");
        var stage=Path.Combine(LocalSettings.Home,"packages",releaseTag);
        Directory.CreateDirectory(stage);
        var final=Path.Combine(stage,asset.Name);
        var temp=final+".part";
        if (File.Exists(final))
        {
            await using var saved=new FileStream(final,FileMode.Open,FileAccess.Read,
                FileShare.Read,1024*1024,FileOptions.Asynchronous|FileOptions.SequentialScan);
            var existing=Convert.ToHexString(await SHA256.HashDataAsync(saved,ct));
            if (existing.Equals(asset.Sha256,StringComparison.OrdinalIgnoreCase))
                return final;
            throw new InvalidOperationException("An existing file has a different SHA-256; will not overwrite.");
        }
        if (File.Exists(temp)) File.Delete(temp); // Only previous private incomplete download.
        try
        {
            using var response=await Http.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,ct);
            response.EnsureSuccessStatusCode();
            await using var remote=await response.Content.ReadAsStreamAsync(ct);
            await using(var local=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,
                FileShare.None,1024*1024,true))
            {
                var buffer=new byte[1024*1024];
                long total=0;
                int count;
                using var sha=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                while ((count=await remote.ReadAsync(buffer,ct))!=0)
                {
                    await local.WriteAsync(buffer.AsMemory(0,count),ct);
                    sha.AppendData(buffer,0,count);
                    total+=count;
                    percent?.Report(asset.Size>0?Math.Min(100.0,100.0*total/asset.Size):0);
                }
                await local.FlushAsync(ct);
                var hash=Convert.ToHexString(sha.GetHashAndReset());
                if (asset.Size>0 && total!=asset.Size ||
                    !hash.Equals(asset.Sha256,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("GitHub release asset size or SHA-256 mismatch.");
            }
            File.Move(temp,final);
            return final;
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }
    }
}
