#:property PublishAot=false
#:property PublishTrimmed=false
// .NET 10 file-based check. Load the assembly installed by Inno, never a source-tree copy.
using System.Reflection;
using System.Security.Cryptography;
if(Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT")!="github-hosted")throw new InvalidOperationException();
var root=@"C:\Nexus";
var app=Assembly.LoadFrom(Path.Combine(root,"Nexus.dll"));
const BindingFlags flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
MethodInfo Method(string type,string name)=>app.GetType("ResetExplode."+type,true)!.GetMethod(name,flags)!;
var plan=Method("SetupPlan","Preset").Invoke(null,["Personalizado"]);
string xml=(string)Method("AnswerFile","Generate").Invoke(null,[plan,null,false,null])!;
Method("AnswerFile","Validate").Invoke(null,[xml,xml]);
if(!xml.Contains("cd033fc466bf3ba68c0799eda70796cbb4b7114d")||xml.Contains("<Password")||xml.Contains("<ProductKey"))
    throw new Exception("Unexpected answer");
Console.WriteLine("PASS installed Schneegans XML");
var dir=Directory.CreateTempSubdirectory("nx-installed-");
var file=Path.Combine(dir.FullName,"input.img");
var dest=Path.Combine(dir.FullName,"output.img");
var data=new byte[1048576];
data[510]=85;data[511]=170;data[^1]=0x7b;
File.WriteAllBytes(file,data);
Task Copy(CancellationToken token)=> (Task)Method("RufusProbe","CopyImage").Invoke(null,[file,dest,null,token])!;
Task Inspect()=> (Task)Method("RufusProbe","Inspect").Invoke(null,[file,CancellationToken.None])!;
var result=Inspect();
await result;
var record=result.GetType().GetProperty("Result")!.GetValue(result)!;
var hashes=(string[])record.GetType().GetProperty("Digests")!.GetValue(record)!;
if(hashes.Length!=4||hashes[2]!=Convert.ToHexStringLower(SHA256.HashData(data)))throw new Exception("Reader");
try {await Copy(new CancellationToken(true));throw new Exception("Cancellation");}
catch(OperationCanceledException) {}
if(File.Exists(dest))throw new Exception("Output after cancel");
await Copy(default);
try {await Copy(default);throw new Exception("Overwrite");}
catch(IOException) {}
if(!File.ReadAllBytes(dest).SequenceEqual(data)||dir.GetFiles("*.partial").Length!=0)throw new Exception("WriteDrive");
Console.WriteLine("PASS installed Nexus.dll native IMG analysis, original WriteDrive, readback, cancellation and replay refusal");
var locale=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Nexus Engines","Rufus-4.16.2445","embedded.loc");
var original=File.ReadAllBytes(locale);
try {
    foreach(bool missing in new[]{true,false})
    {
        if(missing)File.Delete(locale);else File.WriteAllBytes(locale,[0]);
        try {await Inspect();throw new Exception("Unverified resource accepted");}
        catch(InvalidDataException) {}
    }
} finally {File.WriteAllBytes(locale,original);}
Console.WriteLine("PASS absent and modified Rufus resources refused");

var volume=Environment.GetEnvironmentVariable("NEXUS_MEDIA_VOLUME")!;
var disk=new DriveInfo(volume);
Console.WriteLine($"VHDX {disk.RootDirectory.FullName} {disk.DriveFormat} label={disk.VolumeLabel} bytes={disk.TotalSize}");
if(!disk.RootDirectory.FullName.Equals(volume,StringComparison.OrdinalIgnoreCase)||disk.DriveFormat!="FAT32"||
   !disk.VolumeLabel.Equals("NXMEDIA",StringComparison.OrdinalIgnoreCase)||disk.TotalSize>268435456)
    throw new Exception("Isolated volume unavailable");
// Redirect only this ephemeral test process, after the SDK and DD checks.
Environment.SetEnvironmentVariable("TMP",volume,EnvironmentVariableTarget.Process);
if(!Path.GetTempPath().Equals(volume,StringComparison.OrdinalIgnoreCase))throw new Exception("Unexpected temporary volume");
var iso=Environment.GetEnvironmentVariable("NEXUS_MEDIA_ISO")!;
Task<string> Assemble(string path,string answer,CancellationToken ct)=>
    (Task<string>)Method("VirtualMedia","Assemble").Invoke(null,[path,plan,answer,null,ct])!;
try{await Assemble(Environment.GetEnvironmentVariable("NEXUS_TEST_ISO")!,xml,default);throw new Exception("Unapproved ISO accepted");}
catch(InvalidDataException){}
try{await Assemble(iso,xml,new CancellationToken(true));throw new Exception("Cancellation ignored");}
catch(OperationCanceledException){}
using var mid=new CancellationTokenSource();
var stages=Directory.GetDirectories(Path.GetTempPath(),"NexusMedia-*");
try
{
    await (Task<string>)Method("VirtualMedia","Assemble").Invoke(null,[iso,plan,xml,new StopAfterBlock(mid),mid.Token])!;
    throw new Exception("Cancellation after write ignored");
}
catch(OperationCanceledException) when(mid.IsCancellationRequested){}
if(Directory.GetDirectories(Path.GetTempPath(),"NexusMedia-*").Except(stages).Any())
    throw new Exception("Incomplete stage retained");
Console.WriteLine("PASS installed cancellation after original Rufus write and staging cleanup");
var media=await Assemble(iso,xml,default);
if(!File.ReadAllBytes(Path.Combine(media,"autounattend.xml")).SequenceEqual(System.Text.Encoding.UTF8.GetBytes(xml))||
   !File.ReadAllBytes(Path.Combine(media,"sources","install.wim")).SequenceEqual(File.ReadAllBytes(Environment.GetEnvironmentVariable("NEXUS_TEST_WIM")!)))
    throw new Exception("Readback");
Console.WriteLine("PASS installed ISO + Schneegans + Rufus ExtractISO + verified EFI/GRUB/WIM/XML on disposable runner");

sealed class StopAfterBlock(CancellationTokenSource stop):IProgress<string>
{
    public void Report(string step)
    {
        if(step.EndsWith(" bytes extraídos",StringComparison.Ordinal))stop.Cancel();
    }
}
