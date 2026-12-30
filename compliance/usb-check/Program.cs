using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections;

// Load only the rebuilt laboratory DLL. The reader parses an embedded table without device I/O.
var dll=Assembly.LoadFrom(args[0]);
using var stream=dll.GetManifestResourceStream("DiskInfoToolkit.Resources.usb.ids.gz")!;
using var gzip=new GZipStream(stream,CompressionMode.Decompress);
if(Convert.ToHexStringLower(SHA256.HashData(gzip))!=args[1])throw new InvalidDataException("Embedded resource differs");
var reader=dll.GetType("DiskInfoToolkit.Usb.USBIDReader",true)!;
var vendors=((IEnumerable)reader.GetProperty("Vendors")!.GetValue(null)!).Cast<object>().ToArray();
static object Get(object row,string key)=>row.GetType().GetProperty(key)!.GetValue(row)!;
foreach(var (id,name) in new[]{(0x0781,"SanDisk Corp."),(0x046d,"Logitech, Inc."),(0x0951,"Kingston Technology")})
{
    var vendor=vendors.Single(v=>(int)Get(v,"ID")==id);
    if((string)Get(vendor,"Name")!=name)throw new InvalidDataException("Vendor mismatch");
}
foreach(var (vid,pid) in new[]{(0x0781,1),(0x07cf,0x6103),(0x0a5c,0x5865),(0x1df7,0x3040),(0x1df7,0x3050),(0x1df7,0x3060)})
{
    var vendor=vendors.Single(v=>(int)Get(v,"ID")==vid);
    var device=((IEnumerable)Get(vendor,"Devices")).Cast<object>().Single(d=>(int)Get(d,"ID")==pid);
    if(string.IsNullOrWhiteSpace((string)Get(device,"Name")))throw new InvalidDataException("Missing device");
}
Console.WriteLine("PASS embedded USB candidate digest, three manufacturer names and six product lookups");
