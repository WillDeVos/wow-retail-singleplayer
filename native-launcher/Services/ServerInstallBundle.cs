using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

// Actual local package expansion. Does not execute archives, binaries, SQL or
// service units. Only a fresh per-operation directory is ever removed on failure.
internal static class ServerInstallBundle
{
    internal const long MaxArchiveBytes=8L*1024*1024*1024;
    internal const long MaxExpandedBytes=16L*1024*1024*1024;
    private const int MaxEntries=20000;
    private static readonly UTF8Encoding Utf8=new(false,true);
    private static readonly Regex Segment=new(@"^[A-Za-z0-9._-]{1,120}$",RegexOptions.CultureInvariant);
    private static readonly Regex Device=new(@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    internal sealed record Result(string DirectoryPath,string Instance,string PackageSha256,
        int Files,long ExpandedBytes);

    internal static bool Supported(string? name)=>name is not null &&
        (name.EndsWith(".tar.gz",StringComparison.OrdinalIgnoreCase)||
         name.EndsWith(".tgz",StringComparison.OrdinalIgnoreCase)||
         name.EndsWith(".zip",StringComparison.OrdinalIgnoreCase));

    internal static Result Prepare(string archive,string expectedSha256,string privateRoot,
        CancellationToken ct)
    {
        if(!Supported(archive)||expectedSha256.Length!=64||!expectedSha256.All(Uri.IsHexDigit)
            ||!Path.IsPathFullyQualified(privateRoot))
            throw new InvalidDataException("A verified supported server archive is required.");
        ct.ThrowIfCancellationRequested();
        using var source=new FileStream(archive,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(source.Length<=0||source.Length>MaxArchiveBytes)
            throw new InvalidDataException("Archive size outside limits.");
        var actual=Convert.ToHexString(SHA256.HashData(source));
        if(!actual.Equals(expectedSha256,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Archive digest mismatch.");
        source.Position=0;
        var root=Path.GetFullPath(privateRoot);
        RefuseLinks(root);
        Directory.CreateDirectory(root);
        RefuseLinks(root);
        var instance="wowrs_"+Guid.NewGuid().ToString("N")[..16];
        var pending=Path.Combine(root,instance+".part");
        var final=Path.Combine(root,instance);
        if(Directory.Exists(pending)||File.Exists(pending)||Directory.Exists(final)||File.Exists(final))
            throw new IOException("Fresh instance path is unavailable.");
        Directory.CreateDirectory(pending);
        try
        {
            var payload=Directory.CreateDirectory(Path.Combine(pending,"payload")).FullName;
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int files=0,entries=0;
            long total=0;
            void Extract(string name,bool directory,long length,Stream? data)
            {
                ct.ThrowIfCancellationRequested();
                if(++entries>MaxEntries)throw new InvalidDataException("Too many archive entries.");
                var dest=EntryPath(payload,name,directory);
                if(!seen.Add(dest))throw new InvalidDataException("Duplicate archive entry.");
                if(directory)
                {
                    if(length!=0)throw new InvalidDataException("Unexpected directory data.");
                    Directory.CreateDirectory(dest);
                    return;
                }
                if(length<0||length>MaxExpandedBytes-total||data is null)
                    throw new InvalidDataException("Archive expansion limit exceeded.");
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                using var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                var buffer=new byte[65536];
                long remaining=length;
                while(remaining>0)
                {
                    ct.ThrowIfCancellationRequested();
                    var n=data.Read(buffer,0,(int)Math.Min(remaining,buffer.Length));
                    if(n==0)throw new InvalidDataException("Truncated archive data.");
                    output.Write(buffer,0,n);remaining-=n;
                }
                if(data.ReadByte()!=-1)throw new InvalidDataException("Archive entry exceeds declared size.");
                total+=length;files++;
            }
            if(archive.EndsWith(".zip",StringComparison.OrdinalIgnoreCase))
            {
                using var zip=new ZipArchive(source,ZipArchiveMode.Read,true);
                foreach(var entry in zip.Entries)
                {
                    var directory=entry.FullName.EndsWith("/",StringComparison.Ordinal);
                    var unixType=(entry.ExternalAttributes>>16)&0xf000;
                    if((entry.ExternalAttributes&0x400)!=0||
                        unixType!=0&&unixType!=(directory?0x4000:0x8000))
                        throw new InvalidDataException("Archive links or special files refused.");
                    if(directory)Extract(entry.FullName,true,entry.Length,null);
                    else {using var data=entry.Open();Extract(entry.FullName,false,entry.Length,data);}
                }
            }
            else
            {
                using var gzip=new GZipStream(source,CompressionMode.Decompress,true);
                using var tar=new TarReader(gzip);
                while(tar.GetNextEntry() is {} entry)
                {
                    if(entry.EntryType==TarEntryType.Directory)
                        Extract(entry.Name,true,entry.Length,null);
                    else if(entry.EntryType is TarEntryType.RegularFile or TarEntryType.V7RegularFile)
                        Extract(entry.Name,false,entry.Length,entry.DataStream);
                    else throw new InvalidDataException("Archive links or special files refused.");
                }
            }
            foreach(var name in new[]{"worldserver","bnetserver"})
            {
                var executable=Path.Combine(payload,"bin",name);
                if(!File.Exists(executable)||new FileInfo(executable).Length==0)
                    throw new InvalidDataException("Expected Linux bin layout missing.");
            }
            var review=Directory.CreateDirectory(Path.Combine(pending,"review")).FullName;
            WriteReview(payload,review,instance,actual);
            ExportProvisioner(review);
            ExportPayloadManifest(payload,review,actual);
            ct.ThrowIfCancellationRequested();
            Directory.Move(pending,final); // atomic same-volume promotion; no overwrite.
            return new(final,instance,actual,files,total);
        }
        catch
        {
            // This GUID-owned directory was freshly created by this call.
            // No archive links are permitted; never touch a prior instance.
            if(Directory.Exists(pending))Directory.Delete(pending,true);
            throw;
        }
    }

    private static void RefuseLinks(string path)
    {
        for(var dir=new DirectoryInfo(path);dir is not null;dir=dir.Parent)
            if(dir.Exists&&(dir.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Linked preparation directory refused.");
    }
    private static string EntryPath(string payload,string name,bool directory)
    {
        if(directory&&name.EndsWith("/",StringComparison.Ordinal))name=name[..^1];
        // Reject Windows aliases, traversal, backslashes, streams, absolute
        // names, trailing dots/spaces and case-insensitive duplicate paths.
        if(name.Length>512)throw new InvalidDataException("Archive path too long.");
        var parts=name.Split('/');
        if(parts.Any(p=>p is "." or ".."||!Segment.IsMatch(p)||p.EndsWith('.')||Device.IsMatch(p)))
            throw new InvalidDataException("Unsafe archive path.");
        var dest=Path.GetFullPath(Path.Combine(payload,Path.Combine(parts)));
        if(!dest.StartsWith(payload+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Archive path escaped payload.");
        return dest;
    }

    private static void ExportPayloadManifest(string payload,string review,string packageSha256)
    {
        var files=new List<object>();
        foreach(var file in Directory.EnumerateFiles(payload,"*",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal))
        {
            using var input=File.OpenRead(file);
            files.Add(new {path=Path.GetRelativePath(payload,file).Replace('\\','/'),bytes=input.Length,
                sha256=Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant()});
        }
        var manifest=Path.Combine(review,"payload-manifest.json");
        File.WriteAllText(manifest,System.Text.Json.JsonSerializer.Serialize(new {schema=1,package_sha256=packageSha256.ToLowerInvariant(),files}),Utf8);
        using var check=File.OpenRead(manifest);
        File.WriteAllText(Path.Combine(review,"payload-manifest.sha256"),Convert.ToHexString(SHA256.HashData(check)).ToLowerInvariant()+"\n",Utf8);
    }

    private static void ExportProvisioner(string review)
    {
        using var source=typeof(ServerInstallBundle).Assembly.GetManifestResourceStream("WoWRS.ProvisionPrivateTrinityCore.py")
            ??throw new InvalidDataException("Bundled provisioner missing.");
        using var output=new FileStream(Path.Combine(review,"ProvisionPrivateTrinityCore.py"),FileMode.CreateNew,FileAccess.Write);
        source.CopyTo(output);
    }

    private static void WriteReview(string payload,string review,string instance,string digest)
    {
        var schemas=new[]{"auth","characters","world","hotfixes"};
        string Schema(string kind)=>instance+"_"+kind;
        // Exact fresh names; no IF NOT EXISTS, DROP, shared defaults, root
        // credentials or grants. SQL is not executed by the launcher.
        File.WriteAllText(Path.Combine(review,"create-databases.sql"),
            string.Join("\n",schemas.Select(s=>"CREATE DATABASE "+Schema(s)+" CHARACTER SET utf8mb4;"))+"\n",Utf8);
        // Exact per-instance account, local TCP only. Escape database-grant
        // pattern underscores so privileges cannot cover adjacent instances.
        File.WriteAllText(Path.Combine(review,"grant-database-access.sql"),
            string.Join("\n",schemas.Select(s=>"GRANT ALL PRIVILEGES ON `"+
                Schema(s).Replace("_","\\_",StringComparison.Ordinal)+"`.* TO \'"+instance+"\'@\'127.0.0.1\';"))+"\n",Utf8);
        var values=new Dictionary<string,string>
        {
            ["LoginDatabaseInfo"]=Schema("auth"),
            ["CharacterDatabaseInfo"]=Schema("characters"),
            ["WorldDatabaseInfo"]=Schema("world"),
            ["HotfixDatabaseInfo"]=Schema("hotfixes")
        };
        foreach(var service in new[]{"worldserver","bnetserver"})
        {
            var template=Path.Combine(payload,"etc",service+".conf.dist");
            if(!File.Exists(template)||new FileInfo(template).Length>4*1024*1024)
                throw new InvalidDataException("Required bounded configuration template missing.");
            var config=File.ReadAllText(template,Utf8).Replace("\r\n","\n",StringComparison.Ordinal);
            if(config.Contains('\r'))throw new InvalidDataException("Invalid template line endings.");
            foreach(var pair in values.Where(p=>service=="worldserver"||p.Key=="LoginDatabaseInfo"))
            {
                var rx=new Regex(@"(?m)^[ \t]*"+Regex.Escape(pair.Key)+@"[ \t]*=[^\r\n]*$");
                if(rx.Matches(config).Count!=1)
                    throw new InvalidDataException("Required unique database configuration key missing.");
                config=rx.Replace(config,pair.Key+" = \"127.0.0.1;3306;"+instance+";REVIEW_DB_PASSWORD;"+pair.Value+"\"");
            }
            File.WriteAllText(Path.Combine(review,service+".conf.review"),config,Utf8);
            var target="%h/wowrs-instances/"+instance;
            var unit="[Unit]\nDescription=Private TrinityCore "+service+" "+instance+
                "\n[Service]\nType=simple\nWorkingDirectory="+target+
                "\nExecStart="+target+"/bin/"+service+" -c "+target+"/etc/"+service+
                ".conf\nNoNewPrivileges=true\nRestart=no\n[Install]\nWantedBy=default.target\n";
            File.WriteAllText(Path.Combine(review,service+".service.review"),unit,Utf8);
        }
        File.WriteAllText(Path.Combine(review,"receipt.txt"),
            "Package SHA256: "+digest+"\nInstance: "+instance+
            "\nLOCAL PREPARATION ONLY. Not deployed. SQL not executed. Account creation with a securely entered password, application of the reviewed grants, schema imports, executable modes, dependencies and service paths require separate verified provisioning.\n",Utf8);
    }
}
