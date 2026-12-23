using System.Collections.Concurrent;
using System.IO;
using System.Text;

namespace ResetExplode;

internal static class JournalLog
{
    internal static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nexus","Logs");
    internal const int Limit=512*1024;
    private static readonly BlockingCollection<string> Queue=new(512);
    internal static volatile string? Failure;
    private static readonly object Gate=new();
    static JournalLog()
    {
        new Thread(() =>
        {
            foreach(var line in Queue.GetConsumingEnumerable())
                try { Append(Folder,line); }
                catch(Exception e) { Failure=e.GetType().Name; }
        }) { IsBackground=true, Name="Nexus · logs" }.Start();
    }

    // Only structured fields, fixed messages and exception types. Never pass raw command output.
    internal static void Write(string module,string message,bool error=false)
    {
        string text=message.Replace('\r',' ').Replace('\n',' ');
        if(!Queue.TryAdd($"{DateTimeOffset.Now:O} {(error?"ERRO":"INFO")} [{module}] {text[..Math.Min(768,text.Length)]}"))
            Failure="Fila cheia";
    }

    internal static void Append(string folder,string line)
    {
        lock(Gate)
        {
            Directory.CreateDirectory(folder);
            var file=Path.Combine(folder,"nexus.log");
            if (new DirectoryInfo(folder).Attributes.HasFlag(FileAttributes.ReparsePoint) ||
                File.Exists(file) && File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
            if(File.Exists(file) && new FileInfo(file).Length+Encoding.UTF8.GetByteCount(line)+2>Limit)
                File.Move(file,file+".1",true);
            File.AppendAllText(file,line+Environment.NewLine);
        }
    }

    internal static string Review(string module,string severity,bool clear=false)
    {
        lock(Gate)
        {
            var lines=new List<string>();
            foreach(var name in new[]{"nexus.log.1","nexus.log"})
            {
                string path=Path.Combine(Folder,name);
                if (!File.Exists(path)) continue;
                if ((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0 ||
                    new DirectoryInfo(Folder).Attributes.HasFlag(FileAttributes.ReparsePoint) || new FileInfo(path).Length>Limit) throw new IOException();
                if(clear) File.Delete(path);
                else lines.AddRange(File.ReadLines(path).Where(x=>(module=="Todos"||x.Contains("["+module+"]")) &&
                    (severity=="Todos"||x.Contains(" "+severity+" "))));
            }
            return string.Join(Environment.NewLine,lines.TakeLast(500));
        }
    }
}
