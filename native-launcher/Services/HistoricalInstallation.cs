using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

// Pinned historical installation inputs. This stages original verified bytes,
// not authentication changes or a ready-to-play marker. Active build metadata
// is deliberately withheld until complete independent client acceptance.
public sealed class HistoricalInstallation
{
    private readonly string selected;
    private readonly string?[] protectedRoots;
    private readonly HistoricalCdnCache cache;
    public HistoricalInstallation(string selected,params string?[] protectedRoots)
    {
        this.selected=selected;this.protectedRoots=protectedRoots;cache=new(selected,protectedRoots);
    }
    public sealed record LooseFile(string RelativePath,HistoricalCdnCache.ObjectSpec Spec);
    public sealed record Sidecar(string RelativePath,string CachePath,long Bytes,string Sha256);
    public sealed record Plan(IReadOnlyList<LooseFile> Loose,IReadOnlyList<HistoricalCdnCache.ObjectSpec> Metadata,
        IReadOnlyList<HistoricalCdnCache.ObjectSpec> Supplements,IReadOnlyList<HistoricalBulkAcquisition.Source> AllSources,
        IReadOnlyList<Sidecar> Sidecars,CascSegmentAssembly.Layout FullLayout,long LooseBytes,long SidecarBytes,
        long ExactCandidateBytes,long MissingCacheBytes,long CacheAllocationAllowance,long MinimumAdditionalBytes,
        string BuildInfoCandidate);
    public sealed record Receipt(int LooseFiles,long LooseBytes,int MetadataObjects,int SupplementObjects,
        int Sidecars,long SidecarBytes,long ExactCandidateBytes,CascSegmentAssembly.Layout Layout,
        string OutputDirectory,bool AllCatalogPayloadPresent,bool Playable);

    // All paths are under the dedicated retail subfolder. Reject alternate
    // streams, Windows device names, traversal, trailing dots/spaces and
    // case-insensitive collisions. Manifest paths are not shell arguments.
    internal static string SafeLooseName(string name)
    {
        string normalized=name.Replace('\\','/');
        var parts=normalized.Split('/');
        if(parts.Length==0||normalized.Length>400||parts.Any(p=>p.Length==0||p.Length>150||
            p=="."||p==".."||p.EndsWith('.')||p.EndsWith(' ')||
            p.Any(c=>c<32||"<>:\"|?*".Contains(c))||
            Regex.IsMatch(p.Split('.')[0],@"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])$",RegexOptions.IgnoreCase)))
            throw new InvalidDataException("Unsafe install manifest path.");
        // A manifest may already carry the product prefix. Always keep it
        // inside _retail_; never allow a path to overwrite CASC/config data.
        if(parts[0].Equals("_retail_",StringComparison.OrdinalIgnoreCase))
        {
            if(parts.Length==1)throw new InvalidDataException("Missing loose file name.");
            return "_retail_/"+string.Join('/',parts.Skip(1));
        }
        return "_retail_/"+normalized;
    }
    internal static IReadOnlyList<TactManifestReader.InstallEntry> SelectLoose(TactManifestReader.InstallManifest manifest)
    {
        // Explicit EU region, Windows x64, enUS, both text and speech. Leave
        // unknown optional feature groups conservative; identical CKeys dedup.
        var wanted=new Dictionary<ushort,string[]>{{1,new[]{"Windows"}},{2,new[]{"x86_64"}},
            {3,new[]{"enUS"}},{4,new[]{"EU"}},{5,new[]{"speech","text"}}};
        var groups=manifest.Tags.GroupBy(x=>x.Type).Where(g=>wanted.ContainsKey(g.Key)).Select(g=>
            (All:g.ToArray(),Keep:g.Where(t=>wanted[g.Key].Contains(t.Name,StringComparer.OrdinalIgnoreCase)).ToArray())).ToArray();
        foreach(var g in groups)if(g.Keep.Length==0)throw new InvalidDataException("Required install tag missing.");
        var selected=manifest.Entries.Where(e=>groups.All(g=>!g.All.Any(t=>t.Contains(e.Index))||g.Keep.Any(t=>t.Contains(e.Index))))
            .Select(e=>e with {Name=SafeLooseName(e.Name)})
            .GroupBy(e=>e.Name,StringComparer.OrdinalIgnoreCase);
        var result=new List<TactManifestReader.InstallEntry>();
        foreach(var group in selected)
        {
            if(group.Select(x=>(x.ContentKey,x.Bytes)).Distinct().Count()!=1)
                throw new InvalidDataException("Conflicting selected install entries: "+group.Key);
            result.Add(group.OrderBy(e=>e.Index).First());
        }
        // Directory/file overlap is a collision even if paths are not equal.
        var names=result.Select(x=>x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach(var name in names)
            for(int i=name.LastIndexOf('/');i>0;i=name.LastIndexOf('/',i-1))
                if(names.Contains(name[..i]))throw new InvalidDataException("Loose file/directory collision.");
        return result.OrderBy(e=>e.Name,StringComparer.OrdinalIgnoreCase).ToArray();
    }
    private static string Digest(string path)
    {
        using var f=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(f)).ToLowerInvariant();
    }
    private static void CopyVerified(Sidecar source,string root)
    {
        string dst=Path.Combine(root,source.RelativePath.Replace('/',Path.DirectorySeparatorChar));
        var parent=Path.GetDirectoryName(dst)!;
        ClientCachePolicy.CheckStageAncestors(parent);Directory.CreateDirectory(parent);
        ClientCachePolicy.CheckStageAncestors(parent);
        if((File.GetAttributes(source.CachePath)&FileAttributes.ReparsePoint)!=0)
            throw new InvalidDataException("Linked sidecar refused.");
        using var input=new FileStream(source.CachePath,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(input.Length!=source.Bytes||!Convert.ToHexString(SHA256.HashData(input)).Equals(source.Sha256,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Sidecar changed after preflight.");
        input.Position=0;
        using(var output=new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {input.CopyTo(output);output.Flush(true);}
        if(Digest(dst)!=source.Sha256)throw new InvalidDataException("Sidecar readback mismatch.");
    }
    public async Task<Plan> PrepareAsync(HistoricalBulkAcquisition.Catalog catalog,
        IReadOnlyDictionary<string,string[]> cdnFields,IProgress<string>? progress,CancellationToken ct)
    {
        if(catalog.Unresolved!=0||catalog.Sources.Count!=catalog.Budget.UniqueObjects)
            throw new InvalidDataException("Complete historical catalog required.");
        var build=await cache.AcquireConfigAsync(HistoricalCdnCache.BuildConfig,ct);
        var cdn=await cache.AcquireConfigAsync(HistoricalCdnCache.CdnConfig,ct);
        var buildText=await File.ReadAllTextAsync(build.Path,ct);
        var fields=HistoricalClientPlanner.Config(buildText);
        var core=HistoricalCdnCache.ParsePinnedMetadata(buildText);
        async Task<byte[]> Decode(HistoricalCdnCache.ObjectSpec spec)
        {
            var got=await cache.AcquireEncodedAsync(spec,null,ct);
            return HistoricalCdnCache.DecodeVerified(got.Path,spec);
        }
        var install=TactManifestReader.ParseInstall(await Decode(core.Single(x=>x.Name=="install")));
        var encoding=await Decode(core.Single(x=>x.Name=="encoding"));
        var locations=catalog.Sources.ToDictionary(x=>x.Key);
        HistoricalCdnCache.ObjectSpec Locate(string name,string ekey,long bytes,string ckey,long decoded)
        {
            var id=new Guid(Convert.FromHexString(ekey));
            if(locations.TryGetValue(id,out var loc))
            {
                if(loc.Bytes!=bytes)throw new InvalidDataException("Manifest object size disagrees with catalog.");
                return new(name,ekey,bytes,ckey,decoded,loc.Archive,loc.Offset);
            }
            // Config/encoding table already authenticates full EKey, CKey
            // and sizes. These small bootstrap/loose files may be served as
            // direct data objects even when not in the download manifest.
            return new(name,ekey,bytes,ckey,decoded);
        }
        HistoricalCdnCache.ObjectSpec ResolveContent(string name,string ckey,long? expected)
        {
            var match=TactManifestReader.LookupContent(encoding,ckey);
            if(expected is long length&&length!=match.DecodedBytes)throw new InvalidDataException("Decoded length mismatch: "+name);
            var keys=match.Keys.OrderByDescending(k=>locations.ContainsKey(new Guid(Convert.FromHexString(k)))).ThenBy(k=>k,StringComparer.Ordinal);
            string key=keys.First();
            if(name.EndsWith("/Wow.exe",StringComparison.OrdinalIgnoreCase))
            {
                if(match.DecodedBytes!=HistoricalClientPlanner.WowBytes||
                    !match.Keys.Contains(HistoricalClientPlanner.WowEncodingKey,StringComparer.OrdinalIgnoreCase))
                    throw new InvalidDataException("Selected executable is not the independent pinned build.");
                key=HistoricalClientPlanner.WowEncodingKey;
            }
            return Locate(name,key,TactManifestReader.LookupEncodedSize(encoding,key),ckey,match.DecodedBytes);
        }
        var loose=SelectLoose(install).Select(x=>new LooseFile(x.Name,ResolveContent(x.Name,x.ContentKey,x.Bytes))).ToArray();
        if(loose.Count(x=>x.RelativePath.Equals("_retail_/Wow.exe",StringComparison.OrdinalIgnoreCase))!=1)
            throw new InvalidDataException("Pinned retail executable missing from selected loose files.");
        var meta=new List<HistoricalCdnCache.ObjectSpec>();
        foreach(var x in core)meta.Add(Locate(x.Name,x.EncodingKey,x.EncodedBytes,x.ContentKey!,x.DecodedBytes!.Value));
        meta.Add(ResolveContent("root",fields["root"].Single(),null));
        foreach(var pair in fields.Where(x=>Regex.IsMatch(x.Key,@"^vfs-(root|[0-9]+)$")).OrderBy(x=>x.Key,StringComparer.Ordinal))
        {
            var size=fields[pair.Key+"-size"];
            if(pair.Value.Length!=2||size.Length!=2)throw new InvalidDataException("Malformed VFS identity.");
            meta.Add(Locate(pair.Key,pair.Value[1],long.Parse(size[1],CultureInfo.InvariantCulture),
                pair.Value[0],long.Parse(size[0],CultureInfo.InvariantCulture)));
        }
        if(!meta.Any(x=>x.Name=="vfs-root"))throw new InvalidDataException("Historical VFS root missing.");
        var supplements=meta.Concat(loose.Select(x=>x.Spec)).GroupBy(x=>x.EncodingKey,StringComparer.OrdinalIgnoreCase).Select(g=>
        {
            if(g.Select(x=>(x.EncodedBytes,x.ContentKey,x.DecodedBytes)).Distinct().Count()!=1)
                throw new InvalidDataException("Conflicting supplemental object identity.");
            return g.First();
        }).ToArray();
        var all=catalog.Sources.ToList();
        foreach(var x in supplements)
        {
            var id=new Guid(Convert.FromHexString(x.EncodingKey));
            if(locations.ContainsKey(id))continue;
            all.Add(new(id,x.EncodedBytes,x.ArchiveKey,x.ArchiveOffset));
        }
        var layout=CascSegmentAssembly.Plan(all);
        var sidecars=new List<Sidecar>();
        void AddConfig(string key,HistoricalCdnCache.Result result)=>
            sidecars.Add(new($"Data/config/{key[..2]}/{key[2..4]}/{key}",result.Path,result.Bytes,result.Sha256));
        AddConfig(HistoricalCdnCache.BuildConfig,build);AddConfig(HistoricalCdnCache.CdnConfig,cdn);
        // Actual authenticated index lengths, not CDN size hints.
        var archives=cdnFields["archives"];var sizes=cdnFields["archives-index-size"];
        if(archives.Length!=sizes.Length)throw new InvalidDataException("Invalid archive catalog.");
        var indexPairs=archives.Zip(sizes,(key,size)=>(Key:key,Size:size)).Append((Key:cdnFields["file-index"].Single(),Size:cdnFields["file-index-size"].Single()));
        foreach(var pair in indexPairs)
        {
            ct.ThrowIfCancellationRequested();
            var got=await cache.AcquireIndexAsync(pair.Key,long.Parse(pair.Size,CultureInfo.InvariantCulture),ct);
            sidecars.Add(new($"Data/indices/{pair.Key}.index",got.Path,got.Bytes,got.Sha256));
        }
        string header="Branch!STRING:0|Active!DEC:1|Build Key!HEX:16|CDN Key!HEX:16|Install Key!HEX:16|IM Size!DEC:4|CDN Path!STRING:0|CDN Hosts!STRING:0|CDN Servers!STRING:0|Tags!STRING:0|Armadillo!STRING:0|Last Activated!STRING:0|Version!STRING:0|Product!STRING:0";
        var im=core.Single(x=>x.Name=="install");
        // Inactive candidate text only: no active .build.info, no update or
        // launch suppression markers, no fabricated product database.
        string info=header+"\n"+string.Join('|',new[]{"eu","0",HistoricalCdnCache.BuildConfig,HistoricalCdnCache.CdnConfig,
            im.ContentKey!,im.EncodedBytes.ToString(CultureInfo.InvariantCulture),"tpr/wow","eu.cdn.blizzard.com",
            "https://eu.cdn.blizzard.com/","Windows x86_64 EU? enUS speech?:Windows x86_64 EU? enUS text?","","",
            HistoricalCdnCache.RequiredVersion,"wow"})+"\n";
        long looseBytes=loose.Sum(x=>x.Spec.DecodedBytes!.Value);
        long sideBytes=checked(sidecars.Sum(x=>x.Bytes)+Encoding.UTF8.GetByteCount(info));
        long candidate=checked(layout.TotalBytes+looseBytes+sideBytes);
        var allInventory=all.ToDictionary(x=>x.Key,x=>x.Bytes);
        var cached=cache.ReviewVerifiedDataCache(allInventory,ct);
        long missing=checked(layout.PayloadBytes-cached.Bytes);
        long allocation=checked((all.Count-cached.Objects)*8192L);
        progress?.Report($"Resolved {loose.Length:N0} loose files, {meta.Count:N0} manifest references, exact candidate bytes {candidate:N0}");
        return new(loose,meta,supplements,all,sidecars,layout,looseBytes,sideBytes,candidate,missing,
            allocation,checked(candidate+missing+allocation+ClientCachePolicy.CapacityReserve),info);
    }

    // A real partial install staging test can acquire all loose files and
    // root/VFS manifests without the 132 GB game payload. Full operation is
    // separate and explicitly gated. Both paths use the same writer.
    public async Task<(Receipt Receipt,CascSegmentAssembly.Result Store)> StageAsync(Plan plan,
        bool completeCatalog,bool explicitlyApproved,IProgress<string>? progress,CancellationToken ct)
    {
        if(!explicitlyApproved)throw new InvalidOperationException("Explicit installation staging approval required.");
        long supplementBytes=plan.Supplements.Sum(x=>x.EncodedBytes);
        if(!completeCatalog&&supplementBytes>3L*1024*1024*1024)
            throw new InvalidOperationException("Bounded supplementary proof exceeds 3 GiB.");
        var sources=completeCatalog?plan.AllSources:plan.Supplements.Select(x=>new HistoricalBulkAcquisition.Source(
            new Guid(Convert.FromHexString(x.EncodingKey)),x.EncodedBytes,x.ArchiveKey,x.ArchiveOffset)).ToArray();
        var layout=CascSegmentAssembly.Plan(sources);
        var inventory=sources.ToDictionary(x=>x.Key,x=>x.Bytes);
        var present=cache.ReviewVerifiedDataCache(inventory,ct);
        long stageBytes=checked(layout.TotalBytes+plan.LooseBytes+plan.SidecarBytes);
        ClientCachePolicy.Inspect(selected,checked(stageBytes+layout.PayloadBytes-present.Bytes+
            (inventory.Count-present.Objects)*8192L),protectedRoots);
        int n=0;
        foreach(var spec in plan.Supplements)
        {
            ct.ThrowIfCancellationRequested();
            await cache.AcquireEncodedAsync(spec,null,ct);
            if(++n%20==0)progress?.Report($"Supplementary objects verified {n}/{plan.Supplements.Count}");
        }
        if(completeCatalog)
        {
            // Complete download is explicit only; never invoked automatically
            // or in the bounded CI. Existing verified EKeys are reused.
            foreach(var item in sources)
            {
                ct.ThrowIfCancellationRequested();
                await cache.AcquireEncodedAsync(new("full historical payload",item.EncodingKey,item.Bytes,
                    ArchiveKey:item.Archive,ArchiveOffset:item.Offset),null,ct);
                if(++n%1000==0)progress?.Report($"Catalog objects verified {n-plan.Supplements.Count}/{sources.Count}");
            }
        }
        ClientCachePolicy.Inspect(selected,stageBytes,protectedRoots);
        var store=CascSegmentAssembly.Write(selected,sources,true,protectedRoots,ct);
        long decoded=0;
        foreach(var file in plan.Loose)
        {
            ct.ThrowIfCancellationRequested();
            string dst=Path.Combine(store.Directory,file.RelativePath.Replace('/',Path.DirectorySeparatorChar));
            var parent=Path.GetDirectoryName(dst)!;
            ClientCachePolicy.CheckStageAncestors(parent);Directory.CreateDirectory(parent);
            ClientCachePolicy.CheckStageAncestors(parent);
            ClientCachePolicy.Inspect(selected,file.Spec.DecodedBytes!.Value,protectedRoots);
            string from=cache.VerifiedCachedObjectPath(file.Spec);
            using(var output=new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {HistoricalCdnCache.ValidateEncoded(from,file.Spec,output);output.Flush(true);}
            using(var read=File.OpenRead(dst))
                if(read.Length!=file.Spec.DecodedBytes||!Convert.ToHexString(MD5.HashData(read)).Equals(file.Spec.ContentKey,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Loose file readback mismatch.");
            if(file.RelativePath.Equals("_retail_/Wow.exe",StringComparison.OrdinalIgnoreCase)&&
                (Digest(dst)!=HistoricalClientPlanner.WowSha256||
                 FileVersionInfo.GetVersionInfo(dst).FileVersion!=HistoricalCdnCache.RequiredVersion))
                throw new InvalidDataException("Staged executable identity mismatch.");
            decoded=checked(decoded+new FileInfo(dst).Length);
        }
        foreach(var sidecar in plan.Sidecars)
        {
            ct.ThrowIfCancellationRequested();
            ClientCachePolicy.Inspect(selected,sidecar.Bytes,protectedRoots);
            CopyVerified(sidecar,store.Directory);
        }
        using(var f=new FileStream(Path.Combine(store.Directory,"build-info.candidate"),FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            f.Write(Encoding.UTF8.GetBytes(plan.BuildInfoCandidate));f.Flush(true);
        }
        long actual=Directory.EnumerateFiles(store.Directory,"*",SearchOption.AllDirectories).Sum(p=>new FileInfo(p).Length);
        if(decoded!=plan.LooseBytes||actual!=stageBytes)throw new InvalidDataException("Staged logical size differs from preflight.");
        return (new(plan.Loose.Count,decoded,plan.Metadata.Count,plan.Supplements.Count,plan.Sidecars.Count+1,
            plan.SidecarBytes,plan.ExactCandidateBytes,store.Layout,store.Directory,completeCatalog,false),store);
    }
}
