using System.Management;
using System.Runtime.Versioning;
using Nexus.Core;

namespace Nexus.Platform;
public sealed class HardwareDetails : IHardwareDetailsProvider, IAdditionalSensorProvider
{
    private readonly Dictionary<string, (ulong Idle, ulong Total)> _previousCores = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _sensorGate = new(1, 1);
    public Task<HardwareInventory> ReadAsync(CancellationToken ct) => Task.Run(() => Read(ct), ct);
    private static HardwareInventory Read(CancellationToken ct)
    {
        var facts = new List<HardwareFact>();
        var volumes = new List<VolumeCapacity>();
        facts.Add(new("Sistema", "Tempo ligado (aproximado)", TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(@"d\.hh\:mm"), "Environment.TickCount64", "Disponível"));
        if (OperatingSystem.IsWindows()) ReadWindows(facts, ct);
        else if (OperatingSystem.IsLinux()) ReadLinux(facts, ct);
        else facts.Add(new("Sistema", "Inventário", null, "SO", "Não suportado"));
        try
        {
            foreach (var network in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Take(64))
            {
                ct.ThrowIfCancellationRequested();
                facts.Add(new("Rede", network.Name, $"{network.NetworkInterfaceType} · {network.OperationalStatus}", "NetworkInterface", "Disponível"));
            }
        }
        catch (System.Net.NetworkInformation.NetworkInformationException) { facts.Add(new("Rede", "Interfaces", null, "NetworkInterface", "Falha de leitura")); }
        catch (UnauthorizedAccessException) { facts.Add(new("Rede", "Interfaces", null, "NetworkInterface", "Sem permissão")); }
        catch (PlatformNotSupportedException) { facts.Add(new("Rede", "Interfaces", null, "NetworkInterface", "Não suportado")); }
        try
        {
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed).Take(64))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    if (!drive.IsReady) { facts.Add(new("Volumes", drive.Name, null, "DriveInfo", "Indisponível")); volumes.Add(new(drive.Name, null, null, "Indisponível")); continue; }
                    var total = drive.TotalSize; var available = drive.AvailableFreeSpace;
                    if (total <= 0 || available < 0 || available > total) { facts.Add(new("Volumes", drive.Name, null, "DriveInfo", "Leitura inválida")); volumes.Add(new(drive.Name, null, null, "Leitura inválida")); continue; }
                    facts.Add(new("Volumes", drive.Name, $"{drive.DriveFormat} · {available / 1073741824.0:F1} GiB livres / {total / 1073741824.0:F1} GiB", "DriveInfo", "Disponível"));
                    volumes.Add(new(drive.Name, total, available, "Disponível"));
                }
                catch (IOException) { facts.Add(new("Volumes", drive.Name, null, "DriveInfo", "Falha de leitura")); volumes.Add(new(drive.Name, null, null, "Falha de leitura")); }
                catch (UnauthorizedAccessException) { facts.Add(new("Volumes", drive.Name, null, "DriveInfo", "Sem permissão")); volumes.Add(new(drive.Name, null, null, "Sem permissão")); }
            }
        }
        catch (IOException) { facts.Add(new("Volumes", "Volumes locais", null, "DriveInfo", "Falha de leitura")); }
        catch (UnauthorizedAccessException) { facts.Add(new("Volumes", "Volumes locais", null, "DriveInfo", "Sem permissão")); }
        return new(facts, DateTimeOffset.UtcNow, volumes);
    }
    [SupportedOSPlatform("windows")]
    private static void ReadWindows(List<HardwareFact> facts, CancellationToken ct)
    {
        Query(facts, ct, "Sistema", "Win32_OperatingSystem", ["Caption", "Version", "BuildNumber", "OSArchitecture"]);
        Query(facts, ct, "Computador", "Win32_ComputerSystem", ["Manufacturer", "Model"]);
        Query(facts, ct, "CPU", "Win32_Processor", ["Name", "Manufacturer", "NumberOfCores", "NumberOfLogicalProcessors", "MaxClockSpeed", "L2CacheSize", "L3CacheSize"]);
        Query(facts, ct, "GPU", "Win32_VideoController", ["Name", "AdapterRAM", "DriverVersion", "PNPDeviceID", "ConfigManagerErrorCode"]);
        Query(facts, ct, "Placa-mãe", "Win32_BaseBoard", ["Manufacturer", "Product"]);
        Query(facts, ct, "BIOS", "Win32_BIOS", ["Manufacturer", "SMBIOSBIOSVersion"]);
        Query(facts, ct, "Memória", "Win32_PhysicalMemory", ["Manufacturer", "PartNumber", "Capacity", "Speed", "ConfiguredClockSpeed", "FormFactor", "SMBIOSMemoryType"]);
        Query(facts, ct, "Discos físicos", "Win32_DiskDrive", ["Model", "InterfaceType", "Size"]);
        Query(facts, ct, "USB", "Win32_USBController", ["Name", "Manufacturer"]);
        AppendReferenceInventory(facts, ct);
        AppendReferenceGpuSpecifications(facts);
        AppendReferenceDiskHealth(facts, ct);

    }
    [SupportedOSPlatform("windows")]
    private static void AppendReferenceDiskHealth(List<HardwareFact> facts, CancellationToken ct)
    {
        var cards = ResetExplode.DiskHealth.Read();
        if (cards.Count == 0) facts.Add(new("Discos físicos", "Saúde S.M.A.R.T.", null, "ResetExplode · WMI Storage/S.M.A.R.T.", "Indisponível"));
        foreach (var card in cards.Take(32))
        {
            ct.ThrowIfCancellationRequested();
            string name = card.Title + " · Saúde";
            facts.Add(new("Discos físicos", name, card.VerdictText + " · " + card.Reasons, "ResetExplode · WMI Storage/S.M.A.R.T.", card.Verdict == ResetExplode.DiskVerdict.Unknown ? "Desconhecido" : "Disponível"));
            foreach (var metric in card.Metrics.Take(32)) facts.Add(new("Discos físicos", card.Title + " · " + metric.Key, metric.Value, "ResetExplode · WMI Storage/S.M.A.R.T.", "Disponível"));
        }
    }
    [SupportedOSPlatform("windows")]
    private static void AppendReferenceInventory(List<HardwareFact> facts, CancellationToken ct)
    {
        foreach (var root in ResetExplode.SystemInfoCollector.Collect())
        {
            ct.ThrowIfCancellationRequested();
            string category = root.Header switch { "Sistema operacional" => "Sistema", "Placa-mãe e BIOS" => "Placa-mãe", "Processador" => "CPU", "Memória RAM" => "Memória", "Placa de vídeo" => "GPU", "Armazenamento" => "Discos físicos", _ => root.Header };
            AppendReferenceNode(facts, category, "", root, ct);
        }
    }
    private static void AppendReferenceNode(List<HardwareFact> facts, string category, string prefix, ResetExplode.InfoNode node, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        string path = string.IsNullOrEmpty(prefix) ? node.Header : prefix + " / " + node.Header;
        if (!string.IsNullOrWhiteSpace(node.Value))
        {
            bool unavailable = node.Value == "—" || node.Value.StartsWith("Indisponível", StringComparison.Ordinal);
            facts.Add(new(category, path, unavailable ? null : node.Value, "ResetExplode · WMI", unavailable ? "Indisponível" : "Disponível"));
        }
        foreach (var child in node.Children) AppendReferenceNode(facts, category, path, child, ct);
    }
    public static void AppendReferenceGpuSpecifications(List<HardwareFact> facts)
    {
        // A tabela é referência por PCI ID: não representa leitura nem garante uma variante específica.
        foreach (var id in facts.Where(f => f.Category == "GPU" && f.Name.EndsWith(" · PNPDeviceID", StringComparison.Ordinal) && f.Value is not null).ToArray())
        {
            var match = System.Text.RegularExpressions.Regex.Match(id.Value!, @"VEN_([0-9A-F]{4})&DEV_([0-9A-F]{4})", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!match.Success) continue;
            var prefix = id.Name[..id.Name.IndexOf(" · ", StringComparison.Ordinal)];
            var name = facts.FirstOrDefault(f => f.Category == "GPU" && f.Name == prefix + " · Name")?.Value ?? "";
            var spec = ResetExplode.GpuSpecDb.Find(match.Groups[1].Value, match.Groups[2].Value, name);
            if (spec is null) { facts.Add(new("GPU", prefix + " · Especificações de referência", null, "ResetExplode · catálogo GPU", "Indisponível")); continue; }
            void Add(string label, string value) => facts.Add(new("GPU", prefix + " · " + label + " (referência)", value, "ResetExplode · catálogo GPU", "Disponível"));
            Add("Chip", spec.Chip); Add("Arquitetura", spec.Arch); Add("Processo", spec.Process); Add("Shaders", spec.Shaders.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Add("Tipo de memória", spec.MemType); Add("Clock base nominal", spec.BaseMHz + " MHz"); Add("Clock boost nominal", spec.BoostMHz + " MHz");
        }
    }
    [SupportedOSPlatform("windows")]
    private static void Query(List<HardwareFact> facts, CancellationToken ct, string category, string table, string[] columns)
    {
        string source = "WMI " + table;
        try
        {
            using var searcher = new ManagementObjectSearcher(new ManagementScope(@"\\.\root\cimv2"), new ObjectQuery($"SELECT {string.Join(",", columns)} FROM {table}"), new System.Management.EnumerationOptions { Timeout = TimeSpan.FromSeconds(4), ReturnImmediately = true });
            using var results = searcher.Get(); int count = 0;
            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    ct.ThrowIfCancellationRequested(); if (++count > 32) break;
                    foreach (var column in columns)
                    {
                        var value = Convert.ToString(item[column], System.Globalization.CultureInfo.InvariantCulture);
                        string label = column == "AdapterRAM" ? "AdapterRAM · bytes (WMI uint32, pode ser truncado)" : column;
                        facts.Add(new(category, $"{count} · {label}", string.IsNullOrWhiteSpace(value) ? null : value.Trim(), source, string.IsNullOrWhiteSpace(value) ? "Desconhecido" : "Disponível"));
                    }
                }
            }
            if (count == 0) facts.Add(new(category, "Inventário", null, source, "Indisponível"));
        }
        catch (UnauthorizedAccessException) { facts.Add(new(category, "Inventário", null, source, "Sem permissão")); }
        catch (ManagementException) { facts.Add(new(category, "Inventário", null, source, "Falha de leitura")); }
        catch (System.Runtime.InteropServices.COMException) { facts.Add(new(category, "Inventário", null, source, "Falha de leitura")); }
    }
    private static void ReadLinux(List<HardwareFact> facts, CancellationToken ct)
    {
        foreach (var (category, name, path) in new[] {
            ("Computador", "Fabricante", "/sys/class/dmi/id/sys_vendor"), ("Computador", "Modelo", "/sys/class/dmi/id/product_name"),
            ("Placa-mãe", "Fabricante", "/sys/class/dmi/id/board_vendor"), ("Placa-mãe", "Modelo", "/sys/class/dmi/id/board_name"),
            ("BIOS", "Fabricante", "/sys/class/dmi/id/bios_vendor"), ("BIOS", "Versão", "/sys/class/dmi/id/bios_version") })
        {
            ct.ThrowIfCancellationRequested(); facts.Add(ReadFact(category, name, path));
        }
        try
        {
            var lines = File.ReadAllLines("/proc/cpuinfo");
            foreach (var (key, label) in new[] { ("model name", "Modelo"), ("vendor_id", "Fabricante"), ("cpu cores", "Núcleos por pacote relatados"), ("cache size", "Cache relatado") })
            {
                var line = lines.FirstOrDefault(row => row.StartsWith(key, StringComparison.Ordinal));
                var value = line?.Split(':', 2).Last().Trim();
                facts.Add(new("CPU", label, string.IsNullOrEmpty(value) ? null : value, "/proc/cpuinfo", string.IsNullOrEmpty(value) ? "Indisponível" : "Disponível"));
            }
        }
        catch (IOException) { facts.Add(new("CPU", "Modelo", null, "/proc/cpuinfo", "Falha de leitura")); }
        catch (UnauthorizedAccessException) { facts.Add(new("CPU", "Modelo", null, "/proc/cpuinfo", "Sem permissão")); }
        try
        {
            var cards = Directory.EnumerateDirectories("/sys/class/drm", "card*").Where(d => int.TryParse(Path.GetFileName(d).AsSpan(4), out _)).Take(16).ToArray();
            foreach (var card in cards)
            {
                ct.ThrowIfCancellationRequested(); string label = Path.GetFileName(card);
                facts.Add(ReadFact("GPU", label + " · PCI vendor", Path.Combine(card, "device", "vendor")));
                facts.Add(ReadFact("GPU", label + " · PCI device", Path.Combine(card, "device", "device")));
            }
            if (cards.Length == 0) facts.Add(new("GPU", "Adaptadores", null, "/sys/class/drm", "Indisponível"));
        }
        catch (IOException) { facts.Add(new("GPU", "Adaptadores", null, "/sys/class/drm", "Falha de leitura")); }
        catch (UnauthorizedAccessException) { facts.Add(new("GPU", "Adaptadores", null, "/sys/class/drm", "Sem permissão")); }
        try
        {
            var usb = Directory.EnumerateDirectories("/sys/bus/usb/devices").Where(d => File.Exists(Path.Combine(d, "idVendor"))).Take(64).ToArray();
            foreach (var device in usb)
            {
                ct.ThrowIfCancellationRequested(); var label = Path.GetFileName(device);
                foreach (var (file, name) in new[] { ("idVendor", "fabricante ID"), ("idProduct", "produto ID"), ("product", "produto") })
                    facts.Add(ReadFact("USB", label + " · " + name, Path.Combine(device, file)));
            }
            if (usb.Length == 0) facts.Add(new("USB", "Dispositivos", null, "/sys/bus/usb/devices", "Indisponível"));
        }
        catch (IOException) { facts.Add(new("USB", "Dispositivos", null, "/sys/bus/usb/devices", "Falha de leitura")); }
        catch (UnauthorizedAccessException) { facts.Add(new("USB", "Dispositivos", null, "/sys/bus/usb/devices", "Sem permissão")); }
        facts.Add(new("Memória", "Módulos individuais", null, "sysfs", "Não suportado"));
        try
        {
            var disks = Directory.EnumerateDirectories("/sys/block").Where(d => Directory.Exists(Path.Combine(d, "device"))).Take(64).ToArray();
            foreach (var disk in disks)
            {
                ct.ThrowIfCancellationRequested(); var name = Path.GetFileName(disk);
                facts.Add(ReadFact("Discos físicos", name + " · modelo", Path.Combine(disk, "device", "model")));
                var sectors = ReadFact("Discos físicos", name + " · setores de 512 bytes", Path.Combine(disk, "size"));
                facts.Add(sectors);
            }
            if (disks.Length == 0) facts.Add(new("Discos físicos", "Dispositivos", null, "/sys/block", "Indisponível"));
        }
        catch (IOException) { facts.Add(new("Discos físicos", "Dispositivos", null, "/sys/block", "Falha de leitura")); }
        catch (UnauthorizedAccessException) { facts.Add(new("Discos físicos", "Dispositivos", null, "/sys/block", "Sem permissão")); }
    }
    private static HardwareFact ReadFact(string category, string name, string path)
    {
        try { var value = File.ReadAllText(path).Trim(); return new(category, name, value.Length == 0 ? null : value, path, value.Length == 0 ? "Indisponível" : "Disponível"); }
        catch (FileNotFoundException) { return new(category, name, null, path, "Indisponível"); }
        catch (DirectoryNotFoundException) { return new(category, name, null, path, "Indisponível"); }
        catch (UnauthorizedAccessException) { return new(category, name, null, path, "Sem permissão"); }
        catch (IOException) { return new(category, name, null, path, "Falha de leitura"); }
    }
    public async Task<IReadOnlyList<SensorSample>> ReadSensorsAsync(CancellationToken ct)
    {
        await _sensorGate.WaitAsync(ct);
        try { return await Task.Run<IReadOnlyList<SensorSample>>(() => ReadSensors(ct), ct); }
        finally { _sensorGate.Release(); }
    }
    public static (double? Value, string Status) ParseTemperature(string? input, string inputStatus, string? fault, string? faultStatus)
    {
        if (faultStatus is not null && faultStatus != "Disponível") return (null, faultStatus);
        if (fault is not null && fault != "0") return (null, fault == "1" ? "Falha do sensor" : "Leitura inválida");
        if (inputStatus != "Disponível") return (null, inputStatus);
        return long.TryParse(input, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var milli) && milli >= -100000 && milli <= 250000
            ? (milli / 1000d, "Disponível") : (null, "Leitura inválida");
    }
    public static (double? Value, string Status) ParseGpuMetric(string? input, string inputStatus, bool percent)
    {
        if (inputStatus != "Disponível") return (null, inputStatus);
        if (!ulong.TryParse(input, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var raw) || (percent && raw > 100)) return (null, "Leitura inválida");
        return (percent ? raw : raw / 1048576d, "Disponível");
    }
    private IReadOnlyList<SensorSample> ReadSensors(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow; var result = new List<SensorSample>();
        if (!OperatingSystem.IsLinux()) return [new("Temperaturas", null, "°C", "SO", "Não suportado nesta versão", now)];
        const string root = "/sys/class/hwmon";
        try
        {
            foreach (var dir in Directory.EnumerateDirectories(root).Take(32))
            {
                ct.ThrowIfCancellationRequested();
                if (result.Count >= 64) break;
                foreach (var path in Directory.EnumerateFiles(dir, "temp*_input").Take(32))
                {
                    ct.ThrowIfCancellationRequested();
                    if (result.Count >= 64) break;
                    var id = Path.GetFileNameWithoutExtension(path).Replace("_input", "", StringComparison.Ordinal);
                    var nameFact = ReadFact("", "", Path.Combine(dir, "name"));
                    var labelFact = ReadFact("", "", Path.Combine(dir, id + "_label"));
                    var input = ReadFact("", "", path);
                    string faultPath = Path.Combine(dir, id + "_fault");
                    var fault = ReadFact("", "", faultPath);
                    var (value, status) = ParseTemperature(input.Value, input.Status, fault.Status == "Indisponível" ? null : fault.Value, fault.Status == "Indisponível" ? null : fault.Status);
                    result.Add(new($"{nameFact.Value ?? Path.GetFileName(dir)} · {labelFact.Value ?? id}", value, "°C", "Linux hwmon · " + Path.GetFileName(dir), status, now));
                }
            }
        }
        catch (DirectoryNotFoundException) { result.Add(new("Temperaturas", null, "°C", "Linux hwmon", "Indisponível", now)); }
        catch (UnauthorizedAccessException) { result.Add(new("Temperaturas", null, "°C", "Linux hwmon", "Sem permissão", now)); }
        catch (IOException) { result.Add(new("Temperaturas", null, "°C", "Linux hwmon", "Falha de leitura", now)); }
        if (result.Count == 0) result.Add(new("Temperaturas", null, "°C", "Linux hwmon", "Indisponível", now));
        else if (result.Count >= 64) result.Add(new("Temperaturas: limite de 64 por ciclo", null, "°C", "Linux hwmon", "Limitado", now));
        try
        {
            foreach (var zone in Directory.EnumerateDirectories("/sys/class/thermal", "thermal_zone*").Take(32))
            {
                ct.ThrowIfCancellationRequested();
                var kind = ReadFact("", "", Path.Combine(zone, "type"));
                var input = ReadFact("", "", Path.Combine(zone, "temp"));
                var (value, status) = ParseTemperature(input.Value, input.Status, null, null);
                result.Add(new($"{Path.GetFileName(zone)} · {kind.Value ?? "zona térmica"}", value, "°C", "Linux thermal sysfs", status, now));
            }
        }
        catch (DirectoryNotFoundException) { result.Add(new("Zonas térmicas", null, "°C", "Linux thermal sysfs", "Indisponível", now)); }
        catch (IOException) { result.Add(new("Zonas térmicas", null, "°C", "Linux thermal sysfs", "Falha de leitura", now)); }
        catch (UnauthorizedAccessException) { result.Add(new("Zonas térmicas", null, "°C", "Linux thermal sysfs", "Sem permissão", now)); }
        try
        {
            int count = 0;
            foreach (var line in File.ReadLines("/proc/stat"))
            {
                ct.ThrowIfCancellationRequested();
                var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length < 5 || !fields[0].StartsWith("cpu", StringComparison.Ordinal) || !int.TryParse(fields[0].AsSpan(3), out int core)) continue;
                if (++count > 256) break;
                var current = SystemInventory.ParseCpu("cpu " + string.Join(' ', fields.Skip(1)));
                if (current is not { } counters) { result.Add(new($"CPU {core}", null, "%", "Linux /proc/stat", "Leitura inválida", now)); continue; }
                double? value = _previousCores.TryGetValue(fields[0], out var previous) ? SystemInventory.CalculateCpuPercent(previous, counters) : null;
                string status = value.HasValue ? "Disponível" : _previousCores.ContainsKey(fields[0]) ? "Leitura inválida" : "Aguardando segunda amostra";
                _previousCores[fields[0]] = counters;
                result.Add(new($"CPU {core}", value, "%", "Linux /proc/stat", status, now));
            }
            if (count == 0) result.Add(new("CPU por núcleo", null, "%", "Linux /proc/stat", "Indisponível", now));
        }
        catch (IOException) { result.Add(new("CPU por núcleo", null, "%", "Linux /proc/stat", "Falha de leitura", now)); }
        catch (UnauthorizedAccessException) { result.Add(new("CPU por núcleo", null, "%", "Linux /proc/stat", "Sem permissão", now)); }
        try
        {
            var cards = Directory.EnumerateDirectories("/sys/class/drm", "card*").Where(d => int.TryParse(Path.GetFileName(d).AsSpan(4), out _)).Take(16).ToArray();
            foreach (var card in cards)
            {
                ct.ThrowIfCancellationRequested(); string label = Path.GetFileName(card);
                foreach (var (file, text, unit, percent) in new[] { ("gpu_busy_percent", "GPU", "%", true), ("mem_info_vram_used", "VRAM usada", "MiB", false), ("mem_info_vram_total", "VRAM total", "MiB", false) })
                {
                    var fact = ReadFact("", "", Path.Combine(card, "device", file));
                    var (value, status) = ParseGpuMetric(fact.Value, fact.Status, percent);
                    result.Add(new($"{label} · {text}", value, unit, "Linux DRM sysfs", status, now));
                }
            }
            if (cards.Length == 0) result.Add(new("GPU", null, "%", "Linux DRM sysfs", "Indisponível", now));
        }
        catch (IOException) { result.Add(new("GPU", null, "%", "Linux DRM sysfs", "Falha de leitura", now)); }
        catch (UnauthorizedAccessException) { result.Add(new("GPU", null, "%", "Linux DRM sysfs", "Sem permissão", now)); }
        return result;
    }
}
