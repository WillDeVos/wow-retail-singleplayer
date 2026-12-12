using System.Diagnostics;
using System.Security.Cryptography;
using System.Net;
using System.Text;

namespace WoWRetailLauncher.Services;

public sealed class HistoricalClientPlanner
{
    // Independent earlier executable acquisition receipt (R241), not derived
    // from the file being admitted by this code.
    public const string WowEncodingKey="60ac6419c54cc2e5843c5733c007c2a6";
    public const string WowSha256="75eaa7d66a4b02019d120cd9de4f6ed441a137a3289d49db95610c0349b4a11c";
    public const long WowBytes=80_210_640;
    public sealed record Receipt(TactManifestReader.DownloadSummary Download,int InstallEntries,
        string[] WowTags,string EncodingKey,long EncodedBytes,string Source,string ExecutablePath,
        string ExecutableSha256,bool Reused,int ArchiveCount,HistoricalBulkAcquisition.Budget Budget);
    private readonly HistoricalCdnCache _cache;
    private readonly string _selected;
    private readonly string?[] _protected;
    public HistoricalClientPlanner(string selected,params string?[] protectedRoots)
    {
        _selected=selected;_protected=protectedRoots;_cache=new(selected,protectedRoots);
    }
    internal static Dictionary<string,string[]> Config(string text)
    {
        var map=new Dictionary<string,string[]>(StringComparer.Ordinal);
        foreach(var raw in text.Split('\n'))
        {
            string line=raw.Trim();if(line.Length==0||line.StartsWith('#'))continue;
            int eq=line.IndexOf('=');if(eq<1)throw new InvalidDataException("Malformed CDN config.");
            if(!map.TryAdd(line[..eq].Trim(),line[(eq+1)..].Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries)))
                throw new InvalidDataException("Duplicate CDN field.");
        }
        return map;
    }
    private static string Digest(string path)
    {
        using var f=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(f)).ToLowerInvariant();
    }
    // R241 TACTTool logs the EKey passed to OpenFileByEKey, not the
    // install-manifest CKey. Resolve CKey -> EKey through the verified EN table.
    // Preserve the actual independent SHA-256 and exact decoded-size pin.
    internal static TactManifestReader.InstallEntry SelectPinnedExecutable(
        TactManifestReader.InstallManifest install,
        Func<string,TactManifestReader.EncodingMatch> lookup)
    {
        var named=install.Entries.Where(x=>x.Name.Split('/').Last()
            .Equals("Wow.exe",StringComparison.OrdinalIgnoreCase)).ToArray();
        var matches=new List<TactManifestReader.InstallEntry>();
        foreach(var entry in named.Where(x=>x.Bytes==WowBytes))
        {
            var resolved=lookup(entry.ContentKey);
            if(resolved.DecodedBytes==WowBytes&&resolved.Keys.Contains(WowEncodingKey,StringComparer.OrdinalIgnoreCase))
                matches.Add(entry);
        }
        // Identical content may have multiple region/path records, but a
        // different content identity must never be accepted as equivalent.
        if(matches.Select(x=>x.ContentKey).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=1)
            throw new InvalidDataException("Pinned Wow.exe encoding identity not uniquely resolved from install and encoding manifests.");
        return matches.OrderByDescending(x=>install.Tags.Any(t=>t.Type==4&&
            t.Name.Equals("US",StringComparison.OrdinalIgnoreCase)&&t.Contains(x.Index)))
            .ThenBy(x=>x.Index).First();
    }

    // Shared pinned metadata for explicit bulk/CI callers. No full download.
    public async Task<(TactManifestReader.DownloadInventory Inventory,Dictionary<string,string[]> Config)>
        ReadBulkInputsAsync(CancellationToken ct)
    {
        var build=await _cache.AcquireConfigAsync(HistoricalCdnCache.BuildConfig,ct);
        var cdn=await _cache.AcquireConfigAsync(HistoricalCdnCache.CdnConfig,ct);
        var spec=HistoricalCdnCache.ParsePinnedMetadata(await File.ReadAllTextAsync(build.Path,ct))
            .Single(x=>x.Name=="download");
        var data=await _cache.AcquireEncodedAsync(spec,null,ct);
        var inventory=TactManifestReader.ReadDownloadInventory(HistoricalCdnCache.DecodeVerified(data.Path,spec));
        return (inventory,Config(await File.ReadAllTextAsync(cdn.Path,ct)));
    }
    public async Task<Receipt> PrepareAsync(IProgress<string>? progress,CancellationToken ct)
    {
        progress?.Report("Reading pinned build and CDN configuration");
        var build=await _cache.AcquireConfigAsync(HistoricalCdnCache.BuildConfig,ct);
        var cdn=await _cache.AcquireConfigAsync(HistoricalCdnCache.CdnConfig,ct);
        var config=Config(await File.ReadAllTextAsync(cdn.Path,ct));
        var meta=HistoricalCdnCache.ParsePinnedMetadata(await File.ReadAllTextAsync(build.Path,ct));
        async Task<byte[]> Decode(string name)
        {
            ct.ThrowIfCancellationRequested();
            var spec=meta.Single(x=>x.Name==name);
            var got=await _cache.AcquireEncodedAsync(spec,(bytes,total,reused)=>
                progress?.Report($"{name}: {bytes:N0}/{total:N0} bytes"+(reused?" (cache hit)":"")),ct);
            return HistoricalCdnCache.DecodeVerified(got.Path,spec);
        }
        var install=TactManifestReader.ParseInstall(await Decode("install"));
        progress?.Report("Resolving executable content key in encoding table");
        var encoding=await Decode("encoding");
        var wow=SelectPinnedExecutable(install,key=>TactManifestReader.LookupContent(encoding,key));
        string[] tags=install.Tags.Where(t=>t.Contains(wow.Index)).Select(t=>$"{t.Type}:{t.Name}").ToArray();
        var match=new TactManifestReader.EncodingMatch(wow.Bytes,new[]{WowEncodingKey});
        progress?.Report("Parsing historical download manifest");
        var inventory=TactManifestReader.ReadDownloadInventory(await Decode("download"));
        var download=inventory.Summary;
        var archives=config["archives"];var sizes=config["archives-index-size"];
        if(archives.Length==0||archives.Length!=sizes.Length||archives.Length>5000)
            throw new InvalidDataException("Invalid archive list.");
        var looseKey=config["file-index"].Single();
        long looseBytes=long.Parse(config["file-index-size"].Single(),System.Globalization.CultureInfo.InvariantCulture);
        var loose=await _cache.AcquireIndexAsync(looseKey,looseBytes,ct);
        var looseData=await File.ReadAllBytesAsync(loose.Path,ct);
        var looseInfo=TactManifestReader.ValidateIndex(looseData,looseKey);
        if(looseInfo.OffsetBytes!=0)throw new InvalidDataException("Loose file index has archive offsets.");
        HistoricalCdnCache.ObjectSpec? chosen=null;
        foreach(var ekey in match.Keys)
        {
            var bytes=TactManifestReader.LookupEncodedSize(encoding,ekey);
            var item=TactManifestReader.FindIndexEntry(looseData,looseInfo,ekey);
            if(item is not null&&item.Size==bytes)
            {
                chosen=new("Wow.exe",ekey,bytes,wow.ContentKey,wow.Bytes);
                break;
            }
        }
        if(chosen is null)
        {
            // Search verified archive indexes only if the loose index does not
            // resolve an encoding. Each cached index is independently checked.
            for(int i=0;i<archives.Length&&chosen is null;i++)
            {
                ct.ThrowIfCancellationRequested();
                if(i%20==0)progress?.Report($"Resolving archive location {i+1}/{archives.Length}");
                var key=archives[i];
                var ix=await _cache.AcquireIndexAsync(key,long.Parse(sizes[i],
                    System.Globalization.CultureInfo.InvariantCulture),ct);
                var data=await File.ReadAllBytesAsync(ix.Path,ct);
                var info=TactManifestReader.ValidateIndex(data,key);
                if(info.OffsetBytes!=4)throw new InvalidDataException("Unexpected archive index type.");
                foreach(var ekey in match.Keys)
                {
                    var item=TactManifestReader.FindIndexEntry(data,info,ekey);
                    if(item is not null&&item.Size==TactManifestReader.LookupEncodedSize(encoding,ekey))
                    {
                        chosen=new("Wow.exe",ekey,item.Size,wow.ContentKey,wow.Bytes,key,item.Offset);
                        break;
                    }
                }
            }
        }
        if(chosen is null)throw new InvalidDataException("No verified index location for pinned executable.");
        // No guessed loose-file fallback and no arbitrary URL. Exact source
        // comes from the authenticated file/encoding/index records.
        var encoded=await _cache.AcquireEncodedAsync(chosen,(bytes,total,reused)=>
            progress?.Report($"Wow.exe encoded: {bytes:N0}/{total:N0}"+(reused?" (cache hit)":"")),ct);
        // Keep the decoded executable in the isolated selected cache. This is
        // not an installation directory, no executable is launched.
        var privateRoot=ClientCachePolicy.PreparePrivateRoot(_selected,0,_protected);
        var dir=Path.Combine(privateRoot,"verified-executables",WowSha256);
        ClientCachePolicy.CheckStageAncestors(dir);
        Directory.CreateDirectory(dir);ClientCachePolicy.CheckStageAncestors(dir);
        var final=Path.Combine(dir,"Wow.exe");
        var tmp=final+"."+Guid.NewGuid().ToString("N")+".part";
        bool reused=File.Exists(final);
        void ValidateExe(string path)
        {
            var info=new FileInfo(path);
            if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Length!=WowBytes||Digest(path)!=WowSha256)
                throw new InvalidDataException("Exact independently pinned executable SHA-256 mismatch.");
            if(FileVersionInfo.GetVersionInfo(path).FileVersion!=HistoricalCdnCache.RequiredVersion)
                throw new InvalidDataException("Executable embedded version mismatch.");
        }
        if(reused)ValidateExe(final);
        else
        {
            ClientCachePolicy.Inspect(_selected,WowBytes,_protected);
            try
            {
                using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    HistoricalCdnCache.ValidateEncoded(encoded.Path,chosen,output);
                    output.Flush(true);
                }
                ct.ThrowIfCancellationRequested();
                ValidateExe(tmp);
                File.Move(tmp,final);
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        var budget=new HistoricalBulkAcquisition(_selected,_protected).Review(inventory,config,ct);
        return new(download,install.Entries.Count,tags,chosen.EncodingKey,chosen.EncodedBytes,
            chosen.ArchiveKey is null?"loose-file-index":"archive-index",final,WowSha256,reused,archives.Length,budget);
    }
}
