using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal record SetupImage(int Index,string Name,string Edition,string Architecture,string Version,string Languages)
{
    internal int Build => System.Version.TryParse(Version,out var v)?v.Build:-1;
    internal string Release => Build switch {
        26300=>"11 26H2",28000=>"11 26H1",26200=>"11 25H2",
        26100 when Edition.StartsWith("EnterpriseS",StringComparison.Ordinal)=>"11 LTSC 2024",
        26100=>"11 24H2",22631=>"11 23H2",19045=>"10 22H2",
        19044 when Edition.StartsWith("EnterpriseS",StringComparison.Ordinal)=>"10 LTSC 2021",
        _=>"desconhecido"
    };
    public override string ToString()=>$"#{Index} · {Name} · {Edition} · {Architecture} · {Version} · {Languages}";
}

internal record SetupPlan(string Profile,string Host,string Organization,bool Brazil,bool Privacy,bool Extensions,bool Hidden,bool LongPaths,string[] Apps)
{
    public string[] Debloat {get;init;}=[];
    internal static readonly string[] Optional=["Microsoft.GamingApp","Microsoft.Copilot","Microsoft.OutlookForWindows","MSTeams","Microsoft.BingNews","Microsoft.BingWeather","Microsoft.WindowsFeedbackHub","Microsoft.MicrosoftSolitaireCollection","Clipchamp.Clipchamp"];
    internal SelectionFile Selection(string module)
    {
        Check();
        var ids=module switch {"Debloat"=>Debloat,"Software"=>Apps,_=>throw new InvalidDataException()};
        if(ids.Length==0) throw new InvalidDataException("Selecione pelo menos um item.");
        return new SelectionFile(module,ids);
    }
    internal static readonly string[] Profiles=["Windows Clean","Nexus Gaming","Produtividade","Corporativo","Privacidade","Personalizado"];
    internal static SetupPlan Preset(string name)=>new(name,"","",true,name=="Privacidade",name is "Produtividade" or "Nexus Gaming",false,name=="Corporativo",[]);
    internal void Check()
    {
        if(!Profiles.Contains(Profile)||Host==null||Organization==null||Organization.Length>63||Organization.Any(char.IsControl)||
            Host!="" && (!Regex.IsMatch(Host,@"\A[A-Za-z0-9](?:[A-Za-z0-9-]{0,13}[A-Za-z0-9])?\z")||Host.All(char.IsDigit))||
            Debloat==null||Debloat.Length>Optional.Length||Debloat.Distinct().Count()!=Debloat.Length||Debloat.Any(id=>!Optional.Contains(id)||AppPolicy.Title(id)==null)||
            Apps==null||Apps.Length>200||Apps.Distinct().Count()!=Apps.Length||Apps.Any(id=>!AppInstaller.Catalog().Any(a=>a.WingetId==id)))
            throw new InvalidDataException("Confira perfil, programas, organização e nome do PC (até 15 letras, números ou hífens).");
    }
}

internal static class AnswerFile
{
    static readonly XNamespace U="urn:schemas-microsoft-com:unattend", W="http://schemas.microsoft.com/WMIConfig/2002/State";
    static XElement E(string name,params object[] values)=>new(U+name,values);
    static XElement Component(string name,params object[] children)=>E("component",
        new XAttribute("name","Microsoft-Windows-"+name),new XAttribute("processorArchitecture","amd64"),
        new XAttribute("publicKeyToken","31bf3856ad364e35"),new XAttribute("language","neutral"),
        new XAttribute("versionScope","nonSxS"),children);
    static XElement Locale(string suffix)=>Component("International-Core"+suffix,
        E("InputLocale","0416:00010416"),E("SystemLocale","pt-BR"),E("UILanguage","pt-BR"),E("UserLocale","pt-BR"));
    internal static string Generate(SetupPlan p,SetupImage? image=null,bool byName=false)
    {
        p.Check();
        if(image!=null && (image.Index<=0||string.IsNullOrWhiteSpace(image.Name)||image.Release=="desconhecido"||
            image.Architecture is not ("9" or "x64" or "amd64")||
            !image.Name.StartsWith("Windows "+image.Release.Split(' ')[0]+" ",StringComparison.OrdinalIgnoreCase)||
            p.Brazil&&!image.Languages.Split(',').Contains("pt-BR",StringComparer.OrdinalIgnoreCase)))
            throw new InvalidDataException("Imagem, arquitetura ou idioma incompatível. Confira os metadados.");
        var root=E("unattend",new XAttribute(XNamespace.Xmlns+"wcm",W));
        XElement Pass(string name)=>E("settings",new XAttribute("pass",name));
        var pe=Pass("windowsPE"); var spec=Pass("specialize"); var oobe=Pass("oobeSystem");
        var shell=Component("Shell-Setup");
        if(p.Host!="") shell.Add(E("ComputerName",p.Host));
        if(p.Organization!="") shell.Add(E("RegisteredOrganization",p.Organization));
        if(p.Brazil)
        {
            pe.Add(Locale("-WinPE"));
            shell.Add(E("TimeZone","E. South America Standard Time"));
            oobe.Add(Locale(""));
        }
        if(image!=null)
            pe.Add(Component("Setup",E("ImageInstall",E("OSImage",E("InstallFrom",E("MetaData",
                new XAttribute(W+"action","add"),E("Key",byName?"/IMAGE/NAME":"/IMAGE/INDEX"),
                E("Value",byName?image.Name:image.Index.ToString()))),E("WillShowUI","Always")))));
        if(shell.HasElements) spec.Add(shell);
        if(p.LongPaths) spec.Add(Component("Deployment",E("RunSynchronous",E("RunSynchronousCommand",new XAttribute(W+"action","add"),
            E("Order",1),E("Path",@"%SystemRoot%\System32\reg.exe add HKLM\SYSTEM\CurrentControlSet\Control\FileSystem /v LongPathsEnabled /t REG_DWORD /d 1 /f")))));
        var login=Component("Shell-Setup");
        if(p.Privacy) login.Add(E("OOBE",E("ProtectYourPC",3)));
        var commands=E("FirstLogonCommands");
        void Explorer(string field,int value)=>commands.Add(E("SynchronousCommand",new XAttribute(W+"action","add"),
            E("Order",commands.Elements().Count()+1),E("CommandLine",$@"%SystemRoot%\System32\reg.exe add HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced /v {field} /t REG_DWORD /d {value} /f")));
        if(p.Extensions) Explorer("HideFileExt",0);
        if(p.Hidden) Explorer("Hidden",1);
        if(commands.HasElements) login.Add(commands);
        if(login.HasElements) oobe.Add(login);
        foreach(var pass in new[]{pe,spec,oobe}) if(pass.HasElements) root.Add(pass);
        if(!root.HasElements) throw new InvalidDataException("Escolha ao menos uma configuração.");
        return root.ToString();
    }
    internal static XElement Parse(string xml)
    {
        using var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings{
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=524288});
        var doc=XDocument.Load(reader);
        if(doc.Root?.Name!=U+"unattend"||doc.DescendantNodes().Any(x=>x is XProcessingInstruction))
            throw new InvalidDataException("Documento de resposta inválido.");
        return doc.Root;
    }
    internal static void Validate(string xml,string generated)
    {
        if(!XNode.DeepEquals(Parse(xml),Parse(generated)))
            throw new InvalidDataException("XML diverge do projeto. Revise a comparação ou gere novamente. Exportação bloqueada.");
    }
    internal static void Save(string path,string text)
    {
        using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        stream.Write(new UTF8Encoding(false,true).GetBytes(text));
    }
    internal static string Read(string path)
    {
        using var stream=File.OpenRead(path);
        if(stream.Length>524288) throw new InvalidDataException("Limite de 512 KiB.");
        using var reader=new StreamReader(stream,new UTF8Encoding(false,true));
        return reader.ReadToEnd();
    }
}
