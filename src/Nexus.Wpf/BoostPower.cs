using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal sealed record BoostChange(string Key,string Before,string Applied,DateTimeOffset At);

internal sealed class BoostHistory
{
    public List<BoostChange> Pending {get;set;} = [];
    public List<string> Events {get;set;} = [];
    public Guid? Ultimate {get;set;}
    public Guid? Gaming {get;set;}
    static string Location => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nexus","Boost.dat");

    internal static BoostHistory Load() => Read(Location);
    string? revision;
    internal static BoostHistory Read(string path)
    {
        if (!File.Exists(path)) return new();
        var data=File.ReadAllBytes(path);
        var loaded=JsonSerializer.Deserialize<BoostHistory>(ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser))
            ?? throw new InvalidDataException("Histórico inválido");
        loaded.revision=Convert.ToHexString(SHA256.HashData(data));
        return loaded;
    }

    internal void Save() => Write(Location);
    internal void Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var guard=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var current=File.Exists(path)?Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))):null;
        if(current!=revision) throw new IOException("Histórico alterado por outra instância. Reabra o Nexus.");
        var temp=path+"."+Guid.NewGuid().ToString("N");
        var data=ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(this),null,DataProtectionScope.CurrentUser);
        using(var fs=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            fs.Write(data);
            fs.Flush(true);
        }
        File.Move(temp,path,true);
        revision=Convert.ToHexString(SHA256.HashData(data));
    }

    internal void Note(string message)
    {
        Events.Insert(0,$"{DateTimeOffset.Now:g} · {message}");
        if (Events.Count>150) Events.RemoveRange(150,Events.Count-150);
    }

    internal void Apply(string key,string value,Func<string> read,Action<string> write,Action persist,string? expected=null)
    {
        string before=read();
        if(expected!=null && before!=expected) throw new InvalidOperationException("Estado divergente");
        if (before==value) return;
        if (Pending.LastOrDefault(x=>x.Key==key) is { } prior && prior.Applied!=before)
        {
            if (prior.Before!=before) throw new InvalidOperationException("Estado alterado externamente. Revise o histórico.");
            Restore(prior,read,write,persist);
        }
        Pending.Add(new(key,before,value,DateTimeOffset.Now));
        try { persist(); }
        catch { Pending.RemoveAt(Pending.Count-1); throw; }
        if (read()!=before) throw new InvalidOperationException("Estado mudou durante a preparação");
        write(value);
        if (read()!=value) throw new InvalidOperationException("O Windows não confirmou a alteração");
        Note($"{key} · {before} → {value}");
        persist();
    }

    internal void Restore(BoostChange c,Func<string> read,Action<string> write,Action persist)
    {
        if (Pending.LastOrDefault(x=>x.Key==c.Key)!=c) throw new InvalidOperationException("Restaure primeiro a alteração mais recente");
        var now=read();
        if (now!=c.Before)
        {
            if (now!=c.Applied) throw new InvalidOperationException("Mudança externa preservada");
            write(c.Before);
            if (read()!=c.Before) throw new InvalidOperationException("Restauração não confirmada");
        }
        Pending.Remove(c);
        Note($"Restaurado · {c.Key} · {c.Before}");
        persist();
    }
}

internal sealed class BoostPower(Func<string,string> command)
{
    internal const string Ultimate="e9a42b02-d5df-448d-aa00-03f14749eb61";
    internal const string Gaming="Nexus Gaming";
    internal static readonly Dictionary<string,string> Plans=new(){
        ["Economia de energia"]="a1841308-3541-4fab-bc81-f71556f20b4a",
        ["Equilibrado"]="381b4222-f694-41f0-9685-ff5bb260df2e",
        ["Alto desempenho"]="8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c",
        ["Ultimate Performance"]=Ultimate,
        [Gaming]=Gaming
    };
    internal static Guid Id(string line)
    {
        var ids=Regex.Matches(line,@"\b[\da-fA-F]{8}(?:-[\da-fA-F]{4}){3}-[\da-fA-F]{12}\b");
        if (ids.Count!=1) throw new InvalidDataException("Plano não identificado");
        return Guid.Parse(ids[0].Value);
    }
    public string Description() => command("/getactivescheme").Trim();
    public string Active() => Id(Description()).ToString();
    public void Activate(string id)
    {
        string expected=Guid.Parse(id).ToString();
        command("/setactive "+expected);
        if(Active()!=expected)
            throw new IOException("O Windows manteve outro plano. Confira política, bateria e Modern Standby.");
    }
    internal Dictionary<Guid,string> List()
    {
        var result=new Dictionary<Guid,string>();
        foreach(var line in command("/list").Split('\n'))
        {
            int begin=line.IndexOf('('), end=line.LastIndexOf(')');
            if(begin<0 || end<=begin || !line[..begin].Contains('-')) continue;
            Guid guid=Id(line[..begin]);
            result.Add(guid,line[(begin+1)..end].Trim());
        }
        if (result.Count==0) throw new InvalidDataException("Nenhum plano reconhecido");
        return result;
    }
    internal static string[] Choices(Dictionary<Guid,string> installed)
    {
        var options=Plans.Keys.ToList();
        options.AddRange(installed.Where(x=>!Plans.Values.Contains(x.Key.ToString()))
            .Select(x=>$"{x.Value} · {x.Key:D}"));
        return options.ToArray();
    }
    internal Guid Resolve(string name,BoostHistory state,Action save)
    {
        var plans=List();
        if (name.Length>=36 && Guid.TryParseExact(name[^36..],"D",out var selected))
            return plans.ContainsKey(selected)?selected:throw new IOException("Plano removido. Atualize a lista.");
        bool game=name==Gaming;
        string id=Plans[name];
        if (!game && plans.ContainsKey(Guid.Parse(id))) return Guid.Parse(id);
        if (!game && id!=Ultimate) throw new InvalidOperationException("Plano ausente neste dispositivo");
        var known=game?state.Gaming:state.Ultimate;
        if (known is Guid saved && plans.ContainsKey(saved)) return saved;
        var existing=plans.Where(x=>game ? x.Value.Equals(Gaming,StringComparison.OrdinalIgnoreCase) :
            Regex.IsMatch(x.Value,"ultimate performance|desempenho (máximo|m.ximo|supremo)|desempenho extremo",RegexOptions.IgnoreCase)).ToArray();
        if (existing.Length==1 && !game) return existing[0].Key;
        if (existing.Length>0) throw new InvalidOperationException("Nome em uso. Nenhum plano duplicado.");
        var source=game?Plans["Alto desempenho"]:Ultimate;
        if (game && !plans.ContainsKey(Guid.Parse(source))) throw new InvalidOperationException("Alto desempenho indisponível");
        var created=Id(command("-duplicatescheme "+source));
        if (plans.ContainsKey(created) || !List().ContainsKey(created)) throw new InvalidDataException("Criação não confirmada");
        if (game) state.Gaming=created; else state.Ultimate=created;
        state.Note($"Plano criado · {name} · {created}");
        save();
        if (game) command($"/changename {created} \"Nexus Gaming\"");
        return created;
    }
    public string Parking(Guid id)
    {
        if (Active()!=id.ToString()) throw new InvalidOperationException("Ative o Nexus Gaming primeiro");
        const string sub="54533251-82be-4824-96c1-47b60b740d00", setting="0cc5b647-c1df-4637-891a-dec35c318583";
        Guid group=Guid.Parse(sub), key=Guid.Parse(setting);
        if (PowerReadACValueIndex(0,ref id,ref group,ref key,out uint value)!=0 || value>100)
            throw new InvalidOperationException("CPMinCores indisponível");
        return value.ToString();
    }
    public void SetParking(Guid id,string s)
    {
        int value=int.Parse(s);
        if (value<0 || value>100 || Active()!=id.ToString()) throw new InvalidOperationException();
        command($"/setacvalueindex {id} SUB_PROCESSOR CPMINCORES {value}");
        Activate(id.ToString());
    }
    [DllImport("powrprof")] static extern uint PowerReadACValueIndex(nint root,ref Guid plan,ref Guid sub,ref Guid setting,out uint value);
}

internal static class BoostKeys
{
    [DllImport("user32",EntryPoint="SystemParametersInfoW")] static extern bool Read(uint action,uint param,out uint value,uint flags);
    [DllImport("user32",EntryPoint="SystemParametersInfoW")] static extern bool Write(uint action,uint param,nint value,uint flags);
    internal static string Get(bool speed) => Read(speed?10u:22u,0,out uint value,0) ? value.ToString() : throw new IOException("Teclado indisponível");
    internal static void Set(bool speed,string text)
    {
        uint value=uint.Parse(text);
        if (value>(speed?31:3) || !Write(speed?11u:23u,value,0,3)) throw new IOException("Ajuste de repetição recusado");
    }
}

internal record GameOptions(bool Reduced,bool SwitchPlan,int Index)
{
    internal static GameOptions For(int profile)=>profile switch {
        0 or 3=>new(false,false,2),
        1=>new(true,false,2),
        2=>new(true,true,1),
        _=>throw new ArgumentOutOfRangeException(nameof(profile))
    };
}
