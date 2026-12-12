using System.Collections.Concurrent;
using System.Globalization;

namespace WoWRetailLauncher.Services;

// Actual bulk inventory/source resolver for the conservative pinned Windows
// x64/enUS candidate. No automatic full download is invoked by the UI or CI.
// Full acquisition remains explicit, and never marks cache files playable.
public sealed class HistoricalBulkAcquisition
{
    public sealed record Budget(int ManifestObjects,int UniqueObjects,long ManifestBytes,
        long UniqueEncodedBytes,int VerifiedCachedObjects,long VerifiedCachedBytes,long MissingEncodedBytes,
        long MaximumArchiveIndexBytes,long MinimumCascRecordBytes);
    public sealed record Source(Guid Key,long Bytes,string? Archive,long Offset)
    {
        public string EncodingKey=>Convert.ToHexString(Key.ToByteArray()).ToLowerInvariant();
    }
    public sealed record Catalog(Budget Budget,IReadOnlyList<Source> Sources,int Unresolved);
    public sealed record Sample(string EncodingKey,string Archive,long Offset,long Bytes,string Sha256,bool Reused);
    private readonly HistoricalCdnCache cache;
    private readonly string selected;
    private readonly string?[] protectedRoots;
    public HistoricalBulkAcquisition(string selected,params string?[] protectedRoots)
    {
        this.selected=selected;this.protectedRoots=protectedRoots;cache=new(selected,protectedRoots);
    }
    private sealed record ArchiveIndex(string Key,long Bytes,bool Loose);
    private static ArchiveIndex[] Indexes(IReadOnlyDictionary<string,string[]> config)
    {
        string[] archives=config["archives"],sizes=config["archives-index-size"];
        if(archives.Length==0||archives.Length>5000||archives.Length!=sizes.Length)
            throw new InvalidDataException("Invalid pinned CDN archive catalog.");
        var list=new List<ArchiveIndex>(archives.Length+1)
        {new(config["file-index"].Single(),long.Parse(config["file-index-size"].Single(),CultureInfo.InvariantCulture),true)};
        for(int i=0;i<archives.Length;i++)
            list.Add(new(archives[i],long.Parse(sizes[i],CultureInfo.InvariantCulture),false));
        if(list.Any(x=>x.Bytes<=0||x.Bytes>512L*1024*1024)||
            list.Select(x=>x.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=list.Count)
            throw new InvalidDataException("Invalid or duplicate archive index metadata.");
        return list.ToArray();
    }
    public Budget Review(TactManifestReader.DownloadInventory inventory,
        IReadOnlyDictionary<string,string[]> config,CancellationToken ct=default)
    {
        var cached=cache.ReviewVerifiedDataCache(inventory.Objects,ct);
        return new(inventory.Summary.SelectedEntries,inventory.Objects.Count,inventory.Summary.SelectedBytes,
            inventory.UniqueBytes,cached.Objects,cached.Bytes,
            checked(inventory.UniqueBytes-cached.Bytes),Indexes(config).Sum(x=>x.Bytes),
            checked(inventory.UniqueBytes+30L*inventory.Objects.Count));
    }
    private async Task<(byte[] Data,TactManifestReader.IndexInfo Info)> ReadIndex(ArchiveIndex index,CancellationToken ct)
    {
        var got=await cache.AcquireIndexAsync(index.Key,index.Bytes,ct);
        var bytes=await File.ReadAllBytesAsync(got.Path,ct);
        var info=TactManifestReader.ValidateIndex(bytes,index.Key);
        if(info.OffsetBytes!=(index.Loose?0:4))
            throw new InvalidDataException("Unexpected CDN archive-index offset format.");
        return (bytes,info);
    }
    public async Task<Sample> AcquireArchiveSampleAsync(TactManifestReader.DownloadInventory inventory,
        IReadOnlyDictionary<string,string[]> config,CancellationToken ct=default)
    {
        // Bounded live CI evidence of actual ranged archive data (not a loose
        // executable or synthetic HTTP response). No whole archive requested.
        foreach(var index in Indexes(config).Where(x=>!x.Loose).Take(20))
        {
            ct.ThrowIfCancellationRequested();
            var parsed=await ReadIndex(index,ct);
            foreach(var entry in TactManifestReader.EnumerateIndex(parsed.Data,parsed.Info))
            {
                if(entry.Size<9||entry.Size>2*1024*1024 ||
                    !inventory.Objects.TryGetValue(entry.Key,out long expected)||expected!=entry.Size)
                    continue;
                var source=new Source(entry.Key,entry.Size,index.Key,entry.Offset);
                var spec=new HistoricalCdnCache.ObjectSpec("archived game data",source.EncodingKey,
                    source.Bytes,ArchiveKey:source.Archive,ArchiveOffset:source.Offset);
                var first=await cache.AcquireEncodedAsync(spec,null,ct);
                var second=await cache.AcquireEncodedAsync(spec,null,ct);
                if(!second.Reused||second.Sha256!=first.Sha256)
                    throw new InvalidDataException("Archived object cache reuse failed.");
                return new(source.EncodingKey,index.Key,entry.Offset,first.Bytes,first.Sha256,true);
            }
        }
        throw new InvalidDataException("No bounded selected archive sample found in the first 20 indexes.");
    }

    // Complete source inventory, bounded parallel index reads, deduplicated EKeys.
    // Unknown/unresolved entries remain explicit; they are never silently skipped
    // by the acquisition method. This is intentionally not an automatic UI action.
    public async Task<Catalog> ResolveAllAsync(TactManifestReader.DownloadInventory inventory,
        IReadOnlyDictionary<string,string[]> config,IProgress<string>? progress,CancellationToken ct)
    {
        var indexes=Indexes(config);
        var map=new ConcurrentDictionary<Guid,Source>();
        int complete=0;
        await Parallel.ForEachAsync(indexes,new ParallelOptions { MaxDegreeOfParallelism=6,CancellationToken=ct },
            async (index,token)=>
            {
                var parsed=await ReadIndex(index,token);
                foreach(var entry in TactManifestReader.EnumerateIndex(parsed.Data,parsed.Info))
                {
                    if(!inventory.Objects.TryGetValue(entry.Key,out long bytes))continue;
                    if(entry.Size!=bytes)throw new InvalidDataException("Manifest and archive index disagree on object length.");
                    var found=new Source(entry.Key,bytes,index.Loose?null:index.Key,entry.Offset);
                    map.AddOrUpdate(entry.Key,found,(_,old)=>
                    {
                        if(old.Archive is null)return old;
                        if(found.Archive is null)return found;
                        int order=StringComparer.Ordinal.Compare(found.Archive,old.Archive);
                        return order<0 || (order==0&&found.Offset<old.Offset)?found:old;
                    });
                }
                int done=Interlocked.Increment(ref complete);
                if(done%20==0||done==indexes.Length)progress?.Report($"CDN indexes verified: {done}/{indexes.Length}");
            });
        var budget=Review(inventory,config,ct);
        var sources=map.Values.OrderBy(x=>x.Archive,StringComparer.Ordinal).ThenBy(x=>x.Offset).ToArray();
        return new(budget,sources,inventory.Objects.Count-sources.Length);
    }

    public CascSegmentAssembly.Result AssembleCachedCatalog(Catalog catalog,bool explicitlyApproved,CancellationToken ct)
    {
        if(!explicitlyApproved)throw new InvalidOperationException("Explicit assembly approval required.");
        if(catalog.Unresolved!=0||catalog.Sources.Count!=catalog.Budget.UniqueObjects)
            throw new InvalidDataException("Cannot assemble incomplete catalog.");
        var inventory=catalog.Sources.ToDictionary(x=>x.Key,x=>x.Bytes);
        var verified=cache.ReviewVerifiedDataCache(inventory,ct);
        if(verified.Objects!=inventory.Count||verified.Bytes!=catalog.Budget.UniqueEncodedBytes)
            throw new InvalidDataException("Entire catalog must already be in verified cache.");
        return CascSegmentAssembly.Write(selected,catalog.Sources,true,protectedRoots,ct);
    }

    // Explicit bulk cache acquisition. Caller must have a fully resolved catalog;
    // no actual game/client installation or execution is performed here.
    // Physical capacity includes a conservative per-object allocation allowance.
    // The logical payload is exact for this manifest candidate; actual filesystem
    // allocation and final CASC index/segment overhead are separate.
    public async Task<long> AcquireResolvedAsync(Catalog catalog,bool explicitlyApproved,
        IProgress<string>? progress,CancellationToken ct)
    {
        if(!explicitlyApproved)throw new InvalidOperationException("Explicit full-download approval required.");
        if(catalog.Unresolved!=0||catalog.Sources.Count!=catalog.Budget.UniqueObjects)
            throw new InvalidDataException("Cannot download an unresolved or incomplete catalog.");
        var expected=new Dictionary<Guid,long>();
        long total=0;
        foreach(var item in catalog.Sources)
        {
            if(item.Bytes<9||!expected.TryAdd(item.Key,item.Bytes))
                throw new InvalidDataException("Duplicate or invalid object in acquisition catalog.");
            total=checked(total+item.Bytes);
        }
        if(total!=catalog.Budget.UniqueEncodedBytes)
            throw new InvalidDataException("Acquisition catalog payload mismatch.");
        var existing=cache.ReviewVerifiedDataCache(expected,ct);
        long missing=checked(total-existing.Bytes);
        long allowance=checked((long)(expected.Count-existing.Objects)*8192);
        ClientCachePolicy.Inspect(selected,checked(missing+allowance),protectedRoots);
        long completedBytes=0;int completed=0;
        foreach(var item in catalog.Sources)
        {
            ct.ThrowIfCancellationRequested();
            var spec=new HistoricalCdnCache.ObjectSpec("historical data",item.EncodingKey,item.Bytes,
                ArchiveKey:item.Archive,ArchiveOffset:item.Offset);
            var result=await cache.AcquireEncodedAsync(spec,null,ct);
            completed++;completedBytes=checked(completedBytes+result.Bytes);
            if(completed%100==0||completed==catalog.Sources.Count)
                progress?.Report($"Verified {completed:N0}/{catalog.Sources.Count:N0} objects, {completedBytes:N0}/{total:N0} bytes");
        }
        if(completedBytes!=total)throw new InvalidDataException("Bulk acquisition byte-count mismatch.");
        return completedBytes;
    }
}
