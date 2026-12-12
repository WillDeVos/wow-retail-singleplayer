using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WoWRetailLauncher.Services;

// Local-format experiment, not admission to the playable vault. Layout is
// based on documented CASC V7 structures and public lookup3, not client patches.
// Fresh isolated folder only; no overwrite, shmem synthesis, game launch, or
// fabricated build state. Full modern client compatibility remains unverified.
public static class CascSegmentAssembly
{
    public const long SegmentCapacity=1L<<30;
    public const int SegmentHeaderBytes=480;
    private const int IndexEntryBytes=18;
    public sealed record Layout(long PayloadBytes,long RecordBytes,int Objects,int Segments,
        long SegmentBytes,long IndexBytes,long TotalBytes);
    public sealed record Stored(string EncodingKey,int Segment,long Offset,long EncodedBytes,string PayloadSha256);
    public sealed record Result(string Directory,Layout Layout,IReadOnlyList<Stored> Records);
    private sealed record IndexEntry(string Prefix,int Segment,long Offset,uint Size);
    private static int Bucket(ReadOnlySpan<byte> key,int seed=0)
    {
        int x=0;for(int i=0;i<9;i++)x^=key[i];
        return ((x^(x>>4))+seed)&15;
    }
    private static long IndexLength(int entries)
    {
        // V7 sorted section followed by aligned empty update pages. Large
        // modern buckets may exceed the historical 0x30000 baseline.
        long end=checked(40L+entries*18L);
        long aligned=checked((end+4095)&~4095L);
        return Math.Max(0x30000L,aligned+4096);
    }
    private static string Prefix(byte[] key)=>Convert.ToHexString(key.AsSpan(0,9));
    public static Layout Plan(IReadOnlyList<HistoricalBulkAcquisition.Source> objects,long segmentLimit=SegmentCapacity)
    {
        if(objects.Count==0||segmentLimit<SegmentHeaderBytes+39||segmentLimit>SegmentCapacity)
            throw new InvalidDataException("Invalid CASC assembly layout.");
        int[] counts=new int[16];int segments=1;long position=SegmentHeaderBytes,payload=0,records=0;
        var prefixes=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in objects)
        {
            byte[] key=item.Key.ToByteArray();
            if(item.Key==Guid.Empty||item.Bytes<9||item.Bytes>segmentLimit-SegmentHeaderBytes-30||
                !prefixes.Add(Prefix(key)))
                throw new InvalidDataException("Invalid object or duplicate truncated CASC key.");
            long size=checked(item.Bytes+30);
            if(position+size>segmentLimit){segments++;position=SegmentHeaderBytes;}
            if(segments>256)throw new InvalidDataException("CASC layout exceeds experimental segment address range.");
            position+=size;payload=checked(payload+item.Bytes);records=checked(records+size);
            counts[Bucket(key)]++;
        }
        // Each segment contributes one reconstruction header to each bucket.
        long indices=counts.Sum(n=>IndexLength(checked(n+segments)));
        long data=checked(records+segments*(long)SegmentHeaderBytes);
        return new(payload,records,objects.Count,segments,data,indices,checked(data+indices));
    }
    private static byte[] SegmentKey(byte[] pathHash,int segment,int bucket)
    {
        var key=(byte[])pathHash.Clone();
        key[1]=(byte)segment;key[2]=(byte)(segment>>8);
        for(int i=0;i<256;i++)
        {
            key[0]=(byte)i;
            if(Bucket(key,1)==bucket)return key;
        }
        throw new InvalidDataException("Cannot construct segment reconstruction key.");
    }
    private static void WriteIndex(string path,int bucket,List<IndexEntry> entries)
    {
        entries.Sort((x,y)=>StringComparer.Ordinal.Compare(x.Prefix,y.Prefix));
        byte[] header=new byte[16];
        BinaryPrimitives.WriteUInt16LittleEndian(header,7);
        header[2]=(byte)bucket;header[4]=4;header[5]=5;header[6]=9;header[7]=30;
        BinaryPrimitives.WriteUInt64LittleEndian(header.AsSpan(8),256UL*1024*1024*1024);
        byte[] body=new byte[checked(entries.Count*IndexEntryBytes)];
        uint pc=0,pb=0;
        for(int i=0;i<entries.Count;i++)
        {
            var entry=entries[i];var span=body.AsSpan(i*IndexEntryBytes,IndexEntryBytes);
            Convert.FromHexString(entry.Prefix).CopyTo(span);
            span[9]=(byte)(entry.Segment>>2);
            BinaryPrimitives.WriteUInt32BigEndian(span[10..],((uint)(entry.Segment&3)<<30)|(uint)entry.Offset);
            BinaryPrimitives.WriteUInt32LittleEndian(span[14..],entry.Size);
            (pc,pb)=CascRecordAssembly.Lookup3Pair(span,pc,pb);
        }
        using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        using var writer=new BinaryWriter(file);
        writer.Write(16u);writer.Write(CascRecordAssembly.Lookup3(header,0));writer.Write(header);
        writer.Write(new byte[8]);writer.Write((uint)body.Length);writer.Write(pc);writer.Write(body);
        writer.Flush();file.SetLength(IndexLength(entries.Count));file.Flush(true);
    }

    // Only assemble already-verified cache objects. Source and destination
    // are both inside the launcher-owned cache namespace, a new UUID folder.
    // The full layout is preflighted; an interruption leaves an unpublished
    // isolated fragment and never changes any existing installation.
    public static Result Write(string selected,IReadOnlyList<HistoricalBulkAcquisition.Source> objects,
        bool explicitlyApproved,string?[] protectedRoots,CancellationToken ct,
        long segmentLimit=SegmentCapacity)
    {
        if(!explicitlyApproved)throw new InvalidOperationException("Explicit assembly approval required.");
        var plan=Plan(objects,segmentLimit);
        var root=ClientCachePolicy.PreparePrivateRoot(selected,plan.TotalBytes,protectedRoots);
        var parent=Path.Combine(root,"assembly-lab");
        ClientCachePolicy.CheckStageAncestors(parent);Directory.CreateDirectory(parent);
        ClientCachePolicy.CheckStageAncestors(parent);
        var output=Path.Combine(parent,Guid.NewGuid().ToString("N"));
        if(Directory.Exists(output)||File.Exists(output))throw new IOException("Assembly destination collision.");
        var data=Path.Combine(output,"Data","data");Directory.CreateDirectory(data);
        ClientCachePolicy.CheckStageAncestors(data);
        var cache=new HistoricalCdnCache(selected,protectedRoots);
        var buckets=Enumerable.Range(0,16).Select(_=>new List<IndexEntry>()).ToArray();
        var prefixes=new HashSet<string>(StringComparer.Ordinal);
        var stored=new List<Stored>(objects.Count);
        byte[] pathHash=MD5.HashData(Encoding.UTF8.GetBytes(data));
        long written=0;int segment=-1;FileStream? file=null;
        void Add(IndexEntry entry,int bucket)
        {
            if(!prefixes.Add(entry.Prefix))throw new InvalidDataException("CASC truncated key collision.");
            buckets[bucket].Add(entry);
        }
        void CloseSegment()
        {
            if(file is null)return;
            file.Flush(true);written=checked(written+file.Length);file.Dispose();file=null;
        }
        void OpenSegment()
        {
            CloseSegment();segment++;
            if(segment>=plan.Segments)throw new InvalidDataException("Unexpected segment count.");
            file=new FileStream(Path.Combine(data,$"data.{segment:D3}"),FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None);
            for(int bucket=0;bucket<16;bucket++)
            {
                var key=SegmentKey(pathHash,segment,bucket);
                long offset=file.Position;
                file.Write(CascRecordAssembly.ReconstructionHeader(Convert.ToHexString(key),segment*SegmentCapacity+offset));
                Add(new(Prefix(key),segment,offset,30),bucket);
            }
        }
        try
        {
            foreach(var item in objects)
            {
                ct.ThrowIfCancellationRequested();
                long length=checked(item.Bytes+30);
                if(file is null||file.Length+length>segmentLimit)OpenSegment();
                var active=file!;
                var spec=new HistoricalCdnCache.ObjectSpec("cached assembly input",item.EncodingKey,item.Bytes);
                string source=cache.VerifiedCachedObjectPath(spec);
                ClientCachePolicy.Inspect(selected,length,protectedRoots);
                active.Position=active.Length;
                var record=CascRecordAssembly.Append(active,source,spec,segment*SegmentCapacity);
                CascRecordAssembly.Readback(active,record,segment*SegmentCapacity);
                Add(new(Prefix(item.Key.ToByteArray()),segment,record.Offset,(uint)length),Bucket(item.Key.ToByteArray()));
                stored.Add(new(record.EncodingKey,segment,record.Offset,record.EncodedBytes,record.PayloadSha256));
            }
            CloseSegment();
            if(written!=plan.SegmentBytes||segment+1!=plan.Segments)
                throw new InvalidDataException("Segment layout differs from preflight.");
            ClientCachePolicy.Inspect(selected,plan.IndexBytes,protectedRoots);
            long indexBytes=0;
            for(int bucket=0;bucket<16;bucket++)
            {
                ct.ThrowIfCancellationRequested();
                string path=Path.Combine(data,$"{bucket:x2}00000001.idx");
                WriteIndex(path,bucket,buckets[bucket]);indexBytes+=new FileInfo(path).Length;
            }
            if(indexBytes!=plan.IndexBytes)throw new InvalidDataException("Index layout differs from preflight.");
            // No build.info, installation registration or ready flag. The
            // independently validated test receipt is not a game manifest.
            return new(output,plan,stored);
        }
        finally { file?.Dispose(); }
    }
}
