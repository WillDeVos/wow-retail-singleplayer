using WoWRetailLauncher.Services;

int total=0;
void Check(bool ok,string name)
{
    total++;
    if (!ok) throw new Exception("CACHE_TEST_FAILED: "+name);
    Console.WriteLine("PASS "+name);
}
var root=Path.Combine(Path.GetTempPath(),"wowrs-cache-policy-r242-"+Guid.NewGuid().ToString("N"));
var selected=Path.Combine(root,"shared");
var protectedGame=Path.Combine(root,"original-wow");
var preserved=Path.Combine(root,"retail-12.1.5.70961-20261212-deadbeef");
Directory.CreateDirectory(root);
try
{
    Check(ClientCachePolicy.Inspect(selected,0,protectedGame,preserved).Directory==selected,
        "accept absolute local directory without drive letter hardcoding");
    Check(ClientCachePolicy.Inspect(selected,17,protectedGame,preserved).MinimumBytes==
        ClientCachePolicy.CapacityReserve+17,"reserve plus incoming size");
    bool blocked=false;
    try{ClientCachePolicy.Inspect(Path.GetPathRoot(selected)!,0);}catch(InvalidOperationException){blocked=true;}
    Check(blocked,"refuse drive root");
    blocked=false;
    try{ClientCachePolicy.Inspect(Path.Combine(protectedGame,"cache"),0,protectedGame);}
    catch(InvalidOperationException){blocked=true;}
    Check(blocked,"refuse cache within original");
    blocked=false;
    try{ClientCachePolicy.Inspect(root,0,preserved);}
    catch(InvalidOperationException){blocked=true;}
    Check(blocked,"refuse cache parent of preserved client");
    blocked=false;
    try{ClientCachePolicy.Inspect("relative\\cache",0);}
    catch(InvalidOperationException){blocked=true;}
    Check(blocked,"refuse relative path");
    blocked=false;
    try{ClientCachePolicy.Inspect(selected,long.MaxValue);}
    catch(InvalidOperationException){blocked=true;}
    Check(blocked,"refuse overflow capacity");
    var privateRoot=ClientCachePolicy.PreparePrivateRoot(selected,0,protectedGame,preserved);
    Check(Directory.Exists(privateRoot),"create only scoped private cache after explicit selection");
    var sha=new string('a',64);
    var a=ClientCachePolicy.PackagePath(privateRoot,sha,"Server.zip");
    var b=ClientCachePolicy.PackagePath(privateRoot,sha.ToUpperInvariant(),"Server.zip");
    Check(a==b && a.Contains(Path.Combine("packages","aa",sha)),
        "same checksum and filename reuse across release tags");
    blocked=false;
    try{ClientCachePolicy.PackagePath(privateRoot,sha,"..\\bad.zip");}
    catch(InvalidOperationException){blocked=true;}
    Check(blocked,"reject traversal filename");
    blocked=false;
    try{ClientCachePolicy.PackagePath(privateRoot,"not-hash","ok.zip");}
    catch(InvalidOperationException){blocked=true;}
    Check(blocked,"reject invalid hash");
    Check(!Directory.Exists(protectedGame)&&!Directory.Exists(preserved),
        "no original or client vault folders touched");
    Console.WriteLine("R242 cache policy "+total+"/"+total+" PASS");
}
finally {Directory.Delete(root,true);}
