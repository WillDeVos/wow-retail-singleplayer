using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

// Discovery metadata is not proof of CDN availability, signature, installation
// completeness or TrinityCore support. Game data still comes only from the
// existing fixed Blizzard CDN cache and content-identity validation.
public static class RetailVersionCatalog
{
    public sealed record Build(string Version,string BuildConfig,string CdnConfig)
    {
        public bool ValidatedPipeline=>Version==HistoricalCdnCache.RequiredVersion&&
            BuildConfig==HistoricalCdnCache.BuildConfig&&CdnConfig==HistoricalCdnCache.CdnConfig;
        public string Display=>Version+(ValidatedPipeline?"   • Server-required / download test":
            "   • Metadata check only")+"   ["+BuildConfig[..8]+"]";
    }
    public static Build Required=>new(HistoricalCdnCache.RequiredVersion,HistoricalCdnCache.BuildConfig,HistoricalCdnCache.CdnConfig);
    private static readonly Regex Key=new("^[0-9a-fA-F]{32}$",RegexOptions.Compiled);
    private static readonly Regex ExactVersion=new(@"^[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,9}$",RegexOptions.Compiled);
    private static readonly HttpClient Http=new(new HttpClientHandler{AllowAutoRedirect=false,
        AutomaticDecompression=DecompressionMethods.None}){Timeout=TimeSpan.FromSeconds(35)};
    public sealed record Discovery(IReadOnlyList<Build> Builds,string Status);
    public static IReadOnlyList<Build> Parse(byte[] data)
    {
        using var doc=JsonDocument.Parse(data,new JsonDocumentOptions{MaxDepth=20});
        if(doc.RootElement.ValueKind!=JsonValueKind.Object||
            !doc.RootElement.TryGetProperty("wow",out var entries)||entries.ValueKind!=JsonValueKind.Array||
            entries.GetArrayLength()>100_000)throw new InvalidDataException("Unexpected Retail catalog format.");
        var found=new HashSet<Build>{Required};
        string? Read(JsonElement item,string key)=>item.ValueKind==JsonValueKind.Object&&item.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString():null;
        foreach(var item in entries.EnumerateArray())
        {
            string? version=Read(item,"version"),build=Read(item,"build_config"),cdn=Read(item,"cdn_config");
            if(version is null||!ExactVersion.IsMatch(version)||!System.Version.TryParse(version,out _)||
                build is null||!Key.IsMatch(build)||cdn is null||!Key.IsMatch(cdn))continue;
            // Keep the independently pinned exact required profile; discovery
            // cannot replace it or silently substitute another hash pair.
            if(version==HistoricalCdnCache.RequiredVersion)continue;
            if(Read(item,"product") is string product&&product!="wow")continue;
            found.Add(new(version,build.ToLowerInvariant(),cdn.ToLowerInvariant()));
        }
        return found.OrderByDescending(x=>x.ValidatedPipeline)
            .ThenByDescending(x=>System.Version.Parse(x.Version)).ThenBy(x=>x.BuildConfig,StringComparer.Ordinal)
            .ThenBy(x=>x.CdnConfig,StringComparer.Ordinal).ToArray();
    }
    public static async Task<Discovery> DiscoverAsync(CancellationToken ct)
    {
        try
        {
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://wago.tools/api/builds");
            request.Headers.Accept.ParseAdd("application/json");
            request.Headers.UserAgent.ParseAdd("WoW-Retail-Singleplayer/1.0");
            using var response=await Http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
            response.EnsureSuccessStatusCode();
            const int limit=32*1024*1024;
            if(response.Content.Headers.ContentLength>limit)throw new InvalidDataException("Catalog exceeds limit.");
            using var input=await response.Content.ReadAsStreamAsync(ct);
            using var output=new MemoryStream();byte[] buffer=new byte[65536];int n;
            while((n=await input.ReadAsync(buffer,ct))>0)
            {
                if(output.Length+n>limit)throw new InvalidDataException("Catalog exceeds limit.");
                output.Write(buffer,0,n);
            }
            var builds=Parse(output.ToArray());
            return new(builds,$"{builds.Count:N0} Retail build profiles. Select exact version/hash. Availability must be checked.");
        }
        catch(Exception ex) when(!ct.IsCancellationRequested&&(ex is HttpRequestException or IOException or JsonException or OperationCanceledException))
        {return new(new[]{Required},"Historical catalog unavailable. The verified server-required profile is still available.");}
    }
    // Probe the chosen version, not the current/latest build. The config
    // must independently identify the selected version before any metadata
    // acquisition. No generic full install eligibility is inferred.
    public static async Task<(int Manifests,long Bytes)> ProbeAsync(Build build,string selected,
        string?[] protectedRoots,IProgress<string>? progress,CancellationToken ct)
    {
        var cache=new HistoricalCdnCache(selected,protectedRoots);
        var config=await cache.AcquireConfigAsync(build.BuildConfig,ct);
        var cdn=await cache.AcquireConfigAsync(build.CdnConfig,ct);
        var specs=HistoricalCdnCache.ParseMetadataForVersion(await File.ReadAllTextAsync(config.Path,ct),build.Version);
        long bytes=checked(config.Bytes+cdn.Bytes);
        foreach(var spec in specs)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report("Checking "+build.Version+" · "+spec.Name);
            var result=await cache.AcquireEncodedAsync(spec,null,ct);
            bytes=checked(bytes+result.Bytes);
        }
        return (specs.Count,bytes);
    }
}
