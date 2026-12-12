using System.Buffers.Binary;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using WoWRetailLauncher.Services;

static string Md5(byte[] data)=>Convert.ToHexString(MD5.HashData(data)).ToLowerInvariant();
int checks=0;
void Check(bool ok,string name)
{
    if(!ok)throw new Exception("R243 FAIL "+name);
    checks++;Console.WriteLine("PASS "+name);
}
async Task Refused(Func<Task> action,string name)
{
    try {await action();}
    catch(InvalidDataException){Check(true,name);return;}
    throw new Exception("Expected refusal: "+name);
}
async Task IndependentReadback(CascSegmentAssembly.Result result,string root)
{
    string receipt=Path.Combine(root,Guid.NewGuid().ToString("N")+".json");
    await File.WriteAllTextAsync(receipt,System.Text.Json.JsonSerializer.Serialize(result));
    var p=new System.Diagnostics.ProcessStartInfo("python"){UseShellExecute=false};
    p.ArgumentList.Add("tools/Verify-CascSegmentFixture.py");p.ArgumentList.Add(receipt);
    using var proc=System.Diagnostics.Process.Start(p)!;
    await proc.WaitForExitAsync();
    Check(proc.ExitCode==0,"independent Python segment and index reader accepted exact payloads");
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-r243-cdn-cache-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    if(args.Contains("--live-full-catalog"))
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new Exception("Live proof only in isolated CI.");
        using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(15));
        var planner=new HistoricalClientPlanner(root);
        var inputs=await planner.ReadBulkInputsAsync(cts.Token);
        var bulk=new HistoricalBulkAcquisition(root);
        var catalog=await bulk.ResolveAllAsync(inputs.Inventory,inputs.Config,
            new Progress<string>(Console.WriteLine),cts.Token);
        Console.WriteLine("R247_FULL_CATALOG "+System.Text.Json.JsonSerializer.Serialize(new{
            catalog.Budget,catalog.Unresolved,Resolved=catalog.Sources.Count,
            FullCatalogResolved=catalog.Unresolved==0,FullClient=false}));
        Check(catalog.Unresolved==0,"all selected historical object locations resolved");
        var layout=CascSegmentAssembly.Plan(catalog.Sources);
        Console.WriteLine("R247_EXACT_EXPERIMENTAL_LAYOUT "+System.Text.Json.JsonSerializer.Serialize(layout));
        Check(layout.PayloadBytes==catalog.Budget.UniqueEncodedBytes,
            "exact experimental segment/index layout accounts for every selected encoded byte");
        var installer=new HistoricalInstallation(root);
        var installPlan=await installer.PrepareAsync(catalog,inputs.Config,new Progress<string>(Console.WriteLine),cts.Token);
        Console.WriteLine("R248_INSTALLATION_PLAN "+System.Text.Json.JsonSerializer.Serialize(new{
            LooseFiles=installPlan.Loose.Count,installPlan.LooseBytes,MetadataReferences=installPlan.Metadata.Count,
            SupplementObjects=installPlan.Supplements.Count,Sidecars=installPlan.Sidecars.Count+1,
            installPlan.SidecarBytes,installPlan.FullLayout,installPlan.ExactCandidateBytes,installPlan.MissingCacheBytes,
            installPlan.CacheAllocationAllowance,installPlan.MinimumAdditionalBytes,FullClient=false}));
        var staged=await installer.StageAsync(installPlan,false,true,new Progress<string>(Console.WriteLine),cts.Token);
        await IndependentReadback(staged.Store,root);
        Check(staged.Receipt.LooseFiles==installPlan.Loose.Count&&staged.Receipt.LooseBytes==installPlan.LooseBytes&&
            !File.Exists(Path.Combine(staged.Receipt.OutputDirectory,".build.info"))&&!staged.Receipt.Playable,
            "all selected loose files and authenticated metadata staged without active admission");
        var executable=Path.Combine(staged.Receipt.OutputDirectory,"_retail_","Wow.exe");
        var p=new System.Diagnostics.ProcessStartInfo("pwsh") {UseShellExecute=false,RedirectStandardOutput=true};
        p.ArgumentList.Add("-NoProfile");p.ArgumentList.Add("-Command");
        p.ArgumentList.Add("(Get-AuthenticodeSignature -LiteralPath '"+executable.Replace("'","''")+"').Status.ToString()");
        using var proc=System.Diagnostics.Process.Start(p)!;
        string signature=(await proc.StandardOutput.ReadToEndAsync()).Trim();
        await proc.WaitForExitAsync(cts.Token);
        Check(proc.ExitCode==0&&signature=="Valid","staged retail executable retains valid signature");
        Console.WriteLine("R248_SUPPLEMENTARY_INSTALLATION "+System.Text.Json.JsonSerializer.Serialize(staged.Receipt));
        return;
    }
    if(args.Contains("--live-client-plan"))
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new Exception("Live proof only in isolated CI.");
        using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(18));
        var planner=new HistoricalClientPlanner(root);
        var receipt=await planner.PrepareAsync(null,cts.Token);
        Check(receipt.ExecutableSha256==HistoricalClientPlanner.WowSha256 &&
            new FileInfo(receipt.ExecutablePath).Length==HistoricalClientPlanner.WowBytes,
            "real pinned executable independently SHA256 verified");
        Check(receipt.Download.Entries>0&&receipt.Download.SelectedEntries>0&&
            receipt.Download.SelectedBytes>0,"real download manifest parsed");
        Console.WriteLine("R244_LIVE_CLIENT_PLAN "+System.Text.Json.JsonSerializer.Serialize(new {
            receipt.Download,receipt.InstallEntries,receipt.WowTags,receipt.EncodingKey,
            receipt.EncodedBytes,receipt.Source,receipt.ExecutableSha256,receipt.ArchiveCount,receipt.Budget,
            FullClient=false,PlayabilityVerified=false }));
        // Genuine independent Authenticode status, never execute the binary.
        var p=new System.Diagnostics.ProcessStartInfo("pwsh") {UseShellExecute=false,RedirectStandardOutput=true};
        p.ArgumentList.Add("-NoProfile");p.ArgumentList.Add("-Command");
        p.ArgumentList.Add("(Get-AuthenticodeSignature -LiteralPath '"+receipt.ExecutablePath.Replace("'","''")+"').Status.ToString()");
        using var proc=System.Diagnostics.Process.Start(p)!;
        string signature=(await proc.StandardOutput.ReadToEndAsync()).Trim();
        await proc.WaitForExitAsync(cts.Token);
        Check(proc.ExitCode==0&&signature=="Valid","actual Windows Authenticode signature valid");
        Console.WriteLine("R244_EXECUTABLE_SIGNATURE_VALID");
        // R245 real archive data range + independent exact manifest payload.
        var inputs=await planner.ReadBulkInputsAsync(cts.Token);
        var bulk=new HistoricalBulkAcquisition(root);
        var budget=bulk.Review(inputs.Inventory,inputs.Config,cts.Token);
        Check(budget.UniqueObjects>0&&budget.UniqueObjects<=budget.ManifestObjects&&
            budget.UniqueEncodedBytes<=budget.ManifestBytes&&
            budget.MissingEncodedBytes+budget.VerifiedCachedBytes==budget.UniqueEncodedBytes,
            "exact deduplicated historical manifest payload and cache accounting");
        var sample=await bulk.AcquireArchiveSampleAsync(inputs.Inventory,inputs.Config,cts.Token);
        var after=bulk.Review(inputs.Inventory,inputs.Config,cts.Token);
        Check(sample.Reused&&after.VerifiedCachedBytes>=budget.VerifiedCachedBytes&&
            after.MissingEncodedBytes<=budget.MissingEncodedBytes,"actual archive range acquired and cache reuse verified");
        Console.WriteLine("R245_REAL_ARCHIVE_AND_BUDGET "+System.Text.Json.JsonSerializer.Serialize(new{budget,after,sample,
            FullCatalogResolved=false,FullClient=false,PlayabilityVerified=false}));
        // Real archived BLTE object packed into a local CASC record fragment.
        // No .build.info or playable marker is created.
        var cacheForFragment=new HistoricalCdnCache(root);
        var sampleSpec=new HistoricalCdnCache.ObjectSpec("real archive fragment",sample.EncodingKey,sample.Bytes,
            ArchiveKey:sample.Archive,ArchiveOffset:sample.Offset);
        var sampleFile=await cacheForFragment.AcquireEncodedAsync(sampleSpec,null,cts.Token);
        ClientCachePolicy.Inspect(root,sample.Bytes+30);
        string fragmentPath=Path.Combine(root,"r246-local-record-fragment.bin");
        CascRecordAssembly.Receipt record;
        using(var file=new FileStream(fragmentPath,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None))
        {
            record=CascRecordAssembly.Append(file,sampleFile.Path,sampleSpec);
            file.Flush(true);
            CascRecordAssembly.Readback(file,record);
        }
        Check(record.PayloadSha256==sample.Sha256&&record.RecordBytes==sample.Bytes+30,
            "real archived object assembled and read back as local CASC record");
        Console.WriteLine("R246_REAL_CASC_RECORD "+System.Text.Json.JsonSerializer.Serialize(new{record,FullClient=false,Playable=false}));
        var selectedObjects=new HistoricalBulkAcquisition.Source[]{
            new(new Guid(Convert.FromHexString(sample.EncodingKey)),sample.Bytes,sample.Archive,sample.Offset),
            new(new Guid(Convert.FromHexString(receipt.EncodingKey)),receipt.EncodedBytes,null,0)};
        var local=CascSegmentAssembly.Write(root,selectedObjects,true,Array.Empty<string?>(),cts.Token);
        await IndependentReadback(local,root);
        Console.WriteLine("R247_REAL_LOCAL_SEGMENTS "+System.Text.Json.JsonSerializer.Serialize(new{local.Layout,FullClient=false,Playable=false}));
        return;
    }
    if(args.Contains("--live-metadata"))
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new Exception("Live proof only in isolated CI.");
        using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(15));
        var live=new HistoricalCdnCache(root);
        var cfg=await live.AcquireConfigAsync(HistoricalCdnCache.BuildConfig,cts.Token);
        var cdn=await live.AcquireConfigAsync(HistoricalCdnCache.CdnConfig,cts.Token);
        var plan=HistoricalCdnCache.ParsePinnedMetadata(await File.ReadAllTextAsync(cfg.Path));
        var install=plan.Single(x=>x.Name=="install");
        Check(install.EncodingKey=="a95a1dbeb5b8c41c58d860d800e1bef4" && install.EncodedBytes==23106,
            "actual pinned build install manifest identity");
        var first=await live.AcquireEncodedAsync(install,null,cts.Token);
        var second=await live.AcquireEncodedAsync(install,null,cts.Token);
        Check(first.Bytes==23106&&!first.Reused&&second.Reused&&first.Sha256==second.Sha256,
            "real CDN BLTE verified CKey and reused without downloading");
        Console.WriteLine($"R243_LIVE_METADATA_VERIFIED version={HistoricalCdnCache.RequiredVersion} build={HistoricalCdnCache.BuildConfig} install={install.EncodingKey} bytes={first.Bytes} sha256={first.Sha256} cdnConfigBytes={cdn.Bytes} fullClient=false");
        return;
    }
    // Regression: the R241 log was an EKey, not a CKey.
    string ckeyFixture=new string('a',32),otherFixture=new string('b',32);
    var fixtureInstall=new TactManifestReader.InstallManifest(
        new TactManifestReader.InstallEntry[]{
            new("Wow.exe",otherFixture,HistoricalClientPlanner.WowBytes,0),
            new("Wow.exe",ckeyFixture,HistoricalClientPlanner.WowBytes,1),
            new("Wow.exe",ckeyFixture,HistoricalClientPlanner.WowBytes,2)},
        new TactManifestReader.Tag[]{new("US",4,new byte[]{0x20})});
    TactManifestReader.EncodingMatch FixtureLookup(string ckey)=>new(HistoricalClientPlanner.WowBytes,
        new[]{ckey==ckeyFixture?HistoricalClientPlanner.WowEncodingKey:new string('c',32)});
    var selectedWow=HistoricalClientPlanner.SelectPinnedExecutable(fixtureInstall,FixtureLookup);
    Check(selectedWow.ContentKey==ckeyFixture&&selectedWow.Index==2,
        "distinct CKey resolves independently pinned EKey; prefer duplicate US record");
    await Refused(()=>Task.Run(()=>HistoricalClientPlanner.SelectPinnedExecutable(fixtureInstall,
        _=>new TactManifestReader.EncodingMatch(HistoricalClientPlanner.WowBytes,new[]{new string('d',32)}))),
        "wrong EKey refused");
    await Refused(()=>Task.Run(()=>HistoricalClientPlanner.SelectPinnedExecutable(fixtureInstall,
        _=>new TactManifestReader.EncodingMatch(HistoricalClientPlanner.WowBytes,new[]{HistoricalClientPlanner.WowEncodingKey}))),
        "ambiguous distinct content identities refused");
    byte[] plain=Encoding.UTF8.GetBytes("immutable TACT fixture data, no proprietary content");
    byte[] block=new byte[plain.Length+9];
    "BLTE"u8.CopyTo(block);block[8]=(byte)'N';plain.CopyTo(block,9);
    string key=Md5(block),ckey=Md5(plain);
    var spec=new HistoricalCdnCache.ObjectSpec("fixture",key,block.Length,ckey,plain.Length);
    using var handler=new Fixture(block);
    using var http=new HttpClient(handler);
    var cache=new HistoricalCdnCache(root,http);
    var got=await cache.AcquireEncodedAsync(spec,null);
    Check(got.Bytes==block.Length && !got.Reused&&handler.Calls==1,"verified single-block download");
    var hit=await cache.AcquireEncodedAsync(spec with { Name="different build" },null);
    Check(hit.Reused&&hit.Path==got.Path&&handler.Calls==1,"cross-build EKey reuse without network");
    File.WriteAllBytes(got.Path,block.Select(x=>(byte)(x^1)).ToArray());
    await Refused(()=>cache.AcquireEncodedAsync(spec,null),"corrupt cache hit refused");
    // Only synthetic fixture-owned paths are removed.
    File.Delete(got.Path);
    int prefix=13;
    File.WriteAllBytes(got.Path+".part",block[..prefix]);
    var resumed=await cache.AcquireEncodedAsync(spec,null);
    Check(handler.LastRangeFrom==prefix&&resumed.Bytes==block.Length&&!resumed.Reused,"strict 206 resume");
    File.Delete(got.Path);File.WriteAllBytes(got.Path+".part",block[..prefix]);
    handler.IgnoreRange=true;
    var restarted=await cache.AcquireEncodedAsync(spec,null);
    Check(restarted.Bytes==block.Length&&!restarted.Reused,"ignored range restarts without append");
    handler.IgnoreRange=false;
    File.Delete(got.Path);File.WriteAllBytes(got.Path+".part",block[..prefix]);
    handler.WrongRange=true;
    await Refused(()=>cache.AcquireEncodedAsync(spec,null),"wrong content range rejected");
    Check(new FileInfo(got.Path+".part").Length==prefix,"wrong range leaves partial unchanged");
    handler.WrongRange=false;File.Delete(got.Path+".part");
    handler.ShortBody=true;
    try{await cache.AcquireEncodedAsync(spec,null);throw new Exception("short response accepted");}
    catch(IOException){Check(true,"interrupted body remains resumable");}
    Check(!File.Exists(got.Path)&&File.Exists(got.Path+".part"),"no final on short response");
    handler.ShortBody=false;
    var recovered=await cache.AcquireEncodedAsync(spec,null);
    Check(recovered.Bytes==block.Length,"resume after short response");
    File.Delete(got.Path);
    // Archive window points to encoded bytes at an arbitrary offset; no full archive copy.
    var archived=await cache.AcquireEncodedAsync(spec with {ArchiveKey=new string('a',32),ArchiveOffset=100},null);
    Check(handler.LastRangeFrom==100&&archived.Bytes==block.Length,"archive range acquisition by same EKey");
    File.Delete(got.Path);
    await Refused(()=>cache.AcquireEncodedAsync(spec with { ContentKey=new string('0',32) },null),"decoded CKey mismatch refused");
    // Multi-chunk fixture: header EKey + compressed chunk hash + decoded CKey.
    byte[] raw=new byte[plain.Length+1];raw[0]=(byte)'N';plain.CopyTo(raw,1);
    byte[] table=new byte[36];"BLTE"u8.CopyTo(table);
    BinaryPrimitives.WriteInt32BigEndian(table.AsSpan(4),36);
    table[8]=15;table[11]=1;
    BinaryPrimitives.WriteInt32BigEndian(table.AsSpan(12),raw.Length);
    BinaryPrimitives.WriteInt32BigEndian(table.AsSpan(16),plain.Length);
    MD5.HashData(raw).CopyTo(table,20);
    var multi=table.Concat(raw).ToArray();
    var multiPath=Path.Combine(root,"synthetic-multi");
    File.WriteAllBytes(multiPath,multi);
    var ms=spec with { EncodingKey=Md5(table),EncodedBytes=multi.Length };
    HistoricalCdnCache.ValidateEncoded(multiPath,ms);
    Check(true,"multi-block table and chunk checksum verified");
    multi[^1]^=1;File.WriteAllBytes(multiPath,multi);
    await Refused(()=>Task.Run(()=>HistoricalCdnCache.ValidateEncoded(multiPath,ms)),
        "modified chunk refused despite unchanged header hash");
    // Real encoding manifests can contain a compressed chunk >64 MiB.
    // Generate a 65 MiB zero-filled N block without a chunk-sized allocation.
    const int largeSize=65*1024*1024;
    byte[] zeros=new byte[1024*1024];
    using var decodedHash=IncrementalHash.CreateHash(HashAlgorithmName.MD5);
    using var compressedHash=IncrementalHash.CreateHash(HashAlgorithmName.MD5);
    compressedHash.AppendData(new byte[]{(byte)'N'});
    for(int j=0;j<65;j++){decodedHash.AppendData(zeros);compressedHash.AppendData(zeros);}
    byte[] largeTable=new byte[36];
    "BLTE"u8.CopyTo(largeTable);
    BinaryPrimitives.WriteInt32BigEndian(largeTable.AsSpan(4),36);
    largeTable[8]=15;largeTable[11]=1;
    BinaryPrimitives.WriteInt32BigEndian(largeTable.AsSpan(12),largeSize+1);
    BinaryPrimitives.WriteInt32BigEndian(largeTable.AsSpan(16),largeSize);
    compressedHash.GetHashAndReset().CopyTo(largeTable,20);
    string largePath=Path.Combine(root,"synthetic-large-chunk");
    using(var large=new FileStream(largePath,FileMode.CreateNew,FileAccess.Write))
    {
        large.Write(largeTable);large.WriteByte((byte)'N');
        for(int j=0;j<65;j++)large.Write(zeros);
    }
    var largeSpec=new HistoricalCdnCache.ObjectSpec("large encoding fixture",Md5(largeTable),
        37L+largeSize,Convert.ToHexString(decodedHash.GetHashAndReset()).ToLowerInvariant(),largeSize);
    HistoricalCdnCache.ValidateEncoded(largePath,largeSpec);
    Check(true,"65 MiB BLTE chunk streaming encoded and decoded checksum verification");
    using(var corrupt=new FileStream(largePath,FileMode.Open,FileAccess.Write))
    {corrupt.Position=corrupt.Length-1;corrupt.WriteByte(1);}
    await Refused(()=>Task.Run(()=>HistoricalCdnCache.ValidateEncoded(largePath,largeSpec)),
        "large chunk tail corruption refused");
    // Download v1 fixture: two identical EKeys and one unrelated OSX key.
    byte[] dlHeader=new byte[11];"DL"u8.CopyTo(dlHeader);dlHeader[2]=1;dlHeader[3]=16;
    BinaryPrimitives.WriteInt32BigEndian(dlHeader.AsSpan(5),3);
    BinaryPrimitives.WriteUInt16BigEndian(dlHeader.AsSpan(9),2);
    using var dl=new MemoryStream();dl.Write(dlHeader);
    byte[] otherKey=MD5.HashData("other object"u8);
    foreach(var k in new[]{Convert.FromHexString(key),Convert.FromHexString(key),otherKey})
    {
        dl.Write(k);dl.WriteByte(0);
        byte[] n=new byte[4];BinaryPrimitives.WriteInt32BigEndian(n,block.Length);dl.Write(n);dl.WriteByte(0);
    }
    void Tag(string name,byte mask)
    {
        dl.Write(Encoding.UTF8.GetBytes(name));dl.WriteByte(0);dl.WriteByte(0);dl.WriteByte(1);dl.WriteByte(mask);
    }
    Tag("Windows",0xc0);Tag("OSX",0x20);
    var inventory=TactManifestReader.ReadDownloadInventory(dl.ToArray());
    Check(inventory.Summary.SelectedEntries==2&&inventory.Objects.Count==1&&
        inventory.UniqueBytes==block.Length,"deduplicate selected encoded objects without losing exact bytes");
    var cached=await cache.AcquireEncodedAsync(spec,null);
    var seen=cache.ReviewVerifiedDataCache(inventory.Objects);
    Check(seen.Objects==1&&seen.Bytes==block.Length,"verified cache bytes only; canonical EKey reuse");
    // Synthetic CDN index with authentic format hashes but a mismatched size hint.
    byte[] index=new byte[1024+24+28];
    byte[] indexObjectKey=Convert.FromHexString(key);
    indexObjectKey.CopyTo(index,0);
    BinaryPrimitives.WriteInt32BigEndian(index.AsSpan(16),block.Length);
    BinaryPrimitives.WriteUInt32BigEndian(index.AsSpan(20),100);
    indexObjectKey.CopyTo(index,1024);
    MD5.HashData(index.AsSpan(0,1024)).AsSpan(0,8).CopyTo(index.AsSpan(1040));
    int footer=1048;
    MD5.HashData(index.AsSpan(1024,24)).AsSpan(0,8).CopyTo(index.AsSpan(footer));
    index[footer+8]=1;index[footer+11]=1;index[footer+12]=4;
    index[footer+13]=4;index[footer+14]=16;index[footer+15]=8;
    BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(footer+16),1);
    byte[] footerInput=new byte[20];index.AsSpan(footer+8,12).CopyTo(footerInput);
    MD5.HashData(footerInput).AsSpan(0,8).CopyTo(index.AsSpan(footer+20));
    string indexKey=Md5(index[footer..]);
    using(var indexHttp=new HttpClient(new Fixture(index)))
    {
        var indexCache=new HistoricalCdnCache(root,indexHttp);
        var ix=await indexCache.AcquireIndexAsync(indexKey,index.Length+512);
        Check(ix.Bytes==index.Length,"authenticated index accepted despite inaccurate configuration size hint");
        var parsed=TactManifestReader.ValidateIndex(File.ReadAllBytes(ix.Path),indexKey);
        Check(TactManifestReader.EnumerateIndex(index,parsed).Single().Offset==100,
            "authenticated index record offset retained");
    }
    index[0]^=1;
    using(var badIndexHttp=new HttpClient(new Fixture(index)))
    {
        var badRoot=Path.Combine(root,"corrupt-index");Directory.CreateDirectory(badRoot);
        await Refused(()=>new HistoricalCdnCache(badRoot,badIndexHttp).AcquireIndexAsync(indexKey,index.Length+512),
            "index page corruption refused despite size-hint accommodation");
    }
    Check(CascRecordAssembly.Lookup3("hello"u8,0)==885767278u,"independent public lookup3 reference vector");
    using(var local=new MemoryStream())
    {
        var one=CascRecordAssembly.Append(local,cached.Path,spec);
        var two=CascRecordAssembly.Append(local,cached.Path,spec);
        Check(one.Offset==0&&two.Offset==block.Length+30&&local.Length==2L*(block.Length+30),
            "append-only local records preserve exact offsets and size");
        CascRecordAssembly.Readback(local,one);CascRecordAssembly.Readback(local,two);
        Check(true,"two stored local records round-trip");
        local.Position=local.Length-1;local.WriteByte((byte)(block[^1]^1));
        await Refused(()=>Task.Run(()=>CascRecordAssembly.Readback(local,two)),"local record payload tampering refused");
    }
    // Real native segment rollover with two unique, verified synthetic BLTE objects.
    byte[] secondBlock=(byte[])block.Clone();secondBlock[^1]^=1;
    var secondKey=Md5(secondBlock);
    using(var secondHttp=new HttpClient(new Fixture(secondBlock)))
    {
        await new HistoricalCdnCache(root,secondHttp).AcquireEncodedAsync(new("second fixture",secondKey,secondBlock.Length),null);
    }
    var sources=new HistoricalBulkAcquisition.Source[]{
        new(new Guid(Convert.FromHexString(key)),block.Length,null,0),
        new(new Guid(Convert.FromHexString(secondKey)),secondBlock.Length,null,0)};
    var planned=CascSegmentAssembly.Plan(sources,480+30+block.Length);
    Check(planned.Segments==2&&planned.Objects==2&&planned.IndexBytes==16L*0x30000,
        "exact two-segment and 16-bucket capacity plan");
    var store=CascSegmentAssembly.Write(root,sources,true,Array.Empty<string?>(),default,480+30+block.Length);
    Check(store.Layout==planned,"written layout equals capacity plan");
    await IndependentReadback(store,root);
    await Refused(()=>Task.Run(()=>CascSegmentAssembly.Plan(new[]{sources[0],sources[0]})),
        "truncated key collision refused before writes");
    Check(HistoricalInstallation.SafeLooseName("Wow.exe")=="_retail_/Wow.exe"&&
        HistoricalInstallation.SafeLooseName("_retail_/Data/example")=="_retail_/Data/example","safe relative retail paths");
    foreach(var bad in new[]{"../Wow.exe","C:/Wow.exe","/Wow.exe","Wow.exe:stream","CON.txt","foo/../Wow.exe","x. "})
        await Refused(()=>Task.Run(()=>HistoricalInstallation.SafeLooseName(bad)),"unsafe loose path refused");
    var versions=RetailVersionCatalog.Parse(Encoding.UTF8.GetBytes("""
      {"wow":[{"version":"12.1.7.71319","build_config":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","cdn_config":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"},
      {"version":"12.1.5.70961","build_config":"cccccccccccccccccccccccccccccccc","cdn_config":"dddddddddddddddddddddddddddddddd"},
      {"version":"12.1.7.71319","build_config":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","cdn_config":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"},
      {"version":"12.1.6.71240","build_config":"not-a-key","cdn_config":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"}],
      "wowt":[{"version":"13.0.0.80000","build_config":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","cdn_config":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"}]}
      """));
    Check(versions.Count==2&&versions[0].ValidatedPipeline&&versions[1].Version=="12.1.7.71319"&&!versions[1].ValidatedPipeline,
        "specific Retail versions selectable; required immutable profile cannot be replaced; invalid and PTR records excluded");
    string metadata="build-name = WOW-71319patch12.1.7_Retail\nbuild-uid = wow\n";
    foreach(string field in new[]{"install","download","size","encoding"})
        metadata+=field+" = "+new string('a',32)+" "+new string('b',32)+"\n"+field+"-size = 20 20\n";
    Check(HistoricalCdnCache.ParseMetadataForVersion(metadata,"12.1.7.71319").Count==4,
        "exact non-required Retail build metadata accepted");
    await Refused(()=>Task.Run(()=>HistoricalCdnCache.ParseMetadataForVersion(metadata,"12.1.7.71240")),
        "different requested version cannot silently substitute current build");
    Console.WriteLine($"R243_CACHE_SYNTHETIC_PASS checks={checks}");
}
finally{Directory.Delete(root,true);}

sealed class Fixture(byte[] data):HttpMessageHandler
{
    public int Calls;
    public long? LastRangeFrom;
    public bool IgnoreRange,WrongRange,ShortBody;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
    {
        if(req.RequestUri!.Host!="eu.cdn.blizzard.com"||req.RequestUri.Scheme!="https")
            throw new Exception("Unexpected host");
        Calls++;
        var range=req.Headers.Range?.Ranges.Single();
        LastRangeFrom=range?.From;
        bool archive=LastRangeFrom>=100;
        long from=range?.From??0;
        int skip=archive?0:(int)from;
        bool partial=range is not null&&!IgnoreRange;
        if(!partial){from=0;skip=0;}
        byte[] payload=data[skip..];
        var answer=new HttpResponseMessage(partial?HttpStatusCode.PartialContent:HttpStatusCode.OK);
        if(ShortBody)
        {
            // StreamContent supplies the declared complete length but EOF early.
            answer.Content=new StreamContent(new MemoryStream(payload[..(payload.Length/2)]));
            answer.Content.Headers.ContentLength=payload.Length;
        }
        else answer.Content=new ByteArrayContent(payload);
        if(partial)
            answer.Content.Headers.ContentRange=new ContentRangeHeaderValue(
                WrongRange?from+1:from,archive?from+data.Length-1:data.Length-1,
                archive?from+data.Length+100:data.Length);
        return Task.FromResult(answer);
    }
}
