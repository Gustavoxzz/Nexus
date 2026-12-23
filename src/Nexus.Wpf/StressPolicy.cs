using LibreHardwareMonitor.Hardware;

namespace ResetExplode;

internal static class StressPolicy
{
    internal static bool Unique(GpuInfo g, IEnumerable<GpuInfo> devices) =>
        g.Matched && devices.Count(a => a.Pci == g.Pci || a.Name.Equals(g.Name,StringComparison.OrdinalIgnoreCase)) == 1;

    internal static string Type(string pci) => pci switch
    {
        "8086:9BC5" or "8086:9BC8" or "8086:9BC4" or "8086:3E92" or "8086:3E98"
            or "8086:46A6" or "8086:9A49" or "1002:1636" or "1002:164E" or "1002:15BF"
            or "1002:1638" or "1002:1681" or "1002:15DD" => "Integrada",
        "8086:56A0" or "8086:56A1" or "8086:56A5" or "8086:E20B"
            or "1002:73BF" or "1002:73DF" or "1002:744C" or "1002:73FF" or "1002:7480" => "Dedicada",
        "1414:5353" or "15AD:0405" or "80EE:BEEF" or "1AF4:1050" => "Virtual",
        _ when pci.StartsWith("10DE:") && pci.Length == 9 => "Dedicada",
        _ => "Desconhecida"
    };

    internal static string? Block(bool cpu, bool gpu, bool fresh, float? ct, float? gt, double cl, double gl)
    {
        if (!cpu && !gpu) return "Selecione CPU, RAM ou GPU.";
        if (!fresh) return "Coleta ausente ou vencida.";
        if (cpu && (!double.IsFinite(cl) || cl < 40 || cl > 95)) return "Limite da CPU inválido.";
        if (gpu && (!double.IsFinite(gl) || gl < 40 || gl > 88)) return "Limite da GPU inválido.";
        if (cpu && !SensorMonitor.SafeForLoad(ct, cl)) return ct == null ? "CPU sem leitura válida." : $"CPU fora da faixa segura (limite {cl} °C).";
        if (gpu && !SensorMonitor.SafeForLoad(gt, gl)) return gt == null ? "GPU sem sensor próprio associado com segurança." : $"GPU fora da faixa segura (limite {gl} °C).";
        return null;
    }

    internal static float? Package(string pci, string cpu, IEnumerable<SensorRow> rows, bool fresh)
    {
        if (!fresh || pci is not ("8086:9BC5" or "8086:9BC8") || !cpu.Contains("i5-10400T", StringComparison.OrdinalIgnoreCase)) return null;
        var packages = rows.Where(r => r.HardwareType == HardwareType.Cpu && r.Type == SensorType.Temperature &&
            r.Name == "CPU Package" && r.Hardware.Contains("i5-10400T", StringComparison.OrdinalIgnoreCase)).ToArray();
        return packages.Length == 1 ? packages[0].RawValue : null;
    }
}

public partial class MainWindow
{
    private GpuInfo? PrimaryDevice => _gpus.Count>0 && UniqueAdapter(_gpus[0]) ? _gpus[0] : null;

    private string ThermalLabel(bool compact=false)
    {
        if (PrimaryDevice is not GpuInfo g) return "—";
        if (OwnTemperature(g) is float core) return $"{core:0.#} °C";
        if (StressPolicy.Package(g.Pci,_cpuName,_monitor.Rows,_monitor.Fresh) is float package)
            return compact ? $"Ref. {package:0}°" : $"Ref. CPU Package {package:0} °C";
        return "—";
    }

    private string GpuReading(GpuInfo g)
    {
        if (!UniqueAdapter(g)) return "Sem associação única entre WMI e DXGI";
        if (OwnTemperature(g) is float t) return $"Temperatura dedicada · GPU Core {t:0.#} °C";
        if (UniqueAdapter(g) && StressPolicy.Package(g.Pci, _cpuName, _monitor.Rows, _monitor.Fresh) is float p)
            return $"Sem sensor próprio · Ref. CPU Package {p:0.#} °C (não mede a GPU)";
        return "Temperatura indisponível · sem leitura própria ou referência válida";
    }

    private bool UniqueAdapter(GpuInfo g) => StressPolicy.Unique(g,_gpus);

    private float? OwnTemperature(GpuInfo g)
    {
        if (!_monitor.Fresh || !UniqueAdapter(g)) return null;
        var type = g.Vendor switch { "NVIDIA" => HardwareType.GpuNvidia, "AMD" => HardwareType.GpuAmd,
            "Intel" => HardwareType.GpuIntel, _ => (HardwareType)(-1) };
        var cores = _monitor.Rows.Where(r => r.HardwareType == type && r.Hardware.Equals(g.Name,StringComparison.OrdinalIgnoreCase)
            && r.Type == SensorType.Temperature && r.Name == "GPU Core").ToArray();
        return cores.Length == 1 ? cores[0].RawValue : null;
    }

    private string Preflight()
    {
        bool cpu = ChkCpu.IsChecked == true || ChkRam.IsChecked == true, gpu = ChkGpu.IsChecked == true;
        _ = double.TryParse(TempLimit.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out double cl);
        _ = double.TryParse(GpuTempLimit.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out double gl);
        var block = StressPolicy.Block(cpu,gpu,_monitor.Fresh,_monitor.CpuTemperature,TargetTemp(),cl,gl);
        if (block==null && (!double.TryParse(TxtDuration.Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.CurrentCulture,out double duration) ||
            !double.IsFinite(duration) || duration<=0 || duration>120)) block="Duração inválida.";
        if (TestRunning || AnyBenchRunning || _optimizing) block="Já há uma operação em andamento.";
        var extras = _gpus.Where(UniqueAdapter).SelectMany(g=>_monitor.Rows.Where(r=>
            r.Hardware==g.Name && r.HardwareType is HardwareType.GpuIntel or HardwareType.GpuNvidia or HardwareType.GpuAmd &&
            r.Type is SensorType.Load or SensorType.Clock or SensorType.Power or SensorType.SmallData or SensorType.Data &&
            r.RawValue!=null && _monitor.Fresh).Select(r=>$"{g.Name} · {r.Name} · {r.Value}")).ToArray();
        var devices = _gpus.Select(g => $"{(g==TargetGpu?"Selecionada":"Adicional")} · {g.Name} · {g.Pci} · {g.Kind} · {GpuReading(g)}");
        return $"Pré-verificação térmica sem carga · {_cpuName}\n" + string.Join("\n", devices) +
            $"\nCPU/RAM · {(cpu ? $"exige CPU abaixo de {cl} °C" : "sem carga")} · GPU · {(gpu ? $"exige núcleo abaixo de {gl} °C" : "sem carga")}\n" +
            (block == null ? "Proteção térmica disponível" : "Bloqueado · " + block) +
            "\n"+(extras.Length==0?"Métricas gráficas sem leitura associada nesta coleta.":string.Join("\n",extras))+
            "\nA referência de pacote é informativa e não autoriza carga gráfica.\n\n";
    }
}
