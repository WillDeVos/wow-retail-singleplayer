using System.IO.Compression;
using System.Security.Cryptography;
using WoWRetailLauncher.Services;

if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"||args.Length!=1)
    throw new InvalidOperationException("Hosted disposable fixture only.");
if(!ServerInstallBundleSelfTest.Run())throw new InvalidOperationException("R232 extraction/rollback fixture failed.");
var root=Path.GetFullPath(args[0]);
Directory.CreateDirectory(root);
var zipPath=Path.Combine(root,"fixture.zip");
using(var zip=ZipFile.Open(zipPath,ZipArchiveMode.Create))
{
    var content=new Dictionary<string,string>{
        ["bin/worldserver"]="synthetic world",
        ["bin/bnetserver"]="synthetic bnet",
        ["etc/worldserver.conf.dist"]="LoginDatabaseInfo = \"example\"\nCharacterDatabaseInfo = \"example\"\nWorldDatabaseInfo = \"example\"\nHotfixDatabaseInfo = \"example\"\n",
        ["etc/bnetserver.conf.dist"]="LoginDatabaseInfo = \"example\"\n"
    };
    foreach(var pair in content)
    {
        using var writer=new StreamWriter(zip.CreateEntry(pair.Key).Open());
        writer.Write(pair.Value);
    }
}
var result=ServerInstallBundle.Prepare(zipPath,Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zipPath))),
    Path.Combine(root,"instances"),CancellationToken.None);
File.WriteAllText(Path.Combine(root,"instance.txt"),result.Instance);
foreach(var name in new[]{"create-databases.sql","grant-database-access.sql","worldserver.conf.review","bnetserver.conf.review"})
    File.Copy(Path.Combine(result.DirectoryPath,"review",name),Path.Combine(root,name));
Console.WriteLine("R232_ORIGINAL_BUNDLE_FIXTURE_PASS");
