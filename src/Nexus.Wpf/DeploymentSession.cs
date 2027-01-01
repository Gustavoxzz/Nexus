using System.Collections.Immutable;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using S=Schneegans.Unattend;

namespace ResetExplode;

// Transient only. Never accepted by the JSON project loader or serialized into reports.
internal sealed class DeploymentSession
{
    internal static bool AllowedComponent(string id)=>id!="Microsoft-Windows-Deployment"&&UnattendEngine.Catalog.Components.ContainsKey(id);
    // These components own commands, credentials, disk choices and OOBE.
    // Only simple, non-conflicting siblings can be added to their generated content.
    static bool CanExtend(S.ComponentAndPass key,XElement e)
    {
        if(e.HasAttributes||e.HasElements||e.Value.Length is 0 or >128||e.Value.Any(char.IsControl))return false;
        return (key.Component,key.Pass,e.Name.LocalName) switch {
            ("Microsoft-Windows-Setup",S.Pass.windowsPE,"EnableNetwork")=>e.Value=="false",
            ("Microsoft-Windows-Shell-Setup",S.Pass.specialize or S.Pass.oobeSystem,"RegisteredOwner")=>true,
            ("Microsoft-Windows-Shell-Setup",S.Pass.specialize,"CopyProfile")=>e.Value=="false",
            ("Microsoft-Windows-International-Core" or "Microsoft-Windows-International-Core-WinPE",_,"UILanguageFallback")
                =>UnattendEngine.Catalog.ImageLanguages.ContainsKey(e.Value),
            _=>false
        };
    }
    // Supplemental markup may not override settings protected by the deployment wizard.
    static readonly HashSet<string> Reserved=new(StringComparer.OrdinalIgnoreCase){
        "EnableLUA","DisableAntiSpyware","DisableRealtimeMonitoring","DisableAntiVirus","DisableWindowsDefender",
        "DisableFirewall","EnableFirewall","UserData","UseConfigurationSet","HideEULAPage","KeyMaterial",
        "component","settings","Credentials","AutoLogon","ProductKey","DiskConfiguration"
    };
    static bool Protected(XName name)=>Reserved.Contains(name.LocalName)||
        name.LocalName.EndsWith("Password",StringComparison.OrdinalIgnoreCase);
    internal const int Limit=15;
    internal readonly List<S.Script> Scripts=[];
    internal readonly List<S.Account> Accounts=[];
    internal readonly Dictionary<S.ComponentAndPass,string> Markup=[];
    internal sealed record WinPe(bool ByEdition,bool Compact,bool Pause,int? Initial,int? Maximum)
    {
        internal S.GeneratePESettings Build(SetupImage? image,bool byName,S.UnattendGenerator g)
        {
            if(image==null||image.Index<1||image.Release=="desconhecido"||
               image.Edition.StartsWith("Server",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Escolha uma imagem de cliente reconhecida para o WinPE.");
            if(ByEdition&&byName)throw new InvalidDataException("Escolha edição ou nome, nunca ambos.");
            S.IInstallFromSettings source;
            if(ByEdition)
            {
                string expected="Windows "+image.Release.Split(' ')[0]+" ";
                var edition=g.WindowsEditions.Values.SingleOrDefault(e=>e.Visible&&image.Name==expected+e.DisplayName)
                    ??throw new InvalidDataException("A edição da imagem não corresponde ao catálogo do gerador.");
                source=new S.EditionInstallFromSettings(edition);
            }
            else if(byName)
            {
                if(image.Name.Length>100||image.Name.Any(c=>!char.IsAsciiLetterOrDigit(c)&&!" ._-".Contains(c)))
                    throw new InvalidDataException("Nome não seguro para CMD. Selecione por índice.");
                source=new S.NameInstallFromSettings(image.Name);
            }
            else source=new S.IndexInstallFromSettings(image.Index);
            S.IPagingFileSettings paging=new S.AutomaticPagingFileSettings();
            if(Initial!=null||Maximum!=null)
            {
                if(Initial is not int min||Maximum is not int max||min<16||max<min||max>65536)
                    throw new InvalidDataException("Paginação em MiB requer 16 ≤ inicial ≤ máximo ≤ 65536.");
                paging=new S.CustomPagingFileSettings(min,max);
            }
            // No automatic target, formatting or arbitrary diskpart code. Upstream
            // pauses for manual partition preparation in the guest before DISM.
            return new(new S.InteractivePartitionSettings(),source,paging,false,false,true,Pause,Compact,false);
        }
    }
    internal WinPe? PE;
    internal enum EditionMode { Interactive, Generic, Firmware, Custom }
    internal EditionMode Edition;
    internal string EditionId="",SetupKey="",Activation="",Policy="";
    internal bool ConfigurationSet,OneSignIn,DisableShortNames,DisableWpbt,AllowSensitive;
    internal static readonly string[] GuestTools=[nameof(S.Configuration.VBoxGuestAdditions),
        nameof(S.Configuration.VMwareTools),nameof(S.Configuration.VirtIoGuestTools),nameof(S.Configuration.ParallelsTools)];
    internal string Guest="";
    static S.ProductKey Key(string value)
    {
        // ProductKey's own exception includes the input. Do not let it escape.
        if(value.Length!=29||value.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='-'))
            throw new InvalidDataException("Formato de chave inválido.");
        try{return new(value);}
        catch(S.ConfigurationException){throw new InvalidDataException("Confira os cinco grupos da chave.");}
    }
    S.Configuration Advanced(S.Configuration c,SetupImage? image,S.UnattendGenerator g)
    {
        if((Edition==EditionMode.Generic)!=(EditionId!="")||(Edition==EditionMode.Custom)!=(SetupKey!="")||
            SetupKey!=""&&Activation!=""||!Enum.IsDefined(Edition))
            throw new InvalidDataException("Revise a fonte da edição. A chave personalizada também define a ativação.");
        if((SetupKey!=""||Activation!=""||OneSignIn)&&(!AllowSensitive||!CleanupAfterLogon||!Obscure))
            throw new InvalidDataException("Confirme dados sensíveis, obscurecimento e limpeza no primeiro acesso.");
        if((Edition!=EditionMode.Interactive||ConfigurationSet||Activation!=""||Guest!=""||DisableWpbt||Policy!="")&&
           (image==null||image.Release=="desconhecido"||image.Edition.StartsWith("Server",StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Escolha uma imagem de cliente reconhecida para as opções avançadas.");
        if(PE!=null&&(Edition!=EditionMode.Interactive||ConfigurationSet)||PE==null&&DisableShortNames)
            throw new InvalidDataException("A edição do Setup e o conjunto de configuração exigem Setup padrão. Nomes 8.3 exigem WinPE gerado.");
        if(PE==null)
        {
            S.IEditionSettings edition=Edition switch{
                EditionMode.Generic when g.WindowsEditions.TryGetValue(EditionId,out var e)&&e.Visible&&
                    image!.Name=="Windows "+image.Release.Split(' ')[0]+" "+e.DisplayName=>new S.UnattendedEditionSettings(e),
                EditionMode.Firmware=>new S.FirmwareEditionSettings(),
                EditionMode.Custom=>new S.CustomEditionSettings(Key(SetupKey)),
                EditionMode.Interactive=>new S.InteractiveEditionSettings(),
                _=>throw new InvalidDataException("A edição escolhida não corresponde ao nome da imagem.")
            };
            c=c with{PESettings=new S.DefaultPESettings(edition,false,ConfigurationSet)};
        }
        if(Activation!="")c=c with{ActivationKey=Key(Activation)};
        if(Guest!=""&&!GuestTools.Contains(Guest))throw new InvalidDataException("Ferramenta de VM desconhecida.");
        if(Policy!="")
        {
            var policy=Document(Policy).Root!;
            if(policy.Name!="AppLockerPolicy"||!policy.Elements("RuleCollection").Any()||
               policy.Elements().Any(e=>e.Name!="RuleCollection"||(string?)e.Attribute("EnforcementMode")!="AuditOnly"))
                throw new InvalidDataException("Use apenas coleções AppLocker de auditoria em uma VM limpa.");
            c=c with{AppLockerSettings=new S.ConfigureAppLockerSettings(Policy)};
        }
        return c with{DisableWpbt=DisableWpbt,VBoxGuestAdditions=Guest==nameof(S.Configuration.VBoxGuestAdditions),
            VMwareTools=Guest==nameof(S.Configuration.VMwareTools),VirtIoGuestTools=Guest==nameof(S.Configuration.VirtIoGuestTools),
            ParallelsTools=Guest==nameof(S.Configuration.ParallelsTools)};
    }
    internal bool CleanupAfterLogon,RestartExplorer,Obscure=true,PromptName,ImplicitZone;
    internal S.IProfileWifiSettings? Network;
    internal string ExplicitZone="";
    internal string NameScript="",Wallpaper="",LockScreen="",Pins="",Tiles="",Taskbar="";
    internal static S.ScriptType[] Types(S.ScriptPhase phase)=>S.ScriptExtensions.GetAllowedTypes(phase).ToArray();
    internal static XDocument Document(string xml)
    {
        using var reader=XmlReader.Create(new StringReader(xml),new XmlReaderSettings{
            DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65536});
        var document=XDocument.Load(reader);
        if(document.Root==null||document.DescendantNodes().Any(x=>x is XProcessingInstruction))
            throw new InvalidDataException("XML complementar inválido.");
        return document;
    }
    internal static S.IProfileWifiSettings Wifi(string ssid,string password,S.WifiAuthentications mode,bool hidden,string xml)
    {
        if(xml.Length!=0)
        {
            if(ssid!=""||password!=""||hidden||mode!=S.WifiAuthentications.Open)
                throw new InvalidDataException("Use o perfil WLAN ou os parâmetros da rede, separadamente.");
            Document(xml);
            return CheckNetwork(new S.XmlWifiSettings(xml));
        }
        if(string.IsNullOrWhiteSpace(ssid)||Encoding.UTF8.GetByteCount(ssid)>32||ssid.Any(char.IsControl)||
           !Enum.IsDefined(mode)||(mode==S.WifiAuthentications.Open ? password!="" : password.Length is <8 or >63))
            throw new InvalidDataException("Confira SSID, modo e senha da rede.");
        return CheckNetwork(new S.ParameterizedWifiSettings(ssid,password,true,mode,hidden));
    }
    static S.IProfileWifiSettings CheckNetwork(S.IProfileWifiSettings network)
    {
        // Upstream interpolates Name twice into a double-quoted PowerShell netsh command.
        // Reject even smart quotes and expansions, and never connect using an alias as the SSID.
        if(network.ConnectAutomatically&&(string.IsNullOrWhiteSpace(network.Name)||
            network.Name!=network.Ssid||Encoding.UTF8.GetByteCount(network.Name)>32||
            network.Name.Any(c=>!char.IsLetterOrDigit(c)&&!" ._-@#()+".Contains(c))))
            throw new InvalidDataException("Conexão automática exige nome igual ao SSID, sem caracteres de comando.");
        return network;
    }
    static void CheckLayout(string xml)
    {
        if(Document(xml).Root!.Name.LocalName!="LayoutModificationTemplate")
            throw new InvalidDataException("O layout deve usar LayoutModificationTemplate.");
    }
    internal readonly HashSet<string> SessionRemovals=[];
    internal S.Configuration Apply(S.Configuration c,SetupImage? image,S.UnattendGenerator g,bool byName=false,SetupPlan? plan=null)
    {
        c=Advanced(c,image,g);
        foreach(string id in SessionRemovals.Order(StringComparer.Ordinal))
        {
            if(plan==null||!UnattendEngine.SessionPackages.Contains(id))
                throw new InvalidDataException("Remoção de sessão inválida.");
            c=c with{Bloatwares=c.Bloatwares.Add(UnattendEngine.ForImage(g.Bloatwares[id],image,plan))};
        }
        if(PE!=null)
        {
            if(Markup.Keys.Any(k=>k.Pass==S.Pass.windowsPE))
                throw new InvalidDataException("O WinPE gerado substitui os componentes desta etapa.");
            c=c with{PESettings=PE.Build(image,byName,g) with{Disable8Dot3Names=DisableShortNames}};
        }
        if(new[]{NameScript,Wallpaper,LockScreen,Pins,Tiles,Taskbar}.Concat(Markup.Values)
           .Any(x=>x.Contains("-ExecutionPolicy",StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Revise a política do conteúdo complementar.");
        if(Accounts.Count>Limit||Markup.Count>Limit||Scripts.GroupBy(s=>s.Phase).Any(group=>group.Count()>Limit))
            throw new InvalidDataException("Limite de quinze entradas por grupo.");
        foreach(var s in Scripts)
            if(!Enum.IsDefined(s.Phase)||!Types(s.Phase).Contains(s.Type)||string.IsNullOrWhiteSpace(s.Content)||
               s.Content.Contains("-ExecutionPolicy",StringComparison.OrdinalIgnoreCase)||s.Content.Length>32768)
                throw new InvalidDataException("Revise o tipo, o tamanho e a política dos scripts.");
        if(RestartExplorer&&!Scripts.Any(s=>s.Phase==S.ScriptPhase.UserOnce))
            throw new InvalidDataException("Reiniciar o Explorer requer um script para cada usuário.");
        c=c with {ScriptSettings=new S.ScriptSettings(Scripts.ToArray(),RestartExplorer)};
        if(OneSignIn&&(Accounts.Count==0||
            (Accounts.FirstOrDefault(a=>a.Group==S.Constants.AdministratorsGroup)?.Password.Length??0)<12||c.DisableAutomaticRestartSignOn))
            throw new InvalidDataException("Primeiro login exige administrador local com senha temporária de 12 ou mais caracteres e opções compatíveis.");
        if(Accounts.Count!=0)
        {
            if(Accounts.Any(a=>a.Password.Length is <1 or >127||a.Name.Length>20||a.DisplayName.Length>256||
                (a.Group!=S.Constants.AdministratorsGroup&&a.Group!=S.Constants.UsersGroup)))
                throw new InvalidDataException("Revise os nomes, grupos e senhas das contas.");
            c=c with {AccountSettings=new S.UnattendedAccountSettings(Accounts.ToImmutableList(),OneSignIn?new S.OwnAutoLogonSettings():new S.NoneAutoLogonSettings(),Obscure)};
        }
        if(CleanupAfterLogon)
        {
            // DeleteModifier needs an administrator at first logon. An unattended account must opt in separately.
            if(c.AccountSettings is S.UnattendedAccountSettings&&!OneSignIn)
                throw new InvalidDataException("A limpeza do gerador exige primeiro acesso administrativo confirmado.");
            c=c with{KeepSensitiveFiles=false};
        }
        if(Network!=null)
        {
            if(c.WifiSettings is S.SkipWifiSettings)throw new InvalidDataException("Desmarque pular Wi-Fi para incluir uma rede.");
            c=c with {WifiSettings=CheckNetwork(Network)};
        }
        if(PromptName||NameScript!="")
        {
            if(c.ComputerNameSettings is S.CustomComputerNameSettings||PromptName&&NameScript!="")
                throw new InvalidDataException("Escolha apenas um método para definir o nome do PC.");
            c=c with {ComputerNameSettings=PromptName?new S.PromptComputerNameSettings():new S.ScriptComputerNameSettings(NameScript)};
        }
        if(ExplicitZone!="")
        {
            if(ImplicitZone||!UnattendAdapter.Zones.Any(x=>x.Id==ExplicitZone))
                throw new InvalidDataException("Escolha um único fuso horário do catálogo.");
            c=c with{TimeZoneSettings=g.CreateExplicitTimeZoneSettings(ExplicitZone)};
        }
        if(ImplicitZone)c=c with {TimeZoneSettings=S.Configuration.Default.TimeZoneSettings};
        if(Wallpaper!="")
        {
            if(c.WallpaperSettings is not S.DefaultWallpaperSettings)throw new InvalidDataException("Remova a cor fixa antes de usar um script de papel de parede.");
            c=c with {WallpaperSettings=new S.ScriptWallpaperSettings(Wallpaper)};
        }
        if(LockScreen!="")c=c with {LockScreenSettings=new S.ScriptLockScreenSettings(LockScreen)};
        if(Pins!="")
        {
            if(image==null||image.Build<22631||c.StartPinsSettings is not S.DefaultStartPinsSettings)
                throw new InvalidDataException("Use Windows 11 23H2 ou posterior e desmarque a limpeza do menu.");
            using var parsed=JsonDocument.Parse(Pins);
            var root=parsed.RootElement;
            if(root.ValueKind!=JsonValueKind.Object||!root.TryGetProperty("pinnedList",out var pins)||
                pins.ValueKind!=JsonValueKind.Array||root.EnumerateObject().Count(p=>p.Name=="pinnedList")!=1||
                pins.EnumerateArray().Any(pin=>pin.ValueKind!=JsonValueKind.Object))
                throw new InvalidDataException("O JSON deve conter uma única lista pinnedList.");
            c=c with {StartPinsSettings=new S.CustomStartPinsSettings(Pins)};
        }
        if(Tiles!="")
        {
            if(image?.Build is not (19044 or 19045)||c.StartTilesSettings is not S.DefaultStartTilesSettings)
                throw new InvalidDataException("Use Windows 10 compatível e desmarque limpar blocos.");
            CheckLayout(Tiles);
            c=c with {StartTilesSettings=new S.CustomStartTilesSettings(Tiles)};
        }
        if(Taskbar!="")
        {
            if(c.TaskbarIcons is not S.DefaultTaskbarIcons)throw new InvalidDataException("Desmarque esvaziar barra de tarefas.");
            CheckLayout(Taskbar);
            c=c with {TaskbarIcons=new S.CustomTaskbarIcons(Taskbar)};
        }
        if(Markup.Count==0)return c;
        // The upstream modifier replaces a component's entire body. Never let it erase generated settings.
        var basis=AnswerFile.Parse(g.GenerateXml(c).OuterXml);
        XNamespace u=basis.Name.Namespace;
        var additions=ImmutableDictionary.CreateBuilder<S.ComponentAndPass,string>();
        foreach(var (key,content) in Markup)
        {
            if(!g.Components.TryGetValue(key.Component,out var component)||!component.Passes.Contains(key.Pass)||
               key.Component=="Microsoft-Windows-Deployment")
                throw new InvalidDataException("Componente reservado pelo projeto ou incompatível com a etapa.");
            var existing=basis.Elements(u+"settings").Where(x=>(string?)x.Attribute("pass")==key.Pass.ToString())
                .Elements(u+"component").SingleOrDefault(x=>(string?)x.Attribute("name")==key.Component);
            var fragment=Document($"<root xmlns='{u}' xmlns:wcm='http://schemas.microsoft.com/WMIConfig/2002/State'>{content}</root>");
            var body=fragment.Root!;
            if(!body.HasElements||body.Nodes().Any(n=>n is XText t&&!string.IsNullOrWhiteSpace(t.Value))||
               body.Descendants().Any(x=>x.Name.Namespace!=u||Protected(x.Name)||
               x.Attributes().Any(a=>!a.IsNamespaceDeclaration&&Protected(a.Name))))
                throw new InvalidDataException("Remova credenciais, opções protegidas e elementos externos ao componente.");
            if(existing!=null||key.Component is "Microsoft-Windows-Setup" or "Microsoft-Windows-Shell-Setup")
            {
                var fields=body.Elements().ToArray();
                if(fields.Select(x=>x.Name).Distinct().Count()!=fields.Length||
                   fields.Any(e=>!CanExtend(key,e)||existing?.Element(e.Name)!=null))
                    throw new InvalidDataException("O campo conflita com o projeto ou não pode ser mesclado com segurança.");
            }
            // ComponentsModifier replaces the entire body and OrderModifier skips
            // user-supplied components. Keep the upstream's already ordered commands.
            string prefix="";
            if(existing?.HasElements==true)
            {
                // Recreate precisely the namespace context of ComponentsModifier's
                // fragment parser. Serializing detached children changes wcm prefixes.
                var container=new XElement(u+"root",new XAttribute(XNamespace.Xmlns+"wcm",
                    "http://schemas.microsoft.com/WMIConfig/2002/State"),existing.Elements());
                var xml=container.ToString(SaveOptions.DisableFormatting|SaveOptions.OmitDuplicateNamespaces);
                prefix=xml[(xml.IndexOf('>')+1)..xml.LastIndexOf('<')];
            }
            additions.Add(key,prefix+content);
        }
        return c with {Components=additions.ToImmutable()};
    }
}
