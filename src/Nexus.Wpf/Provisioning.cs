using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace ResetExplode;

// One generated file, no imported PowerShell, path or free-text parameter.
internal static class Provisioning
{
    internal const string Relative=@"sources\$OEM$\$$\Setup\Scripts\Nexus-FirstLogin.ps1";
    internal static string Script(SetupPlan p)
    {
        p.Check();
        if(!p.Target.Queue)return "";
        if(p.Target.Gpu.Length==0 && p.Profile=="Nexus Gaming")
            throw new InvalidDataException("Escolha a GPU do destino, inclusive quando for integrada.");
        if(p.Debloat.Contains("Microsoft.GamingApp") && p.Profile=="Nexus Gaming")
            throw new InvalidDataException("Remova Xbox da lista Debloat no perfil Gaming. Jogos podem depender dele.");
        if(p.Apps.Length==0 && p.Debloat.Length==0 && p.Target.Power=="" && !p.Target.Choices.Any(x=>x is "Nexus" or "VcX86") && p.Target.Gpu=="")
            throw new InvalidDataException("Fila vazia. Escolha tarefas ou desligue a fila.");
        static string List(string[] ids)
        {
            if(ids.Any(x=>!Regex.IsMatch(x,@"\A[A-Za-z0-9.+_-]+\z"))) throw new InvalidDataException("Identificador não permitido.");
            return "@("+string.Join(",",ids.Select(x=>"'"+x+"'"))+")";
        }
        using var stream=typeof(Provisioning).Assembly.GetManifestResourceStream("Nexus.FirstLogin")!;
        using var reader=new StreamReader(stream);
        var apps=p.Apps.Concat(p.Target.Choices.Contains("VcX86")?new[]{"Microsoft.VCRedist.2015+.x86"}:Array.Empty<string>()).Distinct().OrderBy(id=>id.StartsWith("Microsoft.",StringComparison.Ordinal)?0:1).ToArray();
        string power=p.Target.Power==""?"":BoostPower.Plans[p.Target.Power];
        string gpu=p.Target.Gpu switch {"NVIDIA GeForce"=>"10DE","AMD Radeon"=>"1002","Intel Arc"=>"8086",_=>""};
        return reader.ReadToEnd().Replace("__APPS__",List(apps)).Replace("__REMOVE__",List(p.Debloat))
            .Replace("__POWER__",power).Replace("__GPU__",gpu).Replace("__NEXUS__",p.Target.Choices.Contains("Nexus")?"$true":"$false")
            .ReplaceLineEndings("\r\n");
    }
    internal static string Command(SetupPlan p)
    {
        string digest=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Script(p))));
        return @"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -NoProfile -NonInteractive -Command ""$f=$env:windir+'\Setup\Scripts\Nexus-FirstLogin.ps1'; if((Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash -ne '"+digest+"'){exit 1}; & $f\"";
    }
    internal static void Export(string folder,string xml,SetupPlan p)
    {
        var response=Path.Combine(folder,"autounattend.xml");
        if(File.Exists(response))throw new IOException("Já existe autounattend.xml.");
        if(p.Target.Queue)
        {
            var script=Script(p);
            var dir=folder;
            foreach(string name in Relative.Split('\\').SkipLast(1))
            {
                dir=Path.Combine(dir,name);
                if((Directory.CreateDirectory(dir).Attributes & FileAttributes.ReparsePoint)!=0)
                    throw new IOException("Pasta redirecionada. Exportação recusada.");
            }
            AnswerFile.Save(Path.Combine(folder,Relative),script);
        }
        AnswerFile.Save(response,xml);
    }
}
