using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ResetExplode;

internal record SetupImage(int Index,string Name,string Edition,string Architecture,string Version,string Languages)
{
    public string PE {get;init;}="";
    public bool Efi {get;init;}
    public string SetupVersion {get;init;}="";
    public string Container {get;init;}="";
    internal string BootDetails=>$"{Container} · WinPE {(string.IsNullOrWhiteSpace(PE)?"?":PE)} · Setup {(string.IsNullOrWhiteSpace(SetupVersion)?"?":SetupVersion)} · EFI x64 {(Efi?"presente":"não confirmado")}";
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
    public Destination Target {get;init;}=new();
    internal static readonly string[] Optional=UnattendAdapter.Optional;
    internal static readonly string[] Visible=["Nexus Gaming","Personalizado"];
    internal SetupPlan Migrate()
    {
        Check();
        return Visible.Contains(Profile)?this:this with {Profile="Personalizado"};
    }
    internal SelectionFile Selection(string module)
    {
        Check();
        var ids=module switch {"Debloat"=>Debloat,"Software"=>Apps,_=>throw new InvalidDataException()};
        if(ids.Length==0) throw new InvalidDataException("Selecione pelo menos um item.");
        return new SelectionFile(module,ids);
    }
    internal static readonly string[] Profiles=["Windows Clean","Nexus Gaming","Produtividade","Corporativo","Privacidade","Personalizado"];
    internal static SetupPlan Preset(string name)=>new(name,"","",true,name=="Privacidade",name is "Produtividade" or "Nexus Gaming",false,name=="Corporativo",
        name=="Nexus Gaming"?["Valve.Steam","Discord.Discord","Microsoft.VCRedist.2015+.x64"]:[])
        {Target=name=="Nexus Gaming"?new Destination{Choices=["GameMode"]}:new Destination()};
    internal void Check()
    {
        if(Target==null) throw new InvalidDataException("Configuração incompleta.");
        Target.Check();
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
    static XElement Locale(Destination d,bool pe)
    {
        var c=Component(pe?"International-Core-WinPE":"International-Core",
            E("InputLocale",d.Input),E("SystemLocale",d.Locale),E("UILanguage",pe?d.Setup:d.Display),E("UserLocale",d.Locale));
        if(pe)c.AddFirst(E("SetupUILanguage",E("UILanguage",d.Setup)));
        return c;
    }
    internal static string Generate(SetupPlan p,SetupImage? image=null,bool byName=false)
    {
        p.Check();
        if(image!=null && (image.Index<=0||string.IsNullOrWhiteSpace(image.Name)||image.Release=="desconhecido"||
            image.Architecture is not ("9" or "x64" or "amd64")||
            !image.Name.StartsWith("Windows "+image.Release.Split(' ')[0]+" ",StringComparison.OrdinalIgnoreCase)||
            p.Brazil&&!image.Languages.Split(',').Contains(p.Target.Display,StringComparer.OrdinalIgnoreCase)))
            throw new InvalidDataException("Imagem, arquitetura ou idioma incompatível. Confira os metadados.");
        var root=E("unattend",new XAttribute(XNamespace.Xmlns+"wcm",W));
        XElement Pass(string name)=>E("settings",new XAttribute("pass",name));
        var pe=Pass("windowsPE"); var spec=Pass("specialize"); var oobe=Pass("oobeSystem");
        var shell=Component("Shell-Setup");
        if(p.Host!="") shell.Add(E("ComputerName",p.Host));
        if(p.Organization!="") shell.Add(E("RegisteredOrganization",p.Organization));
        if(p.Brazil)
        {
            pe.Add(Locale(p.Target,true));
            shell.Add(E("TimeZone",p.Target.Zone));
            oobe.Add(Locale(p.Target,false));
        }
        if(image!=null)
            pe.Add(Component("Setup",E("ImageInstall",E("OSImage",E("InstallFrom",E("MetaData",
                new XAttribute(W+"action","add"),E("Key",byName?"/IMAGE/NAME":"/IMAGE/INDEX"),
                E("Value",byName?image.Name:image.Index.ToString()))),E("WillShowUI","Always")))));
        if(shell.HasElements) spec.Add(shell);
        var machine=E("RunSynchronous");
        void SystemSetting(string path)=>machine.Add(E("RunSynchronousCommand",new XAttribute(W+"action","add"),
            E("Order",machine.Elements().Count()+1),E("Path",path)));
        if(p.LongPaths) SystemSetting(@"%SystemRoot%\System32\reg.exe add HKLM\SYSTEM\CurrentControlSet\Control\FileSystem /v LongPathsEnabled /t REG_DWORD /d 1 /f");
        var login=Component("Shell-Setup");
        if(p.Privacy) login.Add(E("OOBE",E("ProtectYourPC",3)));
        var commands=E("FirstLogonCommands");
        void Explorer(string field,int value)=>commands.Add(E("SynchronousCommand",new XAttribute(W+"action","add"),
            E("Order",commands.Elements().Count()+1),E("CommandLine",$@"%SystemRoot%\System32\reg.exe add HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced /v {field} /t REG_DWORD /d {value} /f")));
        if(p.Extensions) Explorer("HideFileExt",0);
        if(p.Hidden) Explorer("Hidden",1);
        void Set(string key,string field,string type,string value)=>commands.Add(E("SynchronousCommand",new XAttribute(W+"action","add"),
            E("Order",commands.Elements().Count()+1),E("CommandLine",$@"%SystemRoot%\System32\reg.exe add HKCU\{key} /v {field} /t {type} /d {value} /f")));
        const string colors=@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        VisualModifier.Apply(p.Target,(key,field,type,value)=>{
            if(field=="DefaultValue")
                SystemSetting($@"%SystemRoot%\System32\reg.exe add HKLM\{key} /v {field} /t REG_DWORD /d {value} /f");
            else Set("\""+key+"\"",field,type,value==""?"\"\"":value);
        });
        if(machine.HasElements)spec.Add(Component("Deployment",machine));
        foreach(string key in p.Target.Choices)
        {
            switch(key)
            {
                case "LaunchToThisPC": Explorer("LaunchTo",1); break;
                case "HideTaskViewButton": Explorer("ShowTaskViewButton",0); break;
                case "HideInfoTip": Explorer("ShowInfoTip",0); break;
                case "ThumbnailsOrIcon": Explorer("IconsOnly",1); break;
                case "LeftTaskbar":
                case "ShowEndTask":
                    if(image==null||image.Build<22631) throw new InvalidDataException("Selecione uma imagem do Windows 11 23H2 ou posterior para esta opção da barra.");
                    if(key=="LeftTaskbar") Explorer("TaskbarAl",0);
                    else Set(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings","TaskbarEndTask","REG_DWORD","1");
                    break;
                case "TaskbarSearch": Set(@"Software\Microsoft\Windows\CurrentVersion\Search","SearchboxTaskbarMode","REG_DWORD","0"); break;
                case "FontSmoothing": Set(@"Control Panel\Desktop","FontSmoothing","REG_SZ","2"); break;
                case "SystemColorTheme": Set(colors,"SystemUsesLightTheme","REG_DWORD","0"); break;
                case "AppsColorTheme": Set(colors,"AppsUseLightTheme","REG_DWORD","0"); break;
                case "EnableTransparency": Set(colors,"EnableTransparency","REG_DWORD","0"); break;
                case "GameMode": case "GameDVR":
                    var pref=GamePreference.For(key=="GameMode"?"Modo de Jogo":"Sem gravação histórica");
                    Set(pref.Path,pref.ValueName,"REG_DWORD",pref.Change("<ausente>",true)); break;
            }
        }
        if(p.Brazil&&p.Target.HomeLocation!="")
            commands.Add(E("SynchronousCommand",new XAttribute(W+"action","add"),
                E("Order",commands.Elements().Count()+1),E("CommandLine",
                    @"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe -NoProfile -NonInteractive -Command Set-WinHomeLocation -GeoId "+p.Target.HomeLocation)));
        if(p.Target.Queue)
            commands.Add(E("SynchronousCommand",new XAttribute(W+"action","add"),
                E("Order",commands.Elements().Count()+1),E("CommandLine",Provisioning.Command(p))));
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
        var actual=Parse(xml);
        if(!XNode.DeepEquals(actual,Parse(generated)))
            throw new InvalidDataException("XML diverge do projeto. Revise a comparação ou gere novamente. Exportação bloqueada.");
        UnattendAdapter.Validate(actual);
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
