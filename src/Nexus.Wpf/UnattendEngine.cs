using System.Collections.Immutable;
using System.IO;
using System.Xml.Linq;
using S=Schneegans.Unattend;

namespace ResetExplode;

internal static class UnattendEngine
{
    internal const string Revision="cd033fc466bf3ba68c0799eda70796cbb4b7114d";
    static readonly Lazy<S.UnattendGenerator> Library=new(()=>new());
    internal static S.UnattendGenerator Catalog=>Library.Value;
    // Exact package-only steps audited at Revision. New upstream entries require review.
    internal static readonly string[] PackageIds=[
        "RemoveZuneMusic","RemovePaint3D","RemoveSkype","RemoveZuneVideo","RemovePhotos","RemoveNews",
        "RemoveWeather","RemovePeople","RemoveToDo","RemoveSolitaire","RemoveStickyNotes","Remove3DViewer",
        "RemoveMaps","RemoveVoiceRecorder","RemoveClipchamp","RemovePowerAutomate","RemoveOneNote",
        "RemoveClock","RemoveCalculator","RemoveCamera","RemoveYourPhone","RemoveGetHelp","RemoveFeedbackHub",
        "RemoveOffice365","RemoveGetStarted","RemoveCortana","RemoveMailCalendar","RemoveMixedReality","RemoveWallet"
    ];
    internal static readonly string[] Capabilities=[
        "RemoveWindowsMediaPlayer","RemoveWordPad","RemoveStepsRecorder","RemoveMathInputPanel",
        "RemovePowerShellISE","RemoveOpenSSHClient","RemoveHandwriting","RemoveOneSync"
    ];
    // Multi-step records must be filtered before calling the library. Its remover
    // iterates every supplied step, including those for other Windows releases.
    internal static readonly string[] VersionedIds=[
        "RemoveMediaFeatures","RemoveNotepadClassic","RemovePaint","RemoveSnippingTool",
        "RemoveWindowsTerminal","RemoveQuickAssist","RemoveBingSearch","RemoveRecall",
        "RemoveRdpClient","RemoveSpeech","RemoveInternetExplorer","RemoveNotepad",
        "RemoveOneDrive","RemoveOutlook","RemoveTeams","RemoveDevHome","RemoveCopilot","RemoveXboxApps"
    ];
    internal static readonly string[] RemovalIds=[..PackageIds,..Capabilities,"RemovePowerShell2",..VersionedIds];

    internal static readonly string[] SessionPackages=["RemoveFamily","RemoveWindowsHello","RemoveGameAssist"];
    internal static S.Bloatware ForImage(S.Bloatware pkg,SetupImage? image,SetupPlan plan)
    {
        if(image==null||image.Release=="desconhecido"||image.Edition.StartsWith("Server",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Escolha uma imagem de cliente reconhecida para remover recursos.");
        if(!VersionedIds.Contains(pkg.Id)&&!SessionPackages.Contains(pkg.Id))return pkg;
        string family="Windows "+image.Release.Split(' ')[0],release="Windows "+image.Release;
        var steps=pkg.Steps.Where(step=>step.AppliesTo.Contains(family)||step.AppliesTo.Contains(release)).ToImmutableList();
        if(steps.Count==0||steps.OfType<S.SelectorBloatwareStep>().Any(x=>plan.Debloat.Contains(x.Selector,StringComparer.OrdinalIgnoreCase))
            ||pkg.Id=="RemoveSpeech"&&plan.Target.Choices.Contains("UseNarrator")
            ||pkg.Id=="RemoveXboxApps"&&plan.Target.Choices.Contains("GameDVR"))
            throw new InvalidDataException($"Recurso incompatível com esta versão, acessibilidade ou fila · {pkg.DisplayName}.");
        return new S.Bloatware(pkg.DisplayName,pkg.Id["Remove".Length..],steps);
    }
    internal static IEnumerable<S.Bloatware> Packages=>RemovalIds.Select(key=>Library.Value.Bloatwares[key]);
    internal static S.Configuration Configure(SetupPlan p,SetupImage? image)
    {
        p.Check();
        var g=Library.Value;
        var d=p.Target;
        bool Is(string id)=>d.Choices.Contains(id);
        bool Field(string id)=>d.Visual.ContainsKey(id);
        string Mode(string id)=>d.Visual.GetValueOrDefault(id,"Default");
        if((Is("ShowEndTask")||Is("LeftTaskbar")||Is("ClassicContextMenu")||Is("DisableWidgets")||Is("EmptyStartPins"))&&
           (image==null||image.Build<22631))
            throw new InvalidDataException("Selecione uma imagem do Windows 11 23H2 ou posterior para esta opção.");
        if(Is("EmptyStartTiles")&&image?.Build is not (19044 or 19045))
            throw new InvalidDataException("A limpeza dos blocos exige uma imagem compatível do Windows 10.");
        if(Mode("EffectsMode")!="Default"&&(Is("ThumbnailsOrIcon")||Is("FontSmoothing")))
            throw new InvalidDataException("Desmarque as opções isoladas de fontes e miniaturas antes de aplicar efeitos.");
        if(new[]{"TaskbarSearch","SearchIcon","SearchLabel"}.Count(Is)>1)
            throw new InvalidDataException("Escolha um único estilo de pesquisa da barra.");
        if(Is("ExpressEnable")&&p.Privacy)throw new InvalidDataException("Escolha apenas uma política de privacidade.");
        if(Is("ShowProtected")&&!p.Hidden)throw new InvalidDataException("Ative também a exibição de arquivos ocultos.");
        if(Is("SkipWifi")&&!Is("LocalAccount"))throw new InvalidDataException("Revise o uso de Wi-Fi com uma conta online.");
        if(!Is("ConfigureLocks")&&new[]{"NumLock","CapsLock","ScrollLock"}.Any(name=>Is(name)||Is("Ignore"+name)))
            throw new InvalidDataException("Ative a configuração do estado inicial do teclado.");
        S.LockKeySetting Key(string name)=>new(Is(name)?S.LockKeyInitial.On:S.LockKeyInitial.Off,Is("Ignore"+name)?S.LockKeyBehavior.Ignore:S.LockKeyBehavior.Toggle);
        S.LocaleAndKeyboard Pair(string locale,string keyboard)=>new(g.UserLocales[locale],g.KeyboardIdentifiers[keyboard]);
        var packages=Packages.Where(x=>d.RemoveProvisioned.Contains(x.Id)).Select(x=>ForImage(x,image,p)).ToImmutableList();
        foreach(var pkg in packages.Where(x=>!VersionedIds.Contains(x.Id)))
        {
            if(image==null||image.Release=="desconhecido"||image.Edition.StartsWith("Server",StringComparison.OrdinalIgnoreCase)||
                pkg.Steps.Count!=1||pkg.Steps.Any(step=>step is not S.SelectorBloatwareStep item||
                    !(PackageIds.Contains(pkg.Id) ? step is S.PackageBloatwareStep :
                      Capabilities.Contains(pkg.Id) ? step is S.CapabilityBloatwareStep :
                      pkg.Id=="RemovePowerShell2" && step is S.OptionalFeatureBloatwareStep)||
                    !step.AppliesTo.Contains("Windows "+image.Release.Split(' ')[0])||p.Debloat.Contains(item.Selector,StringComparer.OrdinalIgnoreCase)))
                throw new InvalidDataException($"Confira a imagem e remova escolhas duplicadas na fila · {pkg.DisplayName}.");
        }
        if(d.AccentStart&&!Is("SystemColorTheme"))
            throw new InvalidDataException("A cor no menu Iniciar requer tema de sistema escuro.");
        var c=S.Configuration.Default with {
            ShowAllTrayIcons=Is("ShowAllTrayIcons"),DisableLastAccess=Is("DisableLastAccess"),
            UseNarrator=Is("UseNarrator"),DeleteEdgeDesktopIcon=Is("DeleteEdgeDesktopIcon"),
            PreventAutomaticReboot=Is("PreventAutomaticReboot"),HardenSystemDriveAcl=Is("HardenSystemDriveAcl"),
            ProcessAuditSettings=Is("AuditProcesses")?new S.EnabledProcessAuditSettings(false):new S.DisabledProcessAuditSettings(),
            PasswordExpirationSettings=d.PasswordAge==null?new S.DefaultPasswordExpirationSettings():new S.CustomPasswordExpirationSettings(d.PasswordAge),
            LockoutSettings=d.FailureLimit==null?new S.DefaultLockoutSettings():new S.CustomLockoutSettings(d.FailureLimit,d.LockMinutes,d.ResetMinutes),
            Bloatwares=packages,
            ColorSettings=d.EffectiveAccent==""?new S.DefaultColorSettings():new S.CustomColorSettings(
                Is("SystemColorTheme")?S.ColorTheme.Dark:S.ColorTheme.Light,
                Is("AppsColorTheme")?S.ColorTheme.Dark:S.ColorTheme.Light,!Is("EnableTransparency"),
                d.AccentStart,d.AccentBorders,System.Drawing.ColorTranslator.FromHtml(d.EffectiveAccent)),
            WallpaperSettings=d.Background==""?new S.DefaultWallpaperSettings():
                new S.SolidWallpaperSettings(System.Drawing.ColorTranslator.FromHtml(d.Background)),
            PESettings=new S.DefaultPESettings(new S.InteractiveEditionSettings(),false,false),
            // No secrets, implicit cleanup, unattended login or external scripts in this profile.
            KeepSensitiveFiles=true,
            BypassNetworkCheck=false,
            ExpressSettings=p.Privacy?S.ExpressSettingsMode.DisableAll:Is("ExpressEnable")?S.ExpressSettingsMode.EnableAll:S.ExpressSettingsMode.Interactive,
            AccountSettings=Is("LocalAccount")?new S.InteractiveLocalAccountSettings():new S.InteractiveMicrosoftAccountSettings(),
            WifiSettings=Is("SkipWifi")?new S.SkipWifiSettings():new S.InteractiveWifiSettings(),
            EnableLongPaths=p.LongPaths,ShowFileExtensions=p.Extensions,
            HideFiles=Is("ShowProtected")?S.HideModes.None:p.Hidden?S.HideModes.HiddenSystem:S.HideModes.Hidden,
            LaunchToThisPC=Is("LaunchToThisPC"),HideTaskViewButton=Is("HideTaskViewButton"),
            LeftTaskbar=Is("LeftTaskbar"),ShowEndTask=Is("ShowEndTask"),HideInfoTip=Is("HideInfoTip"),
            TaskbarSearch=Is("TaskbarSearch")?S.TaskbarSearchMode.Hide:Is("SearchIcon")?S.TaskbarSearchMode.Icon:
                Is("SearchLabel")?S.TaskbarSearchMode.Label:S.TaskbarSearchMode.Box,
            ClassicContextMenu=Is("ClassicContextMenu"),DisableWidgets=Is("DisableWidgets"),
            DisableBingResults=Is("DisableBingResults"),HideEdgeFre=Is("HideEdgeFre"),
            DisableEdgeStartupBoost=Is("DisableEdgeStartupBoost"),TurnOffSystemSounds=Is("TurnOffSystemSounds"),
            DisablePointerPrecision=Is("DisablePointerPrecision"),DisableAppSuggestions=Is("DisableAppSuggestions"),
            DisableFastStartup=Is("DisableFastStartup"),DisableAutomaticRestartSignOn=Is("DisableAutomaticRestartSignOn"),
            PreventDeviceApps=Is("PreventDeviceApps"),
            StartPinsSettings=Is("EmptyStartPins")?new S.EmptyStartPinsSettings():new S.DefaultStartPinsSettings(),
            StartTilesSettings=Is("EmptyStartTiles")?new S.EmptyStartTilesSettings():new S.DefaultStartTilesSettings(),
            TaskbarIcons=Is("EmptyTaskbarIcons")?new S.EmptyTaskbarIcons():new S.DefaultTaskbarIcons(),
            Effects=Mode("EffectsMode") switch {
                "Custom"=>new S.CustomEffects(Enum.GetValues<S.Effect>().ToImmutableDictionary(x=>x,x=>Field(x.ToString()))),
                "Appearance"=>new S.BestAppearanceEffects(),"Performance"=>new S.BestPerformanceEffects(),_=>new S.DefaultEffects()},
            DesktopIcons=Mode("DesktopIconsMode")=="Custom"
                ?new S.CustomDesktopIconSettings(g.DesktopIcons.Values.ToDictionary(x=>x,x=>Field("Icon"+x.Id))):new S.DefaultDesktopIconSettings(),
            StartFolderSettings=Mode("StartFoldersMode")=="Custom"
                ?new S.CustomStartFolderSettings(g.StartFolders.Values.ToDictionary(x=>x,x=>Field("StartFolder"+x.Id))):new S.DefaultStartFolderSettings(),
            StickyKeysSettings=Mode("StickyKeysMode") switch {
                "Custom"=>new S.CustomStickyKeysSettings(Enum.GetValues<S.StickyKeys>().Where(x=>Field("StickyKeys"+x)).ToHashSet()),
                "Disabled"=>new S.DisabledStickyKeysSettings(),_=>new S.DefaultStickyKeysSettings()},
            LockKeySettings=Is("ConfigureLocks")
                ?new S.ConfigureLockKeySettings(Key("CapsLock"),Key("NumLock"),Key("ScrollLock")):new S.SkipLockKeySettings()
        };
        if(p.Host!="")c=c with{ComputerNameSettings=new S.CustomComputerNameSettings(p.Host)};
        if(!p.Brazil)return c;
        var first=Pair(d.Locale,d.Keyboard);
        var geo=d.HomeLocation!=""?g.GeoLocations[d.HomeLocation]:first.Locale.GeoLocation
            ??throw new InvalidDataException("Selecione explicitamente o país para esta localidade.");
        return c with{
            LanguageSettings=new S.UnattendedLanguageSettings(g.ImageLanguages[d.Display],first,
                d.UseKeyboard2?Pair(d.Locale2,d.Keyboard2):null,d.UseKeyboard3?Pair(d.Locale3,d.Keyboard3):null,geo),
            TimeZoneSettings=g.CreateExplicitTimeZoneSettings(d.Zone)
        };
    }

    internal static XElement Generate(S.Configuration configuration)
    {
        var root=AnswerFile.Parse(Library.Value.GenerateXml(configuration).OuterXml);
        XNamespace u=root.Name.Namespace;
        XNamespace s="https://schneegans.de/windows/unattend-generator/";
        if(root.Descendants(s+"Hash").SingleOrDefault()?.Value!=Revision)
            throw new InvalidDataException("Versão divergente do motor de resposta.");
        // Never authorize an empty automatic logon entry.
        if(configuration.AccountSettings is S.UnattendedAccountSettings {AutoLogonSettings:S.NoneAutoLogonSettings})
            root.Descendants(u+"AutoLogon").Where(x=>!x.HasElements&&x.Value=="").Remove();
        // Only the typed options of the current session may emit secrets.
        var setup=configuration.PESettings as S.DefaultPESettings;
        bool selected=setup?.EditionSettings is S.UnattendedEditionSettings or S.FirmwareEditionSettings or S.CustomEditionSettings;
        if(!selected)root.Descendants(u+"UserData").Remove();
        root.Descendants(u+"AcceptEula").Remove();
        root.Descendants(u+"HideEULAPage").Remove();
        if(setup?.UseConfigurationSet!=true)root.Descendants(u+"UseConfigurationSet").Remove();
        var activation=configuration.ActivationKey??(setup?.EditionSettings as S.CustomEditionSettings)?.ProductKey;
        var own=configuration.AccountSettings as S.UnattendedAccountSettings;
        bool once=own?.AutoLogonSettings is S.OwnAutoLogonSettings;
        var logon=root.Descendants(u+"AutoLogon").SingleOrDefault();
        if(once)
        {
            var first=own!.Accounts.First(a=>a.Group==S.Constants.AdministratorsGroup);
            if(configuration.KeepSensitiveFiles||!own.ObscurePasswords||logon?.Parent?.Attribute("name")?.Value!="Microsoft-Windows-Shell-Setup"||
               logon.Parent.Parent?.Attribute("pass")?.Value!="oobeSystem"||(string?)logon.Element(u+"Username")!=first.Name||
               (string?)logon.Element(u+"Enabled")!="true"||(string?)logon.Element(u+"LogonCount")!="1"||
               (string?)logon.Element(u+"Password")?.Element(u+"PlainText")!="false"||
               !root.Descendants(s+"File").Any(x=>x.Value.Contains("AutoLogonCount")&&x.Value.Contains("unattend-original.xml")))
                throw new InvalidDataException("Confira a proteção do primeiro login.");
        }
        if(root.Descendants(u+"ProductKey").Count()!=(selected?1:0)+(activation!=null?1:0))
            throw new InvalidDataException("A quantidade de chaves diverge da sessão.");
        foreach(var text in root.DescendantNodes().OfType<XText>().ToArray())
        {
            if(text.Ancestors().Any(x=>x.Name.LocalName=="Password"||x.Name.Namespace==s&&
                ((string?)x.Attribute("path"))?.EndsWith("Wifi.xml",StringComparison.OrdinalIgnoreCase)==true))continue;
            // UserOnceModifier embeds reg.exe arguments using a backslash and doubled quotes.
            const string nestedQuote="\\\"\"";
            text.Value=text.Value.Replace($"-ExecutionPolicy {nestedQuote}Unrestricted{nestedQuote} ","")
                .Replace("-ExecutionPolicy \"Unrestricted\" ","")
                .Replace("-ExecutionPolicy \\\"Unrestricted\\\" ","");
            if(text.Value.Contains("-ExecutionPolicy",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("O comando exige mudança de política. Exportação bloqueada.");
        }
        if(root.Descendants().Any(x=>x.Name.LocalName=="DiskConfiguration"||
            x.Name.LocalName=="AutoLogon"&&!(once&&x==logon)||
            x.Name.LocalName=="ProductKey"&&!(selected&&x.Parent?.Name==u+"UserData"||
                activation!=null&&x.Parent?.Attribute("name")?.Value=="Microsoft-Windows-Shell-Setup"&&
                x.Parent.Parent?.Attribute("pass")?.Value=="specialize"&&x.Value==activation.Value)||
            x.Name.LocalName=="Password" && !(configuration.AccountSettings is S.UnattendedAccountSettings &&
                (x.Parent?.Name==u+"LocalAccount"||once&&x.Parent==logon))))
            throw new InvalidDataException("O perfil contém opções não autorizadas.");
        return root;
    }
}
