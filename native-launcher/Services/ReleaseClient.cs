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

    // The native WPF single-file launcher is currently ~147 MB. Refuse an
    // implausibly large GitHub asset before displaying an update or fetching it.
    public const long MaxNativeLauncherAssetBytes = 512L * 1024 * 1024;
    public const long MinNativeLauncherAssetBytes = 1_000_000;

    public static bool IsReasonableNativeLauncherSize(long bytes) =>
        bytes >= MinNativeLauncherAssetBytes && bytes <= MaxNativeLauncherAssetBytes;

    // A previous SHA-verified private download is reused only when its byte
    // length ALSO agrees with the current published asset metadata. A stale
    // cached file must not bypass the same size contract as a fresh stream.
    public static bool CachedAssetMatchesMetadata(long savedBytes,long declaredBytes) =>
        savedBytes >= 0 && (declaredBytes<=0 || savedBytes==declaredBytes);

    // Pure and overflow-safe stream guard. The original size is supplied by
    // the same GitHub release metadata selected by the native update button.
    public static bool FitsDeclaredDownloadSize(long alreadyWritten,int nextBytes,long expectedBytes) =>
        expectedBytes > 0 && alreadyWritten >= 0 && nextBytes > 0 &&
        alreadyWritten <= expectedBytes && nextBytes <= expectedBytes-alreadyWritten;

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
           ||!IsReasonableNativeLauncherSize(asset.Size) ||asset.Sha256 is null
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

    // A successful HTTP response with no eligible update is not proof
    // that the installed launcher is current. Explain the checked feed only.
    public static string DescribeUnavailableNativeUpdate(
        IReadOnlyList<ProjectRelease> releases,string installedVersion)
    {
        if(releases.Count==0)
            return "The checked GitHub release feed is empty. No launcher update can be verified; retry later.";
        var newer=releases.Where(r=>SelfUpdater.IsNewerNativePreview(r.Tag,installedVersion))
            .OrderByDescending(r=>SelfUpdater.NativePreviewVersion(r.Tag)).FirstOrDefault();
        if(newer is not null)
            return "No newer checksum-backed native launcher is published than "+installedVersion+". "
                +"A newer native release "+newer.Tag+" is visible but its Windows executable or SHA-256 metadata is missing or invalid. "
                +"No installation is permitted. Retry after the publisher corrects the release.";
        return "No newer checksum-backed native launcher is published than "+installedVersion
            +" in the checked release feed. This does not verify the installed executable.";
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
        IProgress<double>? percent, CancellationToken ct,
        string? cacheDirectory=null,string? originalClientRoot=null,
        string? selectedClientRoot=null)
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
        // Even a direct call bypassing FindLatestNativeUpdate may not stage a
        // malformed or oversized native launcher. No installation occurs here.
        if(asset.Name.Equals("WoW-Retail-Singleplayer-Native-win-x64.exe",
               StringComparison.OrdinalIgnoreCase) &&
           !IsReasonableNativeLauncherSize(asset.Size))
            throw new InvalidOperationException("Native launcher release size is outside the safe update bounds.");
        // Native self-updates stay in their separately protected staging path;
        // SelfUpdater.Begin accepts ONLY that location. Shared cache is for
        // reusable, checksum-verified components, not installed executables.
        var native=asset.Name.Equals("WoW-Retail-Singleplayer-Native-win-x64.exe",
            StringComparison.OrdinalIgnoreCase);
        var useShared=!native && !string.IsNullOrWhiteSpace(cacheDirectory);
        string final;
        if (useShared)
        {
            // A hash-verified cache hit must not reserve space for a second copy.
            var root=ClientCachePolicy.PreparePrivateRoot(cacheDirectory!,0,
                originalClientRoot,selectedClientRoot);
            final=ClientCachePolicy.PackagePath(root,asset.Sha256!,asset.Name);
        }
        else
        {
            final=Path.Combine(LocalSettings.Home,"packages",releaseTag,asset.Name);
        }
        var stage=Path.GetDirectoryName(final)!;
        if (useShared) ClientCachePolicy.CheckStageAncestors(stage);
        Directory.CreateDirectory(stage);
        if (useShared) ClientCachePolicy.CheckStageAncestors(stage);
        var temp=final+".part";
        if (useShared && (new[]{final,temp}).Any(f=>
            File.Exists(f) && (new FileInfo(f).Attributes&FileAttributes.ReparsePoint)!=0))
            throw new InvalidOperationException("Linked cache files are not allowed.");
        if (File.Exists(final))
        {
            await using var saved=new FileStream(final,FileMode.Open,FileAccess.Read,
                FileShare.Read,1024*1024,FileOptions.Asynchronous|FileOptions.SequentialScan);
            var existing=Convert.ToHexString(await SHA256.HashDataAsync(saved,ct));
            if (existing.Equals(asset.Sha256,StringComparison.OrdinalIgnoreCase)
                &&CachedAssetMatchesMetadata(saved.Length,asset.Size))
                return final;
            throw new InvalidOperationException("A cached asset has different size or SHA-256 metadata; will not overwrite.");
        }
        // Enforce the full incoming byte estimate only on an actual cache MISS.
        // Reusing a SHA-verified existing file consumes no duplicate space.
        if (useShared) ClientCachePolicy.Inspect(cacheDirectory!,asset.Size>0?asset.Size:0,
            originalClientRoot,selectedClientRoot);
        if (File.Exists(temp)) File.Delete(temp); // Only previous private incomplete download.
        try
        {
            using var response=await Http.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,ct);
            response.EnsureSuccessStatusCode();
            // Reject a contradicted Content-Length before any bytes are staged;
            // chunked/missing headers are still protected in the copy loop.
            if(asset.Size>0 && response.Content.Headers.ContentLength is long declared &&
               declared!=asset.Size)
                throw new InvalidOperationException("GitHub release Content-Length disagrees with its verified metadata.");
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
                    // Crucially refuse excess bytes BEFORE writing to disk,
                    // instead of discovering a wrong size only after EOF.
                    if(asset.Size>0 && !FitsDeclaredDownloadSize(total,count,asset.Size))
                        throw new InvalidOperationException("GitHub release exceeded its declared byte length.");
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
