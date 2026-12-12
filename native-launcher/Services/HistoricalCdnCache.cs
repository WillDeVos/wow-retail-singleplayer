using System.Buffers.Binary;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

// CDN cache is a transport layer, not a local CASC installation. Its encoded
// object identities are TACT MD5 keys, not purported independent SHA-256 pins.
// All reads are restricted to the official fixed product/host. The application
// never executes cached files, obtains keys, or touches a live game installation.
public sealed class HistoricalCdnCache
{
    public const string RequiredVersion = "12.1.5.70961";
    public const string BuildConfig = "505802ef9c3ac9cfbaea9006ce9e464c";
    public const string CdnConfig = "4831465d4b6a7db3302338ab0f1ac231";
    private const long MaxConfig = 8L * 1024 * 1024;
    private const long MaxObject = 512L * 1024 * 1024;
    private static readonly Regex KeyPattern=new("^[0-9a-fA-F]{32}$",RegexOptions.Compiled);
    private static readonly HttpClient SharedHttp = new(new HttpClientHandler {
        AllowAutoRedirect=false, AutomaticDecompression=DecompressionMethods.None
    }) { Timeout=Timeout.InfiniteTimeSpan };

    public sealed record ObjectSpec(string Name,string EncodingKey,long EncodedBytes,
        string? ContentKey=null,long? DecodedBytes=null,string? ArchiveKey=null,long ArchiveOffset=0);
    public sealed record Progress(string Name,long Received,long Total,int Complete,int Count,bool Reused);
    public sealed record Result(string Path,long Bytes,bool Reused,string Sha256);
    public sealed record Preparation(int Objects,int Reused,long EncodedBytes);
    private readonly string _selected;
    private readonly string?[] _protected;
    private readonly HttpClient _http;
    public HistoricalCdnCache(string selected,params string?[] protectedRoots)
        : this(selected,SharedHttp,protectedRoots) { }
    // Internal synthetic HTTP handler seam: production callers use fixed HTTPS.
    internal HistoricalCdnCache(string selected,HttpClient http,params string?[] protectedRoots)
    {
        _selected=selected;_protected=protectedRoots;_http=http;
    }
    private static string Key(string value)
    {
        if (!KeyPattern.IsMatch(value??"")) throw new InvalidDataException("Invalid TACT key.");
        return value!.ToLowerInvariant();
    }
    private static Uri UriFor(string kind,string key)
    {
        key=Key(key);
        if (kind is not ("config" or "data" or "index")) throw new InvalidDataException("Unsupported CDN object namespace.");
        return new Uri($"https://eu.cdn.blizzard.com/tpr/wow/{(kind=="index"?"data":kind)}/{key[..2]}/{key[2..4]}/{key}"+(kind=="index"?".index":""));
    }
    private static bool EqualsHash(byte[] bytes,string key) =>
        Convert.ToHexString(bytes).Equals(key,StringComparison.OrdinalIgnoreCase);
    private static void RegularOrAbsent(string path)
    {
        try
        {
            var a=File.GetAttributes(path);
            if ((a&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)
                throw new InvalidDataException("Cache file must be a regular file.");
        }
        catch(FileNotFoundException) {}
        catch(DirectoryNotFoundException) {}
    }
    private string Location(string kind,string key)
    {
        key=Key(key);
        var root=ClientCachePolicy.PreparePrivateRoot(_selected,0,_protected);
        var dir=Path.Combine(root,"tact","wow",kind,key[..2],key[2..4]);
        ClientCachePolicy.CheckStageAncestors(dir);
        Directory.CreateDirectory(dir);
        ClientCachePolicy.CheckStageAncestors(dir);
        return Path.Combine(dir,key);
    }
    private static string Sha(string path)
    {
        using var s=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
    }
    private static bool ValidateConfig(string path,string key)
    {
        using var s=File.OpenRead(path);
        return s.Length>0 && s.Length<=MaxConfig && EqualsHash(MD5.HashData(s),key);
    }
    private static void ReadDecoded(Stream input,long expected,IncrementalHash content,Stream? output)
    {
        int mode=input.ReadByte();
        // Metadata objects must be plain or zlib. No encrypted-frame guessing,
        // key extraction, zero-filled output, or relaxed content validation.
        if (mode is not ('N' or 'Z'))
            throw new InvalidDataException("Unsupported BLTE mode for content-key verification.");
        using var z=mode=='Z'?new ZLibStream(input,CompressionMode.Decompress,true):null;
        Stream source=z is null?input:z;
        byte[] buffer=new byte[128*1024];
        long total=0;int n;
        while((n=source.Read(buffer))>0)
        {
            total=checked(total+n);
            if(total>expected)throw new InvalidDataException("BLTE decompressed length exceeded.");
            content.AppendData(buffer,0,n);
            output?.Write(buffer,0,n);
        }
        if(total!=expected)throw new InvalidDataException("BLTE decompressed length mismatch.");
    }
    // Expose an exact compressed chunk window without allocating the whole
    // chunk. The parent stays open; attempts to read past the declared
    // window return EOF, while a premature underlying EOF is an error.
    private sealed class ChunkWindow(Stream parent,long bytes):Stream
    {
        private long remaining=bytes;
        public override bool CanRead=>true;
        public override bool CanSeek=>false;
        public override bool CanWrite=>false;
        public override long Length=>bytes;
        public override long Position {get=>bytes-remaining;set=>throw new NotSupportedException();}
        public override int Read(byte[] buffer,int offset,int count)=>Read(buffer.AsSpan(offset,count));
        public override int Read(Span<byte> buffer)
        {
            if(remaining==0||buffer.Length==0)return 0;
            int n=parent.Read(buffer[..(int)Math.Min(remaining,buffer.Length)]);
            if(n==0)throw new EndOfStreamException("Truncated compressed chunk.");
            remaining-=n;return n;
        }
        public override void Flush()=>throw new NotSupportedException();
        public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
        public override void SetLength(long value)=>throw new NotSupportedException();
        public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
    }

    // TACT single-block EKey is the whole encoded object's MD5. Multi-block
    // EKey hashes the table; verify every compressed chunk against its table
    // digest, with exact encoded boundaries and optional decoded CKey.
    public static void ValidateEncoded(string path,ObjectSpec spec,Stream? decodedOutput=null)
    {
        if(decodedOutput is not null && spec.ContentKey is null)
            throw new InvalidDataException("Decoded output requires CKey verification.");
        var key=Key(spec.EncodingKey);
        if (spec.EncodedBytes<9 || spec.EncodedBytes>MaxObject)
            throw new InvalidDataException("Invalid encoded length.");
        if ((spec.ContentKey is null)!=(spec.DecodedBytes is null) ||
            spec.DecodedBytes is <0 or >MaxObject)
            throw new InvalidDataException("Invalid decoded content contract.");
        using var stream=File.OpenRead(path);
        if(stream.Length!=spec.EncodedBytes)throw new InvalidDataException("Encoded length mismatch.");
        byte[] fixedHeader=new byte[8];stream.ReadExactly(fixedHeader);
        if(!fixedHeader.AsSpan(0,4).SequenceEqual("BLTE"u8))
            throw new InvalidDataException("Missing BLTE magic.");
        int header=BinaryPrimitives.ReadInt32BigEndian(fixedHeader.AsSpan(4));
        using var content=spec.ContentKey is null?null:IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        if(header==0)
        {
            stream.Position=0;
            if(!EqualsHash(MD5.HashData(stream),key))throw new InvalidDataException("Single-block EKey mismatch.");
            if(content is not null)
            {
                stream.Position=8;
                ReadDecoded(stream,spec.DecodedBytes!.Value,content,decodedOutput);
            }
        }
        else
        {
            if(header<36 || header>16*1024*1024 || header>=stream.Length)
                throw new InvalidDataException("Invalid BLTE table size.");
            stream.Position=0;byte[] table=new byte[header];stream.ReadExactly(table);
            if(!EqualsHash(MD5.HashData(table),key))throw new InvalidDataException("BLTE header EKey mismatch.");
            int count=(table[9]<<16)|(table[10]<<8)|table[11];
            if(table[8]!=0x0F || count<=0 || 12L+24L*count!=header)
                throw new InvalidDataException("Invalid BLTE chunk table.");
            long decoded=0;
            for(int i=0;i<count;i++)
            {
                int offset=12+i*24;
                int compressed=BinaryPrimitives.ReadInt32BigEndian(table.AsSpan(offset,4));
                int unpacked=BinaryPrimitives.ReadInt32BigEndian(table.AsSpan(offset+4,4));
                if(compressed<=0 || unpacked<0 ||
                    compressed>stream.Length-stream.Position)
                    throw new InvalidDataException($"Invalid BLTE chunk bounds: {spec.Name}, chunk {i}, compressed={compressed}, decoded={unpacked}, remaining={stream.Length-stream.Position}.");
                long chunkStart=stream.Position;
                using(var window=new ChunkWindow(stream,compressed))
                    if(!MD5.HashData(window).AsSpan().SequenceEqual(table.AsSpan(offset+8,16)))
                        throw new InvalidDataException("BLTE chunk hash mismatch.");
                decoded=checked(decoded+unpacked);
                if(content is not null)
                {
                    if(decoded>spec.DecodedBytes!.Value)
                        throw new InvalidDataException("BLTE decoded size exceeded.");
                    stream.Position=chunkStart;
                    using var block=new ChunkWindow(stream,compressed);
                    ReadDecoded(block,unpacked,content,decodedOutput);
                }
                // Restore exact next chunk boundary after bounded decompression.
                stream.Position=chunkStart+compressed;
            }
            if(stream.Position!=stream.Length ||
                (spec.DecodedBytes is long size && decoded!=size))
                throw new InvalidDataException("BLTE aggregate size mismatch.");
        }
        if(content is not null && !EqualsHash(content.GetHashAndReset(),Key(spec.ContentKey!)))
            throw new InvalidDataException("Decoded CKey mismatch.");
    }

    private async Task<Result> Acquire(string kind,string key,long? length,ObjectSpec? objectSpec,
        Action<long,long,bool>? progress,CancellationToken ct)
    {
        key=Key(key);
        long bound=length??MaxConfig;
        if(bound<=0 || bound>(kind=="config"?MaxConfig:MaxObject))
            throw new InvalidDataException("CDN object exceeds bounded acquisition size.");
        var final=Location(kind,key);
        var part=final+".part";
        var lockPath=final+".lock";
        foreach(var path in new[]{final,part,lockPath})RegularOrAbsent(path);
        // No simultaneous writers of the same EKey (including other builds).
        using var gate=new FileStream(lockPath,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        void Validate(string path)
        {
            if(objectSpec is null)
            {
                if(kind=="index")
                {
                    long size=new FileInfo(path).Length;
                    if(size<28||size>MaxObject)throw new InvalidDataException("Index file exceeds bounded size.");
                    TactManifestReader.ValidateIndex(File.ReadAllBytes(path),key);
                }
                else if(!ValidateConfig(path,key))throw new InvalidDataException("CDN config MD5 mismatch.");
            }
            else ValidateEncoded(path,objectSpec);
        }
        if(File.Exists(final))
        {
            Validate(final);long bytes=new FileInfo(final).Length;
            progress?.Invoke(bytes,bytes,true);
            return new(final,bytes,true,Sha(final));
        }
        long existing=File.Exists(part)?new FileInfo(part).Length:0;
        // Exact-size immutable objects can resume. Config length is not pinned:
        // restart only its own incomplete file, never a finished cache object.
        if(kind=="index" || length is null || existing>bound)
        {
            if(File.Exists(part))File.Delete(part);
            existing=0;
        }
        if(length is not null && existing==bound)
        {
            try{Validate(part);}
            catch(InvalidDataException){File.Delete(part);throw;}
            File.Move(part,final);
            progress?.Invoke(bound,bound,true);
            return new(final,bound,true,Sha(final));
        }
        ClientCachePolicy.Inspect(_selected,bound-existing,_protected);
        var archive=objectSpec?.ArchiveKey;
        var archiveOffset=objectSpec?.ArchiveOffset??0;
        if(archiveOffset<0 || (archive is null && archiveOffset!=0))
            throw new InvalidDataException("Invalid archive offset.");
        var uri=UriFor(kind,archive is null?key:Key(archive));
        using var request=new HttpRequestMessage(HttpMethod.Get,uri);
        // No automatic redirects, no alternate host, no credentials. Strict
        // response range check protects both resumed loose and archive objects.
        var rangeStart=checked(archiveOffset+existing);
        var rangeEnd=checked(archiveOffset+bound-1);
        bool ranged=archive is not null || existing>0;
        if(ranged)request.Headers.Range=new RangeHeaderValue(rangeStart,rangeEnd);
        using var response=await _http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        response.EnsureSuccessStatusCode();
        if(response.Content.Headers.ContentEncoding.Count!=0)
            throw new InvalidDataException("Unexpected transport encoding.");
        if(ranged && response.StatusCode==HttpStatusCode.PartialContent)
        {
            var cr=response.Content.Headers.ContentRange;
            if(cr?.Unit!="bytes" || cr.From!=rangeStart || cr.To!=rangeEnd ||
                cr.Length is not long full || full<=rangeEnd ||
                (archive is null && full!=bound))
                throw new InvalidDataException("CDN range response does not match the requested object.");
        }
        else if(ranged && archive is null && response.StatusCode==HttpStatusCode.OK)
        {
            // CDN ignored resume. Recheck full space BEFORE truncating our
            // own partial, accounting for reclaimable existing bytes only
            // after truncation. Never append an HTTP 200 response.
            ClientCachePolicy.Inspect(_selected,bound,_protected);
            existing=0;
        }
        else if(ranged || response.StatusCode!=HttpStatusCode.OK)
            throw new InvalidDataException("Unexpected CDN response status.");
        var reported=response.Content.Headers.ContentLength;
        if(kind=="index")
        {
            if(ranged || reported is not long actual || actual<28 || actual>MaxObject)
                throw new InvalidDataException("CDN index requires a bounded complete response.");
            // An authenticated footer and page hashes, not the config size hint,
            // determine the validity of an index. Game object lengths stay exact.
            if(actual!=bound)System.Diagnostics.Trace.WriteLine($"CDN_INDEX_SIZE_HINT_DIFFERED key={key} configured={bound} actual={actual}");
            bound=actual;ClientCachePolicy.Inspect(_selected,bound,_protected);
        }
        var remaining=bound-existing;
        if(reported is long n && (n<=0 || n>remaining || (length is not null && n!=remaining)))
            throw new InvalidDataException("CDN Content-Length disagrees with expected object size.");
        await using(var dst=new FileStream(part,existing>0?FileMode.Open:FileMode.Create,
            FileAccess.Write,FileShare.None,128*1024,true))
        {
            if(dst.Length!=existing)throw new InvalidDataException("Partial cache length changed.");
            dst.Position=existing;
            await using var remote=await response.Content.ReadAsStreamAsync(ct);
            byte[] buffer=new byte[256*1024];int nread;long written=existing;
            while((nread=await remote.ReadAsync(buffer,ct))!=0)
            {
                if(nread>bound-written)throw new InvalidDataException("CDN exceeded declared size.");
                // Capacity remains checked through long transfers. Do not rely
                // only on initial free-space when a second process consumes it.
                var drive=new DriveInfo(Path.GetPathRoot(final)!);
                if(drive.AvailableFreeSpace<ClientCachePolicy.CapacityReserve+nread)
                    throw new IOException("Cache safety reserve reached; partial kept for resume.");
                await dst.WriteAsync(buffer.AsMemory(0,nread),ct);written+=nread;
                progress?.Invoke(written,bound,false);
            }
            await dst.FlushAsync(ct);
            if(length is not null && written!=bound)
                throw new IOException("CDN download incomplete; partial retained.");
        }
        try{Validate(part);}
        catch(InvalidDataException){File.Delete(part);throw;}
        File.Move(part,final);
        long total=new FileInfo(final).Length;
        return new(final,total,false,Sha(final));
    }

    public Task<Result> AcquireEncodedAsync(ObjectSpec spec,Action<long,long,bool>? progress,
        CancellationToken ct=default)
    {
        if(spec.ArchiveKey is not null)Key(spec.ArchiveKey);
        if(spec.ContentKey is not null)Key(spec.ContentKey);
        if(spec.EncodedBytes<9)throw new InvalidDataException("Invalid encoded object size.");
        return Acquire("data",spec.EncodingKey,spec.EncodedBytes,spec,progress,ct);
    }
    internal string VerifiedCachedObjectPath(ObjectSpec spec)
    {
        var key=Key(spec.EncodingKey);
        var review=ClientCachePolicy.Inspect(_selected,0,_protected);
        var dir=Path.Combine(review.Directory,ClientCachePolicy.PrivateDirectoryName,"tact","wow","data",key[..2],key[2..4]);
        ClientCachePolicy.CheckStageAncestors(dir);
        var path=Path.Combine(dir,key);
        RegularOrAbsent(path);
        if(!File.Exists(path))throw new FileNotFoundException("Required verified cache object is missing.");
        ValidateEncoded(path,spec);
        return path;
    }

    // Inspect only existing canonical data-cache files; do not create millions
    // of directories, open original installations, or count unverified partials.
    public (int Objects,long Bytes) ReviewVerifiedDataCache(
        IReadOnlyDictionary<Guid,long> selected,CancellationToken ct=default)
    {
        var reviewed=ClientCachePolicy.Inspect(_selected,0,_protected);
        var dir=Path.Combine(reviewed.Directory,ClientCachePolicy.PrivateDirectoryName,"tact","wow","data");
        ClientCachePolicy.CheckStageAncestors(dir);
        if(!Directory.Exists(dir))return (0,0);
        int count=0;long bytes=0;
        var options=new EnumerationOptions { RecurseSubdirectories=true,
            AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false };
        foreach(var path in Directory.EnumerateFiles(dir,"*",options))
        {
            ct.ThrowIfCancellationRequested();
            string name=Path.GetFileName(path);
            if(!KeyPattern.IsMatch(name))continue;
            var key=new Guid(Convert.FromHexString(name));
            if(!selected.TryGetValue(key,out long length))continue;
            string canonical=Path.Combine(dir,name[..2],name[2..4],name);
            if(!Path.GetFullPath(path).Equals(canonical,StringComparison.OrdinalIgnoreCase))continue;
            RegularOrAbsent(path);
            ValidateEncoded(path,new ObjectSpec("cache review",name,length));
            count++;bytes=checked(bytes+length);
        }
        return (count,bytes);
    }

    public Task<Result> AcquireIndexAsync(string key,long bytes,CancellationToken ct=default) =>
        Acquire("index",key,bytes,null,null,ct);
    public Task<Result> AcquireConfigAsync(string key,CancellationToken ct=default) =>
        Acquire("config",key,null,null,null,ct);

    public static byte[] DecodeVerified(string path,ObjectSpec spec)
    {
        if(spec.DecodedBytes is not long size || size<0 || size>MaxObject)
            throw new InvalidDataException("Decoded size missing or excessive.");
        using var buffer=new MemoryStream((int)size);
        ValidateEncoded(path,spec,buffer);
        return buffer.ToArray();
    }

    public static IReadOnlyList<ObjectSpec> ParsePinnedMetadata(string text)=>ParseMetadataForVersion(text,RequiredVersion);

    public static IReadOnlyList<ObjectSpec> ParseMetadataForVersion(string text,string version)
    {
        var fields=new Dictionary<string,string[]>(StringComparer.Ordinal);
        foreach(var line in text.Split('\n'))
        {
            var value=line.Trim();
            if(value.Length==0 || value.StartsWith('#'))continue;
            int eq=value.IndexOf('=');
            if(eq<1)throw new InvalidDataException("Malformed build configuration.");
            var field=value[..eq].Trim();
            var parts=value[(eq+1)..].Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
            if(!fields.TryAdd(field,parts))throw new InvalidDataException("Duplicate build field.");
        }
        if(!System.Version.TryParse(version,out var v)||v.Revision<0)
            throw new InvalidDataException("Invalid requested Retail version.");
        string prefix=$"WOW-{v.Revision}patch{v.Major}.{v.Minor}.{v.Build}";
        if(!fields.TryGetValue("build-name",out var name) || name.Length!=1 ||
            !(name[0].Equals(prefix,StringComparison.Ordinal)||name[0].StartsWith(prefix+"_",StringComparison.Ordinal)) ||
            !fields.TryGetValue("build-uid",out var uid) || uid.Length!=1 || uid[0]!="wow")
            throw new InvalidDataException("Build metadata does not identify requested Retail "+version+".");
        var result=new List<ObjectSpec>();
        foreach(var field in new[]{"install","download","size","encoding"})
        {
            if(!fields.TryGetValue(field,out var keys) || keys.Length!=2 ||
                !fields.TryGetValue(field+"-size",out var sizes) || sizes.Length!=2 ||
                !long.TryParse(sizes[0],out long decoded) ||
                !long.TryParse(sizes[1],out long encoded) ||
                decoded<=0 || decoded>MaxObject || encoded<9 || encoded>MaxObject)
                throw new InvalidDataException("Missing or invalid pinned manifest: "+field);
            result.Add(new(field,Key(keys[1]),encoded,Key(keys[0]),decoded));
        }
        return result;
    }

    public async Task<Preparation> PreparePinnedMetadataAsync(IProgress<Progress>? progress,
        CancellationToken ct=default)
    {
        progress?.Report(new("Build and CDN configuration",0,1,0,6,false));
        var build=await AcquireConfigAsync(BuildConfig,ct);
        var cdn=await AcquireConfigAsync(CdnConfig,ct);
        var plan=ParsePinnedMetadata(await File.ReadAllTextAsync(build.Path,ct));
        int complete=2,reuse=(build.Reused?1:0)+(cdn.Reused?1:0);
        long bytes=build.Bytes+cdn.Bytes;
        foreach(var spec in plan)
        {
            ct.ThrowIfCancellationRequested();
            var item=await AcquireEncodedAsync(spec,(received,total,reused)=>
                progress?.Report(new(spec.Name,received,total,complete,6,reused)),ct);
            complete++;if(item.Reused)reuse++;bytes=checked(bytes+item.Bytes);
            progress?.Report(new(spec.Name,item.Bytes,item.Bytes,complete,6,item.Reused));
        }
        return new(complete,reuse,bytes);
    }
}
