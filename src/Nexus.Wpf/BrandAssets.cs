using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace ResetExplode;

internal static partial class BrandAssets
{
    private static readonly SemaphoreSlim Slots=new(2);
    private static readonly HttpClient Client=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})
        { Timeout=TimeSpan.FromSeconds(10),MaxResponseContentBufferSize=65536 };
    private static readonly Dictionary<string,ImageSource> Images=new();
    private static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nexus","Icons");
    internal static bool Valid(byte[] bytes,Asset asset)=>bytes.Length is >0 and <=65536 && Convert.ToHexString(SHA256.HashData(bytes))==asset.Hash;

    internal static ImageSource Decode(byte[] bytes,Asset asset,bool light)
    {
        if(!Valid(bytes,asset)) throw new InvalidDataException();
        // Only parse the reviewed path, never an SVG document, URL, script or external reference.
        var path=Regex.Match(Encoding.UTF8.GetString(bytes),"<path d=\"([^\"]+)\"").Groups[1].Value;
        if(path.Length==0) throw new InvalidDataException();
        var geometry=Geometry.Parse("F1 "+path);
        if(geometry.Bounds.Width is <=0 or >1024 || geometry.Bounds.Height is <=0 or >1024) throw new InvalidDataException();
        var brush=new SolidColorBrush(light?Color.FromRgb(80,48,160):Color.FromRgb(202,184,255));
        var image=new DrawingImage(new GeometryDrawing(brush,null,geometry));
        image.Freeze();
        return image;
    }

    private static async Task<byte[]> Original(Asset asset)
    {
        using var stream=typeof(BrandAssets).Assembly.GetManifestResourceStream("Nexus.Logos."+asset.File) ?? throw new InvalidDataException();
        using var buffer=new MemoryStream();
        await stream.CopyToAsync(buffer).ConfigureAwait(false);
        return buffer.ToArray();
    }

    internal static async Task<ImageSource?> Read(string id,bool light,bool download=false)
    {
        if(!Index.TryGetValue(id,out var asset)) return null;
        string key=id+light;
        await Slots.WaitAsync().ConfigureAwait(false);
        try
        {
            if(!download) lock(Images) if(Images.TryGetValue(key,out var cached)) return cached;
            var result=await Task.Run(async ()=>{
                var file=Path.Combine(Root,asset.File);
                byte[]? bytes=null;
                try
                {
                    if(download)
                    {
                        Directory.CreateDirectory(Root);
                        if(new DirectoryInfo(Root).Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
                        var uri=new Uri(asset.Url);
                        if(uri.Scheme!="https" || uri.Host!="cdn.jsdelivr.net" || !uri.IsDefaultPort) throw new InvalidDataException();
                        using var response=await Client.GetAsync(uri).ConfigureAwait(false);
                        if(response.StatusCode!=System.Net.HttpStatusCode.OK) throw new IOException();
                        var remote=await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        if(!Valid(remote,asset)) throw new InvalidDataException();
                        string temp=file+"."+Guid.NewGuid().ToString("N");
                        try
                        {
                            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) output.Write(remote);
                            File.Move(temp,file,true);
                        }
                        finally { if(File.Exists(temp)) File.Delete(temp); }
                        bytes=remote;
                    }
                    else if(File.Exists(file) && !new DirectoryInfo(Root).Attributes.HasFlag(FileAttributes.ReparsePoint)
                        && !File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint) && new FileInfo(file).Length<=65536 &&
                        DateTime.UtcNow-File.GetLastWriteTimeUtc(file)<TimeSpan.FromDays(30))
                    {
                        var local=File.ReadAllBytes(file);
                        if(Valid(local,asset)) bytes=local;
                    }
                }
                catch(Exception e)
                {
                    JournalLog.Write("nexus","imagem "+e.GetType().Name,true);
                    if(download) throw;
                }
                return Decode(bytes??await Original(asset),asset,light);
            }).ConfigureAwait(false);
            // Every accepted source has the same pinned digest. Concurrent readers
            // must share the frozen image even when both missed the first lookup.
            lock(Images)
            {
                if(Images.TryGetValue(key,out var existing)) return existing;
                Images.Add(key,result);
                return result;
            }
        }
        finally { Slots.Release(); }
    }
}
