using System.IO;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

namespace ResetExplode;

// Independent schema check on the final document after applying Nexus settings.
internal static class UnattendAdapter
{
    internal sealed record Entry(string Id,string DisplayName,string? LCID=null,string? Type=null);
    sealed record Component(string Id,string[] Passes);
    static Stream Resource(string name)=>(name=="Optional.json"
        ?typeof(UnattendAdapter).Assembly.GetManifestResourceStream("Nexus.Unattend."+name)
        :typeof(Schneegans.Unattend.UnattendGenerator).Assembly.GetManifestResourceStream("Schneegans.Unattend.resource."+name))
        ?? throw new InvalidDataException("Recurso de implantação ausente.");
    static T Load<T>(string name)
    {
        using var stream=Resource(name+".json");
        return JsonSerializer.Deserialize<T>(stream)??throw new InvalidDataException(name);
    }
    internal static readonly Entry[] Languages=Load<Entry[]>("ImageLanguage");
    internal static readonly Entry[] Locales=Load<Entry[]>("UserLocale");
    internal static readonly Entry[] Keyboards=Load<Entry[]>("KeyboardIdentifier");
    internal static readonly Entry[] Locations=Load<Entry[]>("GeoId");
    internal static readonly Entry[] Zones=Load<Entry[]>("TimeOffset");
    internal static readonly string[] Optional=Load<string[]>("Optional");
    static readonly Dictionary<string,string[]> Passes=Load<Component[]>("Component").ToDictionary(x=>x.Id,x=>x.Passes);
    static readonly Lazy<XmlSchemaSet> Schema=new(()=>{
        var set=new XmlSchemaSet{XmlResolver=null};
        using var stream=Resource("autounattend.xsd");
        using var reader=XmlReader.Create(stream,new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit});
        set.Add("urn:schemas-microsoft-com:unattend",reader);
        set.Compile();
        return set;
    });
    internal static void Validate(XElement root)
    {
        new XDocument(new XElement(root)).Validate(Schema.Value,null);
        XNamespace u=root.Name.Namespace;
        var seen=new HashSet<(string,string)>();
        foreach(var settings in root.Elements(u+"settings"))
        foreach(var component in settings.Elements(u+"component"))
        {
            string id=(string?)component.Attribute("name")??"", stage=(string?)settings.Attribute("pass")??"";
            if((string?)component.Attribute("processorArchitecture")!="amd64" ||
                !Passes.TryGetValue(id,out var stages)||!stages.Contains(stage)||!seen.Add((stage,id)))
                throw new InvalidDataException("Componente ou etapa incompatível, ausente ou duplicada.");
        }
    }
}

internal sealed record Destination
{
    public string Display {get;init;}="pt-BR";
    public string Setup {get;init;}="pt-BR";
    public string Locale {get;init;}="pt-BR";
    public string Keyboard {get;init;}="00010416";
    public string HomeLocation {get;init;}="";
    public string Locale2 {get;init;}="de-DE";
    public string Keyboard2 {get;init;}="00000407";
    public bool UseKeyboard2 {get;init;}
    public string Locale3 {get;init;}="es-ES";
    public string Keyboard3 {get;init;}="0000040a";
    public bool UseKeyboard3 {get;init;}
    public string Zone {get;init;}="E. South America Standard Time";
    public string Gpu {get;init;}="";
    public string Model {get;init;}="";
    public string Power {get;init;}="";
    public string[] Choices {get;init;}=[];
    public Dictionary<string,string> Visual {get;init;}=new();
    public string[] RemoveProvisioned {get;init;}=[];
    public int? PasswordAge {get;init;}
    public int? FailureLimit {get;init;}
    public int? LockMinutes {get;init;}
    public int? ResetMinutes {get;init;}
    internal void CheckPolicy()
    {
        if(PasswordAge is <1 or >999)throw new InvalidDataException("Validade de senha entre 1 e 999 dias.");
        if(FailureLimit==null&&LockMinutes==null&&ResetMinutes==null)return;
        if(FailureLimit is null or <1 or >999||LockMinutes is null or <1 or >99999||
           ResetMinutes is null or <1 or >99999||ResetMinutes>LockMinutes)
            throw new InvalidDataException("Preencha os três limites. A janela deve ser menor ou igual à duração.");
    }
    public string Background {get;init;}="";
    internal string EffectiveAccent=>Accent==""&&Choices?.Contains("CustomColorMode")==true?"#0078D4":Accent;
    public string Accent {get;init;}="";
    public bool AccentBorders {get;init;}
    public bool AccentStart {get;init;}
    public bool Queue {get;init;}
    internal static readonly string[] Gpus=["","NVIDIA GeForce","AMD Radeon","Intel Arc","Integrado ou outro"];
    internal static readonly string[] Plans=["","Economia de energia","Equilibrado","Alto desempenho","Ultimate Performance","Nexus Gaming"];
    internal static readonly string[] Stores=["Valve.Steam","Ubisoft.Connect","EpicGames.EpicGamesLauncher","ElectronicArts.EADesktop","Blizzard.BattleNet","GOG.Galaxy"];
    internal static readonly Dictionary<string,string> Options=new(){
        ["UseNarrator"]="Ativar o Narrador durante a instalação e no primeiro acesso",
        ["DeleteEdgeDesktopIcon"]="Remover o atalho do Edge da área de trabalho",
        ["PreventAutomaticReboot"]="Evitar reinício automático por atualizações com usuário conectado",
        ["AuditProcesses"]="Auditar criação de processos sem registrar linhas de comando",
        ["HardenSystemDriveAcl"]="Restringir a criação de pastas na raiz do sistema · pode afetar aplicativos",
        ["ConfigureLocks"]="Teclado · definir estado inicial das três teclas (desmarcadas começam desligadas)",
        ["IgnoreCapsLock"]="Ignorar a tecla Caps Lock após definir o estado inicial",
        ["IgnoreNumLock"]="Ignorar a tecla Num Lock após definir o estado inicial",
        ["IgnoreScrollLock"]="Ignorar a tecla Scroll Lock após definir o estado inicial",
        ["ShowAllTrayIcons"]="Mostrar todos os ícones da bandeja · no Windows 11 cria tarefa a cada minuto",
        ["DisableLastAccess"]="NTFS · não atualizar o último acesso no destino (afeta auditorias e backups)",
        ["CapsLock"]="Iniciar com Caps Lock ligado",
        ["NumLock"]="Iniciar com Num Lock ligado",
        ["ScrollLock"]="Iniciar com Scroll Lock ligado",
        ["LocalAccount"]="OOBE · sugerir conta local interativa (depende da edição)",
        ["SkipWifi"]="OOBE · ocultar configuração Wi-Fi (exige conta local, não dispensa internet)",
        ["ExpressEnable"]="OOBE · aceitar ajustes expressos de privacidade",
        ["DisableWidgets"]="Windows 11 · desativar widgets",
        ["ClassicContextMenu"]="Windows 11 · menu de contexto clássico",
        ["EmptyStartPins"]="Windows 11 · iniciar sem aplicativos fixados",
        ["EmptyStartTiles"]="Windows 10 · iniciar sem blocos",
        ["EmptyTaskbarIcons"]="Barra · não fixar aplicativos padrão",
        ["SearchIcon"]="Barra · pesquisa só com ícone",
        ["SearchLabel"]="Barra · pesquisa com rótulo",
        ["DisableBingResults"]="Pesquisa · sem sugestões da web",
        ["ShowProtected"]="Explorador · exibir arquivos de sistema protegidos (cuidado ao excluir)",
        ["HideEdgeFre"]="Edge · ocultar boas-vindas",
        ["DisableEdgeStartupBoost"]="Edge · desativar inicialização acelerada",
        ["TurnOffSystemSounds"]="Som · silenciar eventos do sistema",
        ["DisablePointerPrecision"]="Mouse · desativar precisão aprimorada",
        ["DisableAppSuggestions"]="Aplicativos · desativar sugestões",
        ["DisableFastStartup"]="Energia · desativar inicialização rápida",
        ["DisableAutomaticRestartSignOn"]="Acesso · impedir entrada automática após reiniciar",
        ["PreventDeviceApps"]="Dispositivos · evitar instalação automática de aplicativos associados",
        ["LaunchToThisPC"]="Abrir o Explorador em Este Computador",
        ["HideTaskViewButton"]="Ocultar botão Visão de Tarefas",
        ["HideInfoTip"]="Ocultar dicas de arquivos",
        ["ThumbnailsOrIcon"]="Mostrar ícones em vez de miniaturas",
        ["CustomColorMode"]="Cores · aplicar o tema completo do Schneegans (realce #0078D4 se vazio)",
        ["AppsColorTheme"]="Tema escuro em aplicativos",
        ["SystemColorTheme"]="Tema escuro no sistema",
        ["EnableTransparency"]="Desligar transparência",
        ["FontSmoothing"]="Suavizar fontes",
        ["ShowEndTask"]="Finalizar tarefa na barra do Windows 11",
        ["LeftTaskbar"]="Alinhar barra à esquerda no Windows 11",
        ["TaskbarSearch"]="Ocultar pesquisa na barra",
        ["GameMode"]="Solicitar Modo de Jogo",
        ["GameDVR"]="Parar captura em segundo plano da Game Bar",
        ["VcX86"]="Fila · incluir Visual C++ 2015+ x86 para jogos de 32 bits",
        ["Nexus"]="Verificar instalador oficial do Nexus · instalação manual"
    };
    internal void Check()
    {
        CheckPolicy();
        VisualModifier.Check(Visual);
        if(RemoveProvisioned==null||RemoveProvisioned.Length>UnattendEngine.RemovalIds.Length||
            RemoveProvisioned.Distinct().Count()!=RemoveProvisioned.Length||
            RemoveProvisioned.Any(id=>!UnattendEngine.RemovalIds.Contains(id)))
            throw new InvalidDataException("Pacote de instalação desconhecido ou repetido.");
        foreach(string color in new[]{Accent,Background})
            if(color==null||color!=""&&!System.Text.RegularExpressions.Regex.IsMatch(color,@"\A#[a-fA-F0-9]{6}\z"))
                throw new InvalidDataException("Use uma cor hexadecimal no formato #RRGGBB.");
        if(EffectiveAccent==""&&(AccentStart||AccentBorders))
            throw new InvalidDataException("Escolha a cor de realce antes de aplicá-la.");
        if((HomeLocation!=""&&!UnattendAdapter.Locations.Any(x=>x.Id==HomeLocation))||
            !UnattendAdapter.Locales.Any(x=>x.Id==Locale2)||!UnattendAdapter.Locales.Any(x=>x.Id==Locale3)||
            !UnattendAdapter.Keyboards.Any(x=>x.Id==Keyboard2)||!UnattendAdapter.Keyboards.Any(x=>x.Id==Keyboard3)||
            (UseKeyboard3&&!UseKeyboard2))throw new InvalidDataException("Confira a região e a sequência dos teclados adicionais.");
        if(!UnattendAdapter.Languages.Any(x=>x.Id==Display)||!UnattendAdapter.Languages.Any(x=>x.Id==Setup)||
            !UnattendAdapter.Locales.Any(x=>x.Id==Locale)||!UnattendAdapter.Keyboards.Any(x=>x.Id==Keyboard)||
            !UnattendAdapter.Zones.Any(x=>x.Id==Zone)||!Gpus.Contains(Gpu)||!Plans.Contains(Power)||
            Model==null||Model.Length>80||Model.Any(char.IsControl)||Choices==null||Choices.Length>Options.Count||
            Choices.Any(x=>x==null||!Options.ContainsKey(x))||Choices.Distinct().Count()!=Choices.Length)
            throw new InvalidDataException("Opção de destino inválida. Confira o projeto.");
    }
    // Adapted from Schneegans modifier/Locales.cs (MIT). IMEs carry a complete input profile.
    string Layout(string locale,string keyboard)
    {
        var pair=UnattendAdapter.Keyboards.Single(x=>x.Id==keyboard);
        if(pair.Type=="IME")return pair.Id;
        var selected=UnattendAdapter.Locales.Single(x=>x.Id==locale);
        if(selected.LCID=="1000")
        {
            var replacement=UnattendAdapter.Locales.FirstOrDefault(x=>x.Id==Display);
            if(replacement==null&&Display=="zh-CN")replacement=UnattendAdapter.Locales.Single(x=>x.Id=="zh");
            if(replacement==null&&Display=="zh-TW")replacement=UnattendAdapter.Locales.Single(x=>x.Id=="zh-Hant");
            selected=replacement??selected;
        }
        return selected.LCID+":"+keyboard;
    }
    internal string Input=>Layout(Locale,Keyboard)+(UseKeyboard2?";"+Layout(Locale2,Keyboard2):"")+
        (UseKeyboard2&&UseKeyboard3?";"+Layout(Locale3,Keyboard3):"");
}
