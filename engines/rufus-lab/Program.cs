using System.Security.Cryptography;
using ResetExplode;

static string Hex(byte[] b)=>Convert.ToHexStringLower(b);
var data=File.ReadAllBytes(args[0]);
string[] expected=[Hex(MD5.HashData(data)),Hex(SHA1.HashData(data)),Hex(SHA256.HashData(data)),Hex(SHA512.HashData(data))];
var dd=Path.ChangeExtension(args[0],"img");
File.Copy(args[0],dd);
var both=await Task.WhenAll(RufusProbe.Inspect(args[0],default),RufusProbe.Inspect(dd,default));
if(both.Any(p=>!expected.SequenceEqual(p.Digests))||both[1].Entries.Count!=0)
    throw new Exception("Rufus versus .NET");
Console.WriteLine(string.Join(", ",both[0].Entries));
foreach(var (name,path) in new[]{("efi",args[1]),("grub",args[2])})
    if(both[0].Entries.GetValueOrDefault(name)!=Hex(SHA256.HashData(File.ReadAllBytes(path))))
        throw new Exception($"ISO entry {name} missing or corrupt");
foreach(var invalid in new[]{"",string.Join("\n",expected)+"\nwrite=1\n",string.Join("\n",expected)+"\nefi="+expected[2]+"\nefi="+expected[2]+"\n"})
{
    try {RufusProbe.Parse(invalid,true);throw new Exception("Contract");}
    catch(InvalidDataException){}
}
try{await RufusProbe.Inspect(dd,new CancellationToken(true));throw new Exception("Cancel");}
catch(OperationCanceledException){}
Console.WriteLine($"PASS ISO + IMG concurrent, MD5/SHA1/SHA256/SHA512, UEFI:NTFS + GRUB extraction, protocol and cancellation. ISO SHA256 {expected[2]}");
