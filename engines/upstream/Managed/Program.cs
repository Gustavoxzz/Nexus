// Probe the built library independently of WPF. Generated commands are data only.
using System.Collections.Immutable;
using System.Drawing;
using System.Xml;
using Schneegans.Unattend;

var generator = new UnattendGenerator();
var assembly = typeof(UnattendGenerator).Assembly;
int total = 0, failed = 0;
void Check(string name, Func<bool> test)
{
    total++;
    try
    {
        if (!test()) throw new InvalidDataException();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception e)
    {
        // Upstream exception messages may include user data. Never dump XML.
        failed++;
        Console.Error.WriteLine($"FAIL {name} {e.GetBaseException().GetType().Name}");
    }
}
bool Reject(Action test)
{
    try { test(); return false; }
    catch (ConfigurationException) { return true; }
}
byte[] Emit(Configuration input)
{
    // GenerateXml also runs the upstream schema check after processing the modifiers.
    var bytes = UnattendGenerator.Serialize(generator.GenerateXml(input));
    using var reader = XmlReader.Create(new MemoryStream(bytes),
        new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
    if (reader.MoveToContent() != XmlNodeType.Element || reader.LocalName != "unattend"
        || reader.NamespaceURI != "urn:schemas-microsoft-com:unattend") throw new InvalidDataException();
    while (reader.Read()) { }
    return bytes;
}
var project = System.Xml.Linq.XDocument.Load("vendor/Schneegans/UnattendGenerator.csproj");
var files = project.Descendants("EmbeddedResource")
    .Select(x => Path.Combine("vendor/Schneegans", x.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar))).ToArray();
Check("resource count", () => files.Length == 35 && assembly.GetManifestResourceNames().Length == files.Length);
foreach (var path in files)
{
    var name = Path.GetFileName(path);
    Check($"embedded {name}", () => {
        using var stream = assembly.GetManifestResourceStream("Schneegans.Unattend.resource." + name)!;
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray().SequenceEqual(File.ReadAllBytes(path));
    });
}
var modifiers = assembly.GetTypes().Where(t => t.BaseType?.FullName == "Schneegans.Unattend.Modifier").ToArray();
Check("28 modifiers", () => modifiers.Length == 28);
var catalogs = typeof(UnattendGenerator).GetProperties().Where(p => p.PropertyType.IsGenericType
    && p.PropertyType.GetGenericTypeDefinition() == typeof(IImmutableDictionary<,>)).ToArray();
Check("10 catalogs", () => catalogs.Length == 10);
foreach (var p in catalogs)
{
    var count = ((System.Collections.IEnumerable)p.GetValue(generator)!).Cast<object>().Count();
    Check($"catalog {p.Name} entries={count}", () => count > 0);
}

var language = new UnattendedLanguageSettings(generator.ImageLanguages["en-US"],
    new LocaleAndKeyboard(generator.UserLocales["en-US"], generator.KeyboardIdentifiers["00000409"]),
    null, null, generator.GeoLocations["244"]);
Check("original Example.Main exact XML bytes", () => {
    var old = Environment.GetEnvironmentVariable("TEMP");
    var dir = Directory.CreateTempSubdirectory("nexus-example-");
    // The unmodified example appends a literal backslash. On a non-Windows
    // build host this is a filename character. Keep the file inside the private directory.
    var windows = OperatingSystem.IsWindows();
    var temp = windows ? dir.FullName : Path.Combine(dir.FullName, "example");
    var path = Path.Combine(dir.FullName, windows ? "autounattend.xml" : @"example\autounattend.xml");
    try
    {
        Environment.SetEnvironmentVariable("TEMP", temp);
        if (Environment.ExpandEnvironmentVariables(@"%TEMP%\autounattend.xml") != path) throw new IOException();
        assembly.GetType("Schneegans.Unattend.Example", true)!.GetMethod("Main")!.Invoke(null, [Array.Empty<string>()]);
        var expected = Emit(Configuration.Default with {
            LanguageSettings = language,
            Bloatwares = [generator.Bloatwares["RemoveTeams"], generator.Bloatwares["RemoveOutlook"]]
        });
        return expected.SequenceEqual(File.ReadAllBytes(path));
    }
    finally
    {
        Environment.SetEnvironmentVariable("TEMP", old);
        File.Delete(path);
        dir.Delete();
    }
});

var basis = Configuration.Default with {
    PESettings = new DefaultPESettings(new InteractiveEditionSettings(), false, false),
    ExpressSettings = ExpressSettingsMode.Interactive,
    KeepSensitiveFiles = true
};
var baseline = Emit(basis);
var key = new LockKeySetting(LockKeyInitial.On, LockKeyBehavior.Toggle);
var shell = new ComponentAndPass("Microsoft-Windows-Shell-Setup", Pass.specialize);
var variants = basis with {
    LanguageSettings = language,
    AccountSettings = new InteractiveLocalAccountSettings(),
    LockoutSettings = new CustomLockoutSettings(10, 15, 10),
    PasswordExpirationSettings = new CustomPasswordExpirationSettings(30),
    ProcessAuditSettings = new EnabledProcessAuditSettings(false),
    ComputerNameSettings = new CustomComputerNameSettings("NEXUS-CI"),
    TimeZoneSettings = generator.CreateExplicitTimeZoneSettings("UTC"),
    WifiSettings = new SkipWifiSettings(),
    AppLockerSettings = new ConfigureAppLockerSettings("<AppLockerPolicy Version=\"1\"/>"),
    ProcessorArchitectures = [ProcessorArchitecture.amd64, ProcessorArchitecture.arm64],
    Components = basis.Components.Add(shell, "<RegisteredOrganization>Lab</RegisteredOrganization>"),
    Bloatwares = [generator.Bloatwares["RemoveTeams"]],
    ExpressSettings = ExpressSettingsMode.DisableAll,
    ScriptSettings = new ScriptSettings([new Script("rem offline", ScriptPhase.System, ScriptType.Cmd)], false),
    LockKeySettings = new ConfigureLockKeySettings(key, key, key),
    WallpaperSettings = new SolidWallpaperSettings(Color.Black),
    LockScreenSettings = new ScriptLockScreenSettings("# test"),
    ColorSettings = new CustomColorSettings(ColorTheme.Dark, ColorTheme.Light, true, false, false, Color.DarkBlue),
    PESettings = new DefaultPESettings(new FirmwareEditionSettings(), false, false),
    ActivationKey = new ProductKey(string.Join("-", Enumerable.Repeat(new string('A', 5), 5))),
    HideFiles = HideModes.HiddenSystem,
    TaskbarSearch = TaskbarSearchMode.Icon,
    StartPinsSettings = new EmptyStartPinsSettings(),
    StartTilesSettings = new EmptyStartTilesSettings(),
    TaskbarIcons = new EmptyTaskbarIcons(),
    Effects = new BestPerformanceEffects(),
    DesktopIcons = new CustomDesktopIconSettings(generator.DesktopIcons.Values.ToDictionary(x => x, _ => true)),
    StickyKeysSettings = new DisabledStickyKeysSettings(),
    StartFolderSettings = new CustomStartFolderSettings(generator.StartFolders.Values.ToDictionary(x => x, _ => true))
};
Check("deterministic baseline", () => Emit(basis).SequenceEqual(baseline));
foreach (var parameter in typeof(Configuration).GetConstructors().Single().GetParameters())
{
    var p = typeof(Configuration).GetProperty(parameter.Name!)!;
    Check($"option {p.Name}", () => {
        var before = p.Name == nameof(Configuration.HidePowerShellWindows) ? basis with {EnableLongPaths = true} : basis;
        var change = before with { };
        p.SetValue(change, p.PropertyType == typeof(bool) ? !(bool)p.GetValue(before)! : p.GetValue(variants));
        return !Emit(before).SequenceEqual(Emit(change));
    });
}
foreach (var (id, item) in generator.Bloatwares)
    Check($"catalog option {id}", () => !Emit(basis with { Bloatwares = [item] }).SequenceEqual(baseline));
foreach (var layout in Enum.GetValues<PartitionLayout>())
    Check($"WinPE {layout}", () => {
        var pe = new GeneratePESettings(new UnattendedPartitionSettings(new GeneratedTargetDiskSettings(), layout,
            RecoveryMode.Partition), new EditionInstallFromSettings(generator.WindowsEditions["pro"]),
            new AutomaticPagingFileSettings(), false, false, true, true, false, false);
        return !Emit(basis with { LanguageSettings = language, PESettings = pe }).SequenceEqual(Emit(basis with { LanguageSettings = language }));
    });
Check("reject invalid name", () => Reject(() => new CustomComputerNameSettings("not valid!")));
Check("reject invalid key", () => Reject(() => new ProductKey("invalid")));
Check("reject invalid WLAN", () => Reject(() => new XmlWifiSettings("<invalid/>")));
Check("reject invalid AppLocker", () => Reject(() => Emit(basis with {AppLockerSettings = new ConfigureAppLockerSettings("<bad/>")})));
Check("reject nested component", () => Reject(() => Emit(basis with {Components = basis.Components.Add(shell, "<component/>")})));
var admin = new Account("LabAdmin", "Lab", "", Constants.AdministratorsGroup);
var user = new Account("LabUser", "Lab", "", Constants.UsersGroup);
foreach (var login in new IAutoLogonSettings[] {new NoneAutoLogonSettings(), new OwnAutoLogonSettings(), new BuiltinAutoLogonSettings("")})
    Check($"local accounts {login.GetType().Name}", () =>
        !Emit(basis with {AccountSettings = new UnattendedAccountSettings([admin, user], login, true)}).SequenceEqual(baseline));
Check("reject duplicate accounts", () => Reject(() => new UnattendedAccountSettings([admin, admin], new NoneAutoLogonSettings(), true)));
Check("reject missing admin", () => Reject(() => new UnattendedAccountSettings([user], new NoneAutoLogonSettings(), true)));
Check("reject invalid disk range", () => Reject(() => new GeneratedTargetDiskSettings(80, 40)));
Check("reject invalid lockout", () => Reject(() => new CustomLockoutSettings(10, 5, 10)));
bool RejectPins(string json) => Reject(() => Emit(basis with { StartPinsSettings = new CustomStartPinsSettings(json) }));
Check("reject invalid JSON token", () => RejectPins("{]"));
if (!RejectPins("{"))
    Console.WriteLine("LIMIT upstream accepts truncated StartPins JSON. Validate before exposing to users.");
Check("IME and secondary keyboard", () => {
    var ime = generator.KeyboardIdentifiers.Values.First(x => x.Type == InputType.IME);
    var c = basis with { LanguageSettings = language with {
        LocaleAndKeyboard2 = new LocaleAndKeyboard(generator.UserLocales["ja-JP"], ime),
        LocaleAndKeyboard3 = new LocaleAndKeyboard(generator.UserLocales["pt-BR"],generator.KeyboardIdentifiers["00010416"]) } };
    return System.Text.Encoding.UTF8.GetString(Emit(c)).Contains(ime.Id);
});
Check("WLAN XML roundtrip", () => {
    var wifi = new ParameterizedWifiSettings("Lab", "", false, WifiAuthentications.Open, false);
    var xml = new XmlWifiSettings(wifi.ProfileXml.OuterXml);
    return xml.Ssid == wifi.Ssid && !Emit(basis with {WifiSettings = xml}).SequenceEqual(baseline)
        && !Emit(basis with {WifiSettings = wifi}).SequenceEqual(baseline);
});
foreach (var edition in generator.WindowsEditions.Values)
    Check($"edition {edition.Id}", () => !Emit(basis with { PESettings =
        new DefaultPESettings(new UnattendedEditionSettings(edition), false, false) }).SequenceEqual(baseline));
foreach (var phase in Enum.GetValues<ScriptPhase>())
foreach (var type in Enum.GetValues<ScriptType>())
{
    if (phase == ScriptPhase.DefaultUser && type == ScriptType.Vbs)
        Check("reject incompatible script", () => Reject(() => new Script("' sample", phase, type)));
    else
        Check($"script {phase} {type}", () => !Emit(basis with {
            ScriptSettings = new ScriptSettings([new Script(type switch {
                ScriptType.Cmd => "rem fixture", ScriptType.Vbs => "' fixture",
                ScriptType.Reg => "Windows Registry Editor Version 5.00\r\n\r\n; fixture", _ => "# fixture"
            }, phase, type)], false)
        }).SequenceEqual(baseline));
}
foreach (var pass in Enum.GetValues<Pass>())
    Check($"component pass {pass}", () => {
        var component = generator.Components.Values.First(c => c.Passes.Contains(pass));
        var bytes = Emit(basis with {Components = basis.Components.Add(new ComponentAndPass(component.Id, pass),
            "<Probe>CI-PASS</Probe>")});
        var doc = new XmlDocument {XmlResolver = null};
        doc.Load(new MemoryStream(bytes));
        return doc.SelectSingleNode($"//*[@pass='{pass}']//*[local-name()='Probe']")?.InnerText == "CI-PASS";
    });
// Remaining concrete option types. These values are used only for in-memory serialization.
void Variant(string id, Configuration config) => Check($"variant {id}", () => !Emit(config).SequenceEqual(baseline));
Variant("ScriptComputerNameSettings", basis with {ComputerNameSettings = new ScriptComputerNameSettings("'NEXUS-CI'")});
Variant("PromptComputerNameSettings", basis with {ComputerNameSettings = new PromptComputerNameSettings()});
Variant("DisableLockoutSettings", basis with {LockoutSettings = new DisableLockoutSettings()});
Variant("UnlimitedPasswordExpirationSettings", basis with {PasswordExpirationSettings = new UnlimitedPasswordExpirationSettings()});
Variant("CustomStickyKeysSettings", basis with {StickyKeysSettings = new CustomStickyKeysSettings(new HashSet<StickyKeys> {StickyKeys.HotKeyActive})});
Variant("ScriptWallpaperSettings", basis with {WallpaperSettings = new ScriptWallpaperSettings("# offline")});
Variant("CustomStartPinsSettings", basis with {StartPinsSettings = new CustomStartPinsSettings("{\"pinnedList\":[]}")});
Variant("CustomStartTilesSettings", basis with {StartTilesSettings = new CustomStartTilesSettings("<LayoutModificationTemplate/>")});
Variant("CustomTaskbarIcons", basis with {TaskbarIcons = new CustomTaskbarIcons("<LayoutModificationTemplate/>")});
Variant("BestAppearanceEffects", basis with {Effects = new BestAppearanceEffects()});
Variant("CustomEffects", basis with {Effects = new CustomEffects(Enum.GetValues<Effect>().ToImmutableDictionary(x => x, _ => false))});
Variant("CustomEditionSettings", basis with {PESettings = new DefaultPESettings(new CustomEditionSettings(variants.ActivationKey!), false, false)});
Variant("ScriptPESetttings", basis with {PESettings = new ScriptPESetttings("rem fixture")});
var generated = new GeneratePESettings(new InteractivePartitionSettings(), new InteractiveInstallFromSettings(),
    new AutomaticPagingFileSettings(), false, false, true, true, false, false);
Variant("InteractivePartitionSettings", basis with {PESettings = generated});
Variant("IndexInstallFromSettings", basis with {PESettings = generated with {InstallFromSettings = new IndexInstallFromSettings(1)}});
Variant("NameInstallFromSettings", basis with {PESettings = generated with {InstallFromSettings = new NameInstallFromSettings("Windows 11 Pro")}});
Variant("CustomPagingFileSettings", basis with {PESettings = generated with {PagingFileSettings = new CustomPagingFileSettings(1024, 2048)}});
Variant("NoPagingFileSettings", basis with {PESettings = generated with {PagingFileSettings = new NoPagingFileSettings()}});
Variant("CustomPartitionSettings", basis with {PESettings = generated with {PartitionSettings = new CustomPartitionSettings(Constants.SampleDiskpartScript)}});
foreach (var target in new ITargetDiskSettings[] { new InteractiveTargetDiskSettings(), new FixedTargetDiskSettings(1),
    new ScriptTargetDiskSettings(Constants.SampleTargetDiskScript) })
    Variant(target.GetType().Name, basis with {PESettings = generated with {PartitionSettings =
        new UnattendedPartitionSettings(target, PartitionLayout.GPT, RecoveryMode.None)}});
Check("reject PE component conflict", () => Reject(() => Emit(basis with {PESettings = generated,
    Components = basis.Components.Add(new ComponentAndPass("Microsoft-Windows-Setup", Pass.windowsPE), "<Probe/>")})));
Console.WriteLine($"Schneegans direct checks={total} passed={total-failed} failed={failed}");
return failed == 0 ? 0 : 1;
