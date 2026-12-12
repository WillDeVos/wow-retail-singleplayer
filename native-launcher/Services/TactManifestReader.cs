using System.Buffers.Binary;
using System.Text;
using System.Security.Cryptography;

namespace WoWRetailLauncher.Services;

// Original bounded parsers of public TACT binary structures. Every input to the
// live planner has already been checked by HistoricalCdnCache. Parsed archive
// positions are still untrusted until the retrieved BLTE EKey verifies.
public static class TactManifestReader
{
    public sealed record Tag(string Name,ushort Type,byte[] Bits)
    {
        public bool Contains(int i)=>(Bits[i/8]&(0x80>>(i%8)))!=0;
    }
    public sealed record InstallEntry(string Name,string ContentKey,long Bytes,int Index);
    public sealed record InstallManifest(IReadOnlyList<InstallEntry> Entries,IReadOnlyList<Tag> Tags);
    public sealed record DownloadSummary(int Version,int Entries,int SelectedEntries,long AllBytes,long SelectedBytes,
        string[] Tags,string[] SelectedTags);
    public sealed record EncodingMatch(long DecodedBytes,string[] Keys);
    public sealed record IndexMatch(long Size,long Offset,int ArchiveNumber);
    public sealed record IndexInfo(int Blocks,int Count,int OffsetBytes,int BlockBytes,int EntryBytes);

    private static void Need(bool condition,string message)
    {
        if(!condition)throw new InvalidDataException(message);
    }
    private static ReadOnlySpan<byte> Take(byte[] data,ref int pos,int size)
    {
        Need(size>=0 && pos>=0 && size<=data.Length-pos,"Truncated manifest.");
        var span=data.AsSpan(pos,size);pos+=size;return span;
    }
    private static string Hex(ReadOnlySpan<byte> bytes)=>Convert.ToHexString(bytes).ToLowerInvariant();
    private static long U40(ReadOnlySpan<byte> bytes)
    {
        Need(bytes.Length>=5,"Truncated uint40.");
        return ((long)bytes[0]<<32)|BinaryPrimitives.ReadUInt32BigEndian(bytes[1..]);
    }
    private static string CString(byte[] data,ref int pos,int limit)
    {
        Need(pos>=0&&pos<data.Length,"Truncated string.");
        int end=Array.IndexOf(data,(byte)0,pos);
        Need(end>=pos&&end-pos<=limit,"Invalid manifest string.");
        var value=new UTF8Encoding(false,true).GetString(data,pos,end-pos);
        pos=end+1;return value;
    }
    private static List<Tag> ReadTags(byte[] data,ref int pos,int count,int entries)
    {
        Need(count>=0&&count<=512&&entries>=0&&entries<=10_000_000,"Invalid tag bounds.");
        int mask=(entries+7)/8;var list=new List<Tag>(count);
        for(int i=0;i<count;i++)
        {
            string name=CString(data,ref pos,256);
            ushort type=BinaryPrimitives.ReadUInt16BigEndian(Take(data,ref pos,2));
            list.Add(new(name,type,Take(data,ref pos,mask).ToArray()));
        }
        return list;
    }
    public static InstallManifest ParseInstall(byte[] data)
    {
        Need(data.Length>=10&&data[0]=='I'&&data[1]=='N'&&data[2]==1&&data[3]==16,
            "Unsupported install manifest.");
        int count=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(6,4));
        int tags=BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(4,2));
        Need(count>0&&count<=100_000,"Invalid install entry count.");
        int pos=10;
        var masks=ReadTags(data,ref pos,tags,count);
        var list=new List<InstallEntry>(count);
        for(int i=0;i<count;i++)
        {
            string name=CString(data,ref pos,1024).Replace('\\','/');
            // No path from the manifest is used for writes in this stage.
            string ckey=Hex(Take(data,ref pos,16));
            long bytes=BinaryPrimitives.ReadUInt32BigEndian(Take(data,ref pos,4));
            list.Add(new(name,ckey,bytes,i));
        }
        Need(pos==data.Length,"Unexpected install trailing data.");
        return new(list,masks);
    }
    public static DownloadSummary SummarizeDownload(byte[] data)=>ReadDownloadInventory(data).Summary;

    public sealed record DownloadInventory(DownloadSummary Summary,Dictionary<Guid,long> Objects,long UniqueBytes);

    // Preserve the conservative, source-tested Windows/x64/enUS selection.
    // Exact unique encoded payload, not a complete installed-size assertion.
    public static DownloadInventory ReadDownloadInventory(byte[] data)
    {
        Need(data.Length>=11&&data[0]=='D'&&data[1]=='L'&&data[2] is >=1 and <=3
            &&data[3]==16&&data[4]<=1,"Unsupported download manifest.");
        int version=data[2],header=version==1?11:version==2?12:16;
        Need(data.Length>=header,"Truncated download header.");
        int count=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(5,4));
        int tagCount=BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(9,2));
        int flags=version>=2?data[11]:0;
        Need(count>0&&count<=10_000_000&&flags<=4,"Invalid download manifest bounds.");
        int width=22+(data[4]==1?4:0)+flags;
        long tagPos=header+(long)width*count;
        Need(tagPos<=data.Length,"Truncated download entries.");
        int pos=(int)tagPos;
        var tags=ReadTags(data,ref pos,tagCount,count);
        Need(pos==data.Length,"Unexpected download trailing data.");
        // Report only a CANDIDATE byte budget for Windows/x64/enUS. The exact
        // selected tag names and types are explicit. Untagged/common entries
        // are included; other tag groups remain conservatively unfiltered.
        var groups=tags.GroupBy(t=>t.Type).Where(g=>g.Any(t=>
            IsWindows(t.Name)||IsX64(t.Name)||IsEnglish(t.Name))).ToArray();
        var selected=groups.Select(g=>(All:g.ToArray(),Keep:g.Where(t=>
            IsWindows(t.Name)||IsX64(t.Name)||IsEnglish(t.Name)).ToArray())).ToArray();
        long all=0,bytes=0,uniqueBytes=0;int selectedCount=0;
        var objects=new Dictionary<Guid,long>();
        for(int i=0;i<count;i++)
        {
            long length=U40(data.AsSpan(header+i*width+16,5));
            all=checked(all+length);
            bool include=true;
            foreach(var group in selected)
            {
                bool tagged=false,match=false;
                foreach(var t in group.All)if(t.Contains(i)){tagged=true;break;}
                foreach(var t in group.Keep)if(t.Contains(i)){match=true;break;}
                if(tagged&&!match){include=false;break;}
            }
            if(include)
            {
                selectedCount++;bytes=checked(bytes+length);
                var key=new Guid(data.AsSpan(header+i*width,16));
                Need(key!=Guid.Empty&&length>=9,"Invalid selected download object.");
                if(objects.TryAdd(key,length))uniqueBytes=checked(uniqueBytes+length);
                else Need(objects[key]==length,"Conflicting sizes for same download EKey.");
            }
        }
        var summary=new DownloadSummary(version,count,selectedCount,all,bytes,
            tags.Select(t=>$"{t.Type}:{t.Name}").ToArray(),
            selected.SelectMany(g=>g.Keep).Select(t=>$"{t.Type}:{t.Name}").ToArray());
        return new(summary,objects,uniqueBytes);
    }
    private static bool IsWindows(string n)=>n.Equals("Windows",StringComparison.OrdinalIgnoreCase)||
        n.Equals("Win",StringComparison.OrdinalIgnoreCase);
    private static bool IsX64(string n)=>new[]{"x86_64","x64","Win64","amd64"}.Contains(n,StringComparer.OrdinalIgnoreCase);
    private static bool IsEnglish(string n)=>n.Equals("enUS",StringComparison.OrdinalIgnoreCase);

    private static int PageFor(byte[] data,int start,int count,byte[] key)
    {
        int low=0,high=count;
        while(low<high)
        {
            int m=low+(high-low)/2;
            if(data.AsSpan(start+m*32,16).SequenceCompareTo(key)<=0)low=m+1;
            else high=m;
        }
        return low-1;
    }
    private sealed record EncodingLayout(int CStart,int CCount,int CSize,int CPages,
        int EStart,int ECount,int ESize,int EPages);
    private static EncodingLayout Layout(byte[] data)
    {
        Need(data.Length>=22&&data[0]=='E'&&data[1]=='N'&&data[2]==1&&data[3]==16&&data[4]==16,
            "Unsupported encoding table.");
        int cs=BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(5,2))*1024;
        int es=BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(7,2))*1024;
        int cc=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(9,4));
        int ec=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(13,4));
        int specs=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(18,4));
        Need(cs>0&&es>0&&cc>0&&ec>0&&specs>=0,"Invalid encoding table bounds.");
        long cstart=22L+specs,cpages=cstart+32L*cc,estart=cpages+(long)cs*cc,
            epages=estart+32L*ec,end=epages+(long)es*ec;
        Need(end<=data.Length,"Truncated encoding pages.");
        return new((int)cstart,cc,cs,(int)cpages,(int)estart,ec,es,(int)epages);
    }
    private static ReadOnlySpan<byte> VerifiedPage(byte[] data,int table,int pages,int index,int size)
    {
        var page=data.AsSpan(pages+index*size,size);
        Need(MD5.HashData(page).AsSpan().SequenceEqual(data.AsSpan(table+index*32+16,16)),
            "Encoding page checksum mismatch.");
        return page;
    }
    public static EncodingMatch LookupContent(byte[] data,string contentKey)
    {
        var key=Convert.FromHexString(contentKey);
        Need(key.Length==16,"Invalid content key.");
        var l=Layout(data);int i=PageFor(data,l.CStart,l.CCount,key);
        Need(i>=0,"Content key absent from encoding directory.");
        var page=VerifiedPage(data,l.CStart,l.CPages,i,l.CSize);
        for(int p=0;p<page.Length;)
        {
            int n=page[p];if(n==0)break;
            int width=22+n*16;
            Need(width<=page.Length-p,"Truncated CKey record.");
            if(page.Slice(p+6,16).SequenceEqual(key))
            {
                var keys=new string[n];
                for(int j=0;j<n;j++)keys[j]=Hex(page.Slice(p+22+j*16,16));
                return new(U40(page.Slice(p+1,5)),keys);
            }
            p+=width;
        }
        throw new InvalidDataException("Content key not found.");
    }
    public static long LookupEncodedSize(byte[] data,string encodingKey)
    {
        var key=Convert.FromHexString(encodingKey);
        Need(key.Length==16,"Invalid encoding key.");
        var l=Layout(data);int i=PageFor(data,l.EStart,l.ECount,key);
        Need(i>=0,"EKey absent from encoding directory.");
        var page=VerifiedPage(data,l.EStart,l.EPages,i,l.ESize);
        for(int p=0;p+25<=page.Length;p+=25)
            if(page.Slice(p,16).SequenceEqual(key))return U40(page.Slice(p+20,5));
        throw new InvalidDataException("Encoding key not found.");
    }
    public static IndexInfo ValidateIndex(byte[] data,string key)
    {
        Need(data.Length>=28,"Truncated CDN index.");
        var footer=data.AsSpan(data.Length-28);
        Need(Hex(MD5.HashData(footer)).Equals(key,StringComparison.OrdinalIgnoreCase),
            "CDN index filename/footer MD5 mismatch.");
        Need(footer[8] is 0 or 1&&footer[11]>0&&footer[12] is 0 or 4 or 6
            &&footer[13]==4&&footer[14]==16&&footer[15]==8,"Unsupported CDN index format.");
        int offset=footer[12],block=footer[11]*1024,width=20+offset;
        int count=BinaryPrimitives.ReadInt32LittleEndian(footer[16..20]);
        Need(count>0&&width<=block,"Invalid CDN index entry count.");
        int per=block/width,blocks=(count+per-1)/per;
        long body=(long)blocks*block,toc=(long)blocks*24;
        Need(body+toc+28==data.Length,"CDN index size mismatch.");
        Span<byte> footerInput=stackalloc byte[20];footerInput.Clear();
        footer.Slice(8,12).CopyTo(footerInput);
        Need(MD5.HashData(footerInput).AsSpan(0,8).SequenceEqual(footer[20..28]),"CDN footer digest mismatch.");
        // Authenticated footer contains TOC digest; authenticate TOC and all
        // pages before using any offset. Never skip digest checks on mismatch.
        var tocData=data.AsSpan((int)body,(int)toc);
        Need(MD5.HashData(tocData).AsSpan(0,8).SequenceEqual(footer[..8]),"CDN index TOC digest mismatch.");
        for(int i=0;i<blocks;i++)
        {
            var page=data.AsSpan(i*block,block);
            var expected=tocData.Slice(blocks*16+i*8,8);
            Need(MD5.HashData(page).AsSpan(0,8).SequenceEqual(expected),"CDN index page digest mismatch.");
        }
        return new(blocks,count,offset,block,width);
    }
    public sealed record ArchiveObject(Guid Key,long Size,long Offset,int ArchiveNumber);
    public static IEnumerable<ArchiveObject> EnumerateIndex(byte[] data,IndexInfo info)
    {
        int per=info.BlockBytes/info.EntryBytes;
        for(int i=0;i<info.Count;i++)
        {
            int p=(i/per)*info.BlockBytes+(i%per)*info.EntryBytes;
            // Keep span operations in the non-iterator helper.
            yield return ReadArchiveObject(data,p,info.OffsetBytes);
        }
    }
    private static ArchiveObject ReadArchiveObject(byte[] data,int p,int offsetBytes)
    {
        var key=new Guid(data.AsSpan(p,16));
        long size=BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(p+16,4));
        Need(key!=Guid.Empty&&size>0,"Invalid archive-index record.");
        return offsetBytes switch {
            0=>new(key,size,0,-1),
            4=>new(key,size,BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(p+20,4)),-1),
            6=>new(key,size,BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(p+22,4)),BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(p+20,2))),
            _=>throw new InvalidDataException("Unsupported index offset width.")
        };
    }

    public static IndexMatch? FindIndexEntry(byte[] data,IndexInfo info,string encodingKey)
    {
        byte[] key=Convert.FromHexString(encodingKey);
        Need(key.Length==16,"Invalid encoding key.");
        int toc=info.Blocks*info.BlockBytes,lo=0,hi=info.Blocks;
        while(lo<hi)
        {
            int mid=lo+(hi-lo)/2;
            if(data.AsSpan(toc+mid*16,16).SequenceCompareTo(key)<0)lo=mid+1;else hi=mid;
        }
        if(lo==info.Blocks)return null;
        int per=info.BlockBytes/info.EntryBytes;
        int remaining=Math.Min(per,info.Count-lo*per);
        for(int j=0;j<remaining;j++)
        {
            var entry=data.AsSpan(lo*info.BlockBytes+j*info.EntryBytes,info.EntryBytes);
            if(!entry[..16].SequenceEqual(key))continue;
            long size=BinaryPrimitives.ReadUInt32BigEndian(entry[16..20]);
            Need(size>0,"Invalid CDN index object length.");
            return info.OffsetBytes switch {
                0=>new(size,0,-1),
                4=>new(size,BinaryPrimitives.ReadUInt32BigEndian(entry[20..24]),-1),
                6=>new(size,BinaryPrimitives.ReadUInt32BigEndian(entry[22..26]),BinaryPrimitives.ReadUInt16BigEndian(entry[20..22])),
                _=>throw new InvalidDataException("Unsupported index offset width.")
            };
        }
        return null;
    }
}
