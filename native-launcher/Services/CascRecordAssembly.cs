using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Numerics;

namespace WoWRetailLauncher.Services;

// Experimental local CASC *record* assembly. This is deliberately not the
// installed-client writer: segment reconstruction headers, V7 bucket indexes,
// shmem and build metadata must still be independently accepted together.
// No executable launch, auth modifications, or original client directory access.
public static class CascRecordAssembly
{
    public const int RecordHeaderBytes=30;
    public sealed record Receipt(long Offset,long EncodedBytes,long RecordBytes,string EncodingKey,string PayloadSha256);
    // Bob Jenkins lookup3.c, public domain algorithm. Explicit unchecked
    // arithmetic, little-endian words; CASC format checksum only.
    public static uint Lookup3(ReadOnlySpan<byte> data,uint seed)=>Lookup3Pair(data,seed,0).Primary;
    internal static (uint Primary,uint Secondary) Lookup3Pair(ReadOnlySpan<byte> data,uint seed,uint secondary)
    {
        unchecked
        {
            uint a=0xdeadbeefu+(uint)data.Length+seed,b=a,c=a+secondary;
            while(data.Length>12)
            {
                a+=BinaryPrimitives.ReadUInt32LittleEndian(data);
                b+=BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
                c+=BinaryPrimitives.ReadUInt32LittleEndian(data[8..]);
                a-=c;a^=BitOperations.RotateLeft(c,4);c+=b;
                b-=a;b^=BitOperations.RotateLeft(a,6);a+=c;
                c-=b;c^=BitOperations.RotateLeft(b,8);b+=a;
                a-=c;a^=BitOperations.RotateLeft(c,16);c+=b;
                b-=a;b^=BitOperations.RotateLeft(a,19);a+=c;
                c-=b;c^=BitOperations.RotateLeft(b,4);b+=a;
                data=data[12..];
            }
            if(data.IsEmpty)return (c,b);
            for(int i=0;i<data.Length;i++)
            {
                uint n=(uint)data[i]<<(8*(i%4));
                if(i<4)a+=n;else if(i<8)b+=n;else c+=n;
            }
            c^=b;c-=BitOperations.RotateLeft(b,14);
            a^=c;a-=BitOperations.RotateLeft(c,11);
            b^=a;b-=BitOperations.RotateLeft(a,25);
            c^=b;c-=BitOperations.RotateLeft(b,16);
            a^=c;a-=BitOperations.RotateLeft(c,4);
            b^=a;b-=BitOperations.RotateLeft(a,14);
            c^=b;c-=BitOperations.RotateLeft(b,24);
            return (c,b);
        }
    }
    // Documented local CASC record checksum table (public cascette format
    // description). Not a cryptographic/authentication key.
    private static readonly uint[] OffsetMask={
        0x049396B8,0x72A82A9B,0xEE626CCA,0x9917754F,
        0x15DE40B1,0xF5A8A9B6,0x421EAC7E,0xA9D55C9A,
        0x317FD40C,0x04FAF80D,0x3D6BE971,0x52933CFD,
        0x27F64B7D,0xC6F5C11B,0xD5757E3A,0x6C388745
    };
    public static byte[] Header(string key,long bytes,long globalOffset)=>HeaderCore(key,bytes,globalOffset,false);
    internal static byte[] ReconstructionHeader(string key,long globalOffset)=>HeaderCore(key,0,globalOffset,true);
    private static byte[] HeaderCore(string key,long bytes,long globalOffset,bool reconstruction)
    {
        if((reconstruction?bytes!=0:bytes<9)||bytes>uint.MaxValue-RecordHeaderBytes||globalOffset<0)
            throw new InvalidDataException("Invalid CASC record bounds.");
        byte[] raw=Convert.FromHexString(key);
        if(raw.Length!=16)throw new InvalidDataException("Invalid CASC encoding key.");
        Array.Reverse(raw);
        byte[] header=new byte[RecordHeaderBytes];raw.CopyTo(header,0);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(16),(uint)(bytes+RecordHeaderBytes));
        // Reconstruction entries use flags=1; regular data entries use flags=0.
        if(reconstruction)BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(20),1);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(22),Lookup3(header.AsSpan(0,22),0x3D6BE971));
        Span<byte> folded=stackalloc byte[4];folded.Clear();
        for(int i=0;i<26;i++)folded[(int)((globalOffset+i)&3)]^=header[i];
        uint end=unchecked((uint)(globalOffset+RecordHeaderBytes));
        uint mask=OffsetMask[end&15]^end;
        for(int i=0;i<4;i++)
        {
            int j=(int)((globalOffset+26+i)&3);
            header[26+i]=(byte)(folded[j]^(byte)(mask>>(8*j)));
        }
        return header;
    }
    public static Receipt Append(Stream fragment,string cachedPath,HistoricalCdnCache.ObjectSpec spec,long segmentBase=0)
    {
        if(!fragment.CanWrite||!fragment.CanSeek||fragment.Position!=fragment.Length)
            throw new InvalidOperationException("Append-only CASC fragment stream required.");
        if((File.GetAttributes(cachedPath)&FileAttributes.ReparsePoint)!=0)
            throw new InvalidDataException("Linked cache object refused.");
        long start=fragment.Position;
        // Hold the original open without write/delete sharing while validating
        // and copying the same file. Output is a private fragment, never a game.
        using var source=new FileStream(cachedPath,FileMode.Open,FileAccess.Read,FileShare.Read);
        HistoricalCdnCache.ValidateEncoded(cachedPath,spec);
        var digest=Convert.ToHexString(SHA256.HashData(source)).ToLowerInvariant();
        source.Position=0;
        fragment.Write(Header(spec.EncodingKey,spec.EncodedBytes,checked(segmentBase+start)));
        source.CopyTo(fragment);
        if(fragment.Position-start!=spec.EncodedBytes+RecordHeaderBytes)
            throw new InvalidDataException("CASC record length mismatch.");
        return new(start,spec.EncodedBytes,spec.EncodedBytes+RecordHeaderBytes,spec.EncodingKey,digest);
    }
    // Independent structural readback of stored record bytes, including full
    // reversed key, size and original payload digest. No client-ready flag.
    public static void Readback(Stream fragment,Receipt receipt,long segmentBase=0)
    {
        if(receipt.Offset<0||receipt.RecordBytes!=receipt.EncodedBytes+RecordHeaderBytes||
            receipt.RecordBytes>fragment.Length-receipt.Offset)
            throw new InvalidDataException("Invalid CASC record receipt.");
        fragment.Position=receipt.Offset;
        byte[] header=new byte[RecordHeaderBytes];fragment.ReadExactly(header);
        if(!header.AsSpan().SequenceEqual(Header(receipt.EncodingKey,receipt.EncodedBytes,checked(segmentBase+receipt.Offset))))
            throw new InvalidDataException("CASC record header mismatch.");
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long remaining=receipt.EncodedBytes;byte[] buffer=new byte[128*1024];
        while(remaining>0)
        {
            int n=(int)Math.Min(remaining,buffer.Length);
            fragment.ReadExactly(buffer.AsSpan(0,n));hash.AppendData(buffer,0,n);remaining-=n;
        }
        if(!Convert.ToHexString(hash.GetHashAndReset()).Equals(receipt.PayloadSha256,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("CASC record readback digest mismatch.");
    }
}
