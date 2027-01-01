using System.Security.Cryptography;
using ResetExplode;

static string Hex(byte[] b)=>Convert.ToHexStringLower(b);
var data=File.ReadAllBytes(args[0]);
string[] expected=[Hex(MD5.HashData(data)),Hex(SHA1.HashData(data)),Hex(SHA256.HashData(data)),Hex(SHA512.HashData(data))];
if(args.Length==2&&args[1]=="--wpf")
{
    // Run the actual internal client compiled inside Nexus.dll, not the linked test copy.
    var dll=System.Reflection.Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,"Nexus.dll"));
    var type=dll.GetType("ResetExplode.RufusProbe",true)!;
    var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
    var call=(Task)type.GetMethod("Inspect",flags)!.Invoke(null,[args[0],CancellationToken.None])!;
    await call;
    var value=call.GetType().GetProperty("Result")!.GetValue(call);
    var digests=(string[])type.GetProperty("Digests")!.GetValue(value)!;
    if(!digests.SequenceEqual(expected))throw new InvalidDataException("Native WPF digest mismatch");
    var entries=(Dictionary<string,string>)type.GetProperty("Entries")!.GetValue(value)!;
    if(!entries.ContainsKey("efi")||!entries.ContainsKey("answer"))throw new InvalidDataException("Missing files in UDF");
    Console.WriteLine("PASS Nexus.dll → isolated Rufus reader, four hashes, EFI and XML");
    return;
}
var dd=Path.ChangeExtension(args[0],"img");
File.Copy(args[0],dd);
var both=await Task.WhenAll(RufusProbe.Inspect(args[0],default),RufusProbe.Inspect(dd,default));
if(both.Any(p=>!expected.SequenceEqual(p.Digests))||both[1].Entries.Count!=0||both[1].Marker!=false)
    throw new Exception("Rufus versus .NET");
Console.WriteLine(string.Join(", ",both[0].Entries));
foreach(var (name,path) in new[]{("efi",args[1]),("grub",args[2]),("answer",args[3])})
    if(both[0].Entries.GetValueOrDefault(name)!=Hex(SHA256.HashData(File.ReadAllBytes(path))))
        throw new Exception($"ISO entry {name} missing or corrupt");
var boot=new byte[4096];
boot[510]=0x55; boot[511]=0xaa;
File.WriteAllBytes(dd,boot);
if((await RufusProbe.Inspect(dd,default)).Marker!=true)throw new Exception("Missing MBR marker");
foreach(var answer in new string?[]{null,"project"})
{
    try{both[0].CheckPlan(expected[2],answer);throw new Exception("Conflict");}
    catch(InvalidDataException){}
}
var report=both[0].Report??throw new Exception("No Rufus report");
Console.WriteLine(report);
if(!report.Panther||report.Manifest!=1||report.Projected<=0||report.Links!=0)throw new Exception("Scan mismatch");
if(report.HybridMarker)throw new Exception("Unexpected DD marker");
var hybrid=Path.Combine(Path.GetDirectoryName(dd)!,Guid.NewGuid()+".iso");
var modified=(byte[])data.Clone();
modified[510]=0x55; modified[511]=0xaa;
using(var writer=new FileStream(hybrid,FileMode.CreateNew,FileAccess.Write))writer.Write(modified);
var candidate=await RufusProbe.Inspect(hybrid,default);
if(candidate.Report?.HybridMarker!=true||!candidate.HasAnswer||candidate.Digests[2]!=Hex(SHA256.HashData(modified)))
    throw new Exception("Original ISO + DD analysis disagreed");
try{candidate.CheckPlan(candidate.Digests[2],"project");throw new Exception("Hybrid bypassed XML conflict");}
catch(InvalidDataException){}
Console.WriteLine("PASS IsBootableImage on ISO with and without DD marker, answer conflicts preserved");
var panther=both[0] with{Entries=new(){["efi"]=both[0].Entries["efi"]}};
try{panther.CheckPlan(expected[2],"project");throw new Exception("Panther conflict");}
catch(InvalidDataException){}
var clean=both[0] with{Entries=new(both[0].Entries),Report=report with{Panther=false}};
foreach(var key in new[]{"answer","unattend","sources_unattend","sources_auto"})
{
    if(!clean.Entries.Remove(key,out var hash)||hash!=both[0].Entries["answer"])
        throw new Exception($"Missing XML at {key}");
    var single=clean with{Entries=new(){["efi"]=both[0].Entries["efi"],[key]=hash}};
    try{single.CheckPlan(expected[2],"project");throw new Exception($"Conflict accepted at {key}");}
    catch(InvalidDataException){}
}
Console.WriteLine("PASS native ISO scan, MD5 manifest and five XML conflict paths independently via Rufus");
clean.CheckPlan(expected[2],"project");
foreach(var kind in new[]{1,2})
{
    var linked=clean with{Report=report with{Links=kind,Panther=false}};
    try{linked.CheckPlan(expected[2],null);throw new Exception("Links accepted");}
    catch(InvalidDataException){}
}
try{clean.CheckPlan(expected[1],null);throw new Exception("Digest mismatch");}
catch(InvalidDataException){}
foreach(var invalid in new[]{"",string.Join("\n",expected)+"\nwrite=1\n",string.Join("\n",expected)+"\nefi="+expected[2]+"\nefi="+expected[2]+"\n"})
{
    try {RufusProbe.Parse(invalid,true);throw new Exception("Contract");}
    catch(InvalidDataException){}
}
try{await RufusProbe.Inspect(dd,new CancellationToken(true));throw new Exception("Cancel");}
catch(OperationCanceledException){}
Console.WriteLine($"PASS ISO + IMG concurrent, MD5/SHA1/SHA256/SHA512, UEFI:NTFS + GRUB + Schneegans XML extraction, MBR marker, XML conflicts, protocol and cancellation. ISO SHA256 {expected[2]}");

var rules=await RufusProbe.Families(default);
if(rules.Length!=9||rules[1].Formats!="FAT16, FAT32"||rules[2].Schemes!="MBR"||
    rules[8].Formats!="NTFS, exFAT"||rules[8].Firmware!="UEFI"||!rules[7].Formats.Contains("ext3"))
    throw new Exception("Unexpected upstream boot rules");
foreach(var rule in rules)Console.WriteLine(rule);

var gzip=dd+".gz";
using(var compressed=new System.IO.Compression.GZipStream(File.Create(gzip),System.IO.Compression.CompressionMode.Compress))
    compressed.Write(boot);
if((await RufusProbe.Inspect(gzip,default)).Marker!=true)throw new Exception("Missing compressed boot marker");
try{await RufusProbe.Inspect(dd+".vhdx",default);throw new Exception("Virtual disk accepted");}
catch(InvalidDataException){}
Console.WriteLine("PASS compressed GZip marker, VHDX rejection");
var joliet=await RufusProbe.Inspect(args[4],default);
Console.WriteLine(string.Join(", ",joliet.Entries));
joliet.CheckPlan(Hex(SHA256.HashData(File.ReadAllBytes(args[4]))),null);
foreach(var key in new[]{"efi","grub"})
    if(joliet.Entries[key]!=both[0].Entries[key])throw new Exception("Joliet differs from UDF");
Console.WriteLine("PASS ISO9660/Joliet without answer");

foreach(int sector in new[]{512,4096})
{
    foreach(long mb in new[]{16,128,512,4096,65536})
    {
        var choices=(await RufusProbe.Clusters(mb<<20,sector,default)).ToDictionary(x=>x.Format);
        if(choices.ContainsKey("FAT16")!=(mb<4096)||choices.ContainsKey("FAT32")!=(sector==512?mb>=128:mb>=512)||
           choices.ContainsKey("ReFS")||choices["NTFS"].Default!=4096||choices["UDF"].Default!=1||
           choices["exFAT"].Default!=(mb<256?4096:mb<32768?32768:131072)||
           (mb==65536&&choices["FAT32"].Default!=32768))
           throw new Exception($"Rufus geometry {mb} MiB/{sector}");
        Console.WriteLine($"PASS Rufus geometry {mb} MiB sector {sector} "+string.Join(",",choices.Keys));
    }
}
try{await RufusProbe.Clusters(1L<<30,123,default);throw new Exception("Invalid sector accepted");}
catch(InvalidDataException){}

try
{
    await RufusProbe.Inspect(Path.Combine(Path.GetDirectoryName(args[4])!,"EmptyAnswer.iso"),default);
    throw new Exception("Empty answer appeared safe");
}
catch(InvalidDataException e) when(e.Message.StartsWith("Resposta XML",StringComparison.Ordinal))
{
    Console.WriteLine("PASS empty mixed-case answer blocked at native enumeration");
}
