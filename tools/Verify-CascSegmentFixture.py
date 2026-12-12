"""Independent reader for R247 isolated segment/index test receipts only.
No game launch, patching or owner installation. Public lookup3 algorithm.
"""
import hashlib
import json
import struct
import sys
from pathlib import Path

MASK = 0xffffffff
def rot(n, k):
    return ((n << k) | (n >> (32-k))) & MASK

def lookup(data, pc=0, pb=0):
    a = b = (0xdeadbeef + len(data) + pc) & MASK
    c = (a + pb) & MASK
    while len(data) > 12:
        x,y,z = struct.unpack_from("<III", data)
        a,b,c = (a+x)&MASK,(b+y)&MASK,(c+z)&MASK
        a=((a-c)&MASK)^rot(c,4); c=(c+b)&MASK
        b=((b-a)&MASK)^rot(a,6); a=(a+c)&MASK
        c=((c-b)&MASK)^rot(b,8); b=(b+a)&MASK
        a=((a-c)&MASK)^rot(c,16); c=(c+b)&MASK
        b=((b-a)&MASK)^rot(a,19); a=(a+c)&MASK
        c=((c-b)&MASK)^rot(b,4); b=(b+a)&MASK
        data=data[12:]
    if not data:
        return c,b
    x,y,z=struct.unpack("<III",data.ljust(12,b"\0"))
    a,b,c=(a+x)&MASK,(b+y)&MASK,(c+z)&MASK
    c=((c^b)-rot(b,14))&MASK
    a=((a^c)-rot(c,11))&MASK
    b=((b^a)-rot(a,25))&MASK
    c=((c^b)-rot(b,16))&MASK
    a=((a^c)-rot(c,4))&MASK
    b=((b^a)-rot(a,14))&MASK
    c=((c^b)-rot(b,24))&MASK
    return c,b

def bucket(key,seed=0):
    x=0
    for n in key[:9]: x^=n
    return ((x^(x>>4))+seed)&15

def main():
    receipt=json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
    data=Path(receipt["Directory"])/"Data"/"data"
    layout=receipt["Layout"]
    expected={(v["Segment"],v["Offset"]):v for v in receipt["Records"]}
    seen=set()
    recon=set()
    size=0
    segments={i:data/f"data.{i:03d}" for i in range(layout["Segments"])}
    assert len(list(data.glob("data.*")))==len(segments)
    for i in range(16):
        ix=data/f"{i:02x}00000001.idx"
        raw=ix.read_bytes(); size+=len(raw)
        assert struct.unpack_from("<I",raw)[0]==16
        assert struct.unpack_from("<I",raw,4)[0]==lookup(raw[8:24])[0]
        assert raw[8:16]==bytes([7,0,i,0,4,5,9,30])
        count,guard=struct.unpack_from("<II",raw,32)
        assert count%18==0 and 40+count<=len(raw)
        pc=pb=0; previous=b""
        for off in range(40,40+count,18):
            row=raw[off:off+18];pc,pb=lookup(row,pc,pb)
            prefix=row[:9];assert prefix>previous;previous=prefix
            packed=int.from_bytes(row[9:14],"big")
            segment,offset=packed>>30,packed&((1<<30)-1)
            length=struct.unpack_from("<I",row,14)[0]
            assert segment in segments and offset+length<=segments[segment].stat().st_size
            with segments[segment].open("rb") as f:
                f.seek(offset);h=f.read(30)
                key=h[:16][::-1]
                assert key[:9]==prefix and struct.unpack_from("<I",h,16)[0]==length
                assert struct.unpack_from("<I",h,22)[0]==lookup(h[:22],0x3d6be971)[0]
                flags=struct.unpack_from("<H",h,20)[0]
                loc=(segment,offset)
                if flags==1:
                    assert offset==i*30 and length==30 and bucket(key,1)==i and loc not in recon
                    recon.add(loc)
                else:
                    assert flags==0 and bucket(key)==i and loc in expected and loc not in seen
                    exp=expected[loc];assert key.hex()==exp["EncodingKey"].lower()
                    assert length==exp["EncodedBytes"]+30
                    digest=hashlib.sha256();remaining=length-30
                    while remaining:
                        chunk=f.read(min(remaining,131072));assert chunk
                        digest.update(chunk);remaining-=len(chunk)
                    assert digest.hexdigest()==exp["PayloadSha256"]
                    seen.add(loc)
        assert pc==guard
        assert not any(raw[40+count:])
    assert seen==set(expected) and len(recon)==16*len(segments)
    for i,path in segments.items():
        end=480
        for (_,offset),record in sorted((p,v) for p,v in expected.items() if p[0]==i):
            assert offset==end;end+=record["EncodedBytes"]+30
        assert end==path.stat().st_size
    assert size==layout["IndexBytes"]
    assert sum(p.stat().st_size for p in segments.values())==layout["SegmentBytes"]
    assert layout["TotalBytes"]==size+layout["SegmentBytes"]
    assert len(seen)==layout["Objects"]
    print(f"R247_INDEPENDENT_LOCAL_READBACK objects={len(seen)} segments={len(segments)} indexes=16 bytes={layout['TotalBytes']} playable=false")

if __name__=="__main__":
    main()
