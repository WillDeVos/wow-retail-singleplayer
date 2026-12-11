using System.IO;
using System.IO.Compression;
using System.Formats.Tar;
using System.Security.Cryptography;
using System.Text;

namespace WoWRetailLauncher.Services;

internal static class ServerInstallBundleSelfTest
{
    internal static bool Run()
    {
        var root=Path.Combine(Path.GetTempPath(),"wowrs-r232-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var output=Path.Combine(root,"instances");
            Directory.CreateDirectory(output);
            var sentinel=Path.Combine(output,"existing.txt");
            File.WriteAllText(sentinel,"keep");
            var good=Path.Combine(root,"good.zip");
            var bad=Path.Combine(root,"bad.zip");
            var incomplete=Path.Combine(root,"incomplete.zip");
            var goodTar=Path.Combine(root,"good.tar.gz");
            var linked=Path.Combine(root,"linked.zip");
            var duplicate=Path.Combine(root,"duplicate.zip");
            var content=new Dictionary<string,string>{
                ["bin/worldserver"]="synthetic world",
                ["bin/bnetserver"]="synthetic bnet",
                ["etc/worldserver.conf.dist"]="LoginDatabaseInfo = \"example\"\nCharacterDatabaseInfo = \"example\"\nWorldDatabaseInfo = \"example\"\nHotfixDatabaseInfo = \"example\"\n",
                ["etc/bnetserver.conf.dist"]="LoginDatabaseInfo = \"example\"\r\n"
            };
            void Zip(string path,bool escape,bool missing)
            {
                using var zip=ZipFile.Open(path,ZipArchiveMode.Create);
                foreach(var pair in content.Where(p=>!missing||p.Key!="etc/bnetserver.conf.dist"))
                {
                    using var writer=new StreamWriter(zip.CreateEntry(pair.Key).Open(),new UTF8Encoding(false));
                    writer.Write(pair.Value);
                }
                if(escape){using var writer=new StreamWriter(zip.CreateEntry("../escape.txt").Open());writer.Write("bad");}
            }
            Zip(good,false,false);Zip(bad,true,false);Zip(incomplete,false,true);
            Zip(linked,false,false);Zip(duplicate,false,false);
            using(var zip=ZipFile.Open(linked,ZipArchiveMode.Update))
            {
                var link=zip.CreateEntry("bin/linked");
                link.ExternalAttributes=unchecked((int)0xA1FF0000);
                using var writer=new StreamWriter(link.Open());writer.Write("outside");
            }
            using(var zip=ZipFile.Open(duplicate,ZipArchiveMode.Update))
            {using var writer=new StreamWriter(zip.CreateEntry("BIN/worldserver").Open());writer.Write("duplicate");}
            using(var target=File.Create(goodTar))
            using(var gzip=new GZipStream(target,CompressionMode.Compress))
            using(var tar=new TarWriter(gzip))
                foreach(var pair in content)
                {
                    using var data=new MemoryStream(Encoding.UTF8.GetBytes(pair.Value));
                    var entry=new PaxTarEntry(TarEntryType.RegularFile,pair.Key){DataStream=data};
                    tar.WriteEntry(entry);
                }
            string Hash(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
            var first=ServerInstallBundle.Prepare(good,Hash(good),output,CancellationToken.None);
            var second=ServerInstallBundle.Prepare(goodTar,Hash(goodTar),output,CancellationToken.None);
            var before=Directory.GetFileSystemEntries(output).Length;
            bool Refuses(string path,string hash)
            {
                try{ServerInstallBundle.Prepare(path,hash,output,CancellationToken.None);return false;}
                catch(InvalidDataException){return true;}
            }
            var refused=Refuses(bad,Hash(bad))&&Refuses(incomplete,Hash(incomplete))
                &&Refuses(linked,Hash(linked))&&Refuses(duplicate,Hash(duplicate))&&Refuses(good,new string('0',64));
            var sql=File.ReadAllText(Path.Combine(first.DirectoryPath,"review","create-databases.sql"));
            var config=File.ReadAllText(Path.Combine(first.DirectoryPath,"review","worldserver.conf.review"));
            var unit=File.ReadAllText(Path.Combine(first.DirectoryPath,"review","worldserver.service.review"));
            var manifest=Path.Combine(first.DirectoryPath,"review","payload-manifest.json");
            using var manifestStream=File.OpenRead(manifest);
            var manifestHash=Convert.ToHexString(SHA256.HashData(manifestStream)).ToLowerInvariant();
            manifestStream.Close();
            var transfer=ServerInstallBundle.CreateTransport(first,CancellationToken.None);
            bool transferValid;
            using(var archive=ZipFile.OpenRead(transfer.FilePath))
                transferValid=archive.Entries.Count==first.Files+2&&archive.GetEntry("payload/bin/worldserver") is not null
                    &&archive.GetEntry("review/payload-manifest.json") is not null
                    &&archive.GetEntry("review/ProvisionPrivateTrinityCore.py") is not null
                    &&archive.Entries.All(e=>!e.FullName.EndsWith(".conf.review"));
            var binary=Path.Combine(first.DirectoryPath,"payload","bin","worldserver");
            var original=File.ReadAllBytes(binary);
            File.AppendAllText(binary,"changed");
            bool tamperRefused=false;
            try{ServerInstallBundle.CreateTransport(first,CancellationToken.None);}
            catch(InvalidDataException){tamperRefused=true;}
            File.WriteAllBytes(binary,original);
            var unexpected=Path.Combine(first.DirectoryPath,"payload","unexpected.txt");
            File.WriteAllText(unexpected,"not in approved manifest");
            bool extraRefused=false;
            try{ServerInstallBundle.CreateTransport(first,CancellationToken.None);}
            catch(InvalidDataException){extraRefused=true;}
            File.Delete(unexpected);
            return transferValid&&tamperRefused&&extraRefused&&
                !Directory.EnumerateFiles(first.DirectoryPath,"*.part").Any()&&File.ReadAllText(Path.Combine(first.DirectoryPath,"review","payload-manifest.sha256")).Trim()==manifestHash
                &&File.ReadAllText(manifest).Contains("bin/worldserver")
                &&File.ReadAllText(Path.Combine(first.DirectoryPath,"review","ProvisionPrivateTrinityCore.py")).Contains("OFFICIAL_TDB_DIGEST_MISMATCH")
                &&first.Files==4&&second.Files==4&&first.Instance!=second.Instance
                &&File.ReadAllText(Path.Combine(second.DirectoryPath,"payload","bin","worldserver"))=="synthetic world"
                &&sql.Split('\n',StringSplitOptions.RemoveEmptyEntries).Length==4
                &&new[]{"auth","characters","world","hotfixes"}.All(s=>sql.Contains(first.Instance+"_"+s)&&config.Contains(first.Instance+"_"+s))
                &&config.Contains(first.Instance+";REVIEW_DB_PASSWORD")&&unit.Contains(first.Instance)
                &&!sql.Contains("DROP ")&&refused&&File.ReadAllText(sentinel)=="keep"
                &&Directory.GetFileSystemEntries(output).Length==before
                &&!Directory.GetDirectories(output,"*.part").Any()
                &&!File.Exists(Path.Combine(root,"escape.txt"));
        }
        finally{Directory.Delete(root,true);}
    }
}
