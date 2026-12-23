using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace ResetExplode;

internal sealed record DriverProbe(string Service, string Path, string Version, string Access, string Model)
{
    internal const string Unknown = "não confirmado";

    // Same device and access mask as LibreHardwareMonitor 0.9.6. Open/close only, no IOCTL.
    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle OpenDevice(string name, uint access, uint share, IntPtr security,
        uint disposition, uint flags, IntPtr template);

    internal static string AccessResult(string service, int? error) => service != "Running"
        ? "não consultado (serviço sem execução confirmada)"
        : error switch
        {
            0 => "abertura permitida (não comprova leitura MSR)",
            5 => "acesso negado pelo Windows (5)",
            null => Unknown,
            _ => $"falha ao abrir o dispositivo (Win32 {error})"
        };

    internal static string? SystemDriver(string? value, string windows)
    {
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(windows)) return null;
        var path = value.Trim().Trim('"');
        if (path.StartsWith(@"\??\", StringComparison.Ordinal)) path = path[4..];
        foreach (var prefix in new[] { @"\SystemRoot\", @"%SystemRoot%\" })
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                path = System.IO.Path.Combine(windows, path[prefix.Length..]);
        if (path.StartsWith(@"System32\", StringComparison.OrdinalIgnoreCase))
            path = System.IO.Path.Combine(windows, path);
        if (!path.StartsWith(windows + @"\System32\", StringComparison.OrdinalIgnoreCase)
            || path.Contains("..") || !path.EndsWith(@"\PawnIO.sys", StringComparison.OrdinalIgnoreCase)
            || path[2..].Contains(':') || path.Any(char.IsControl)) return null;
        return path;
    }

    internal static DriverProbe Read()
    {
        string state = Unknown, file = Unknown, version = Unknown, model = Unknown;
        int? error = null;
        try
        {
            using var cpu = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            model = (cpu?.GetValue("ProcessorNameString") as string)?.Trim() ?? Unknown;
            using var reg = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO");
            file = SystemDriver(reg?.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string,
                Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? Unknown;
            if (file != Unknown && File.Exists(file)) version = FileVersionInfo.GetVersionInfo(file).FileVersion ?? Unknown;
        }
        catch (Exception ex) { version = ex.GetType().Name; }
        try
        {
            using var query = new ManagementObjectSearcher("SELECT State FROM Win32_SystemDriver WHERE Name='PawnIO'");
            using var results = query.Get();
            state = "não localizado";
            foreach (ManagementObject driver in results)
                using (driver) state = driver["State"] as string ?? Unknown;
            if (state == "Running")
            {
                using var h = OpenDevice(@"\\?\GLOBALROOT\Device\PawnIO", 3, 3, IntPtr.Zero, 3, 128, IntPtr.Zero);
                error = h.IsInvalid ? Marshal.GetLastWin32Error() : 0;
            }
        }
        catch (Exception ex) { state = ex.GetType().Name; }
        return new(state, file, version, AccessResult(state, error), model);
    }
}

public sealed partial class SensorMonitor
{
    private DateTimeOffset? _sampleTime;

    internal string CpuReport(DriverProbe probe)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Nexus · {DateTimeOffset.Now:O}");
        sb.AppendLine($"CPU · {probe.Model} · {RuntimeInformation.OSArchitecture}");
        sb.AppendLine($"LibreHardwareMonitor {typeof(Computer).Assembly.GetName().Version} · administrador: {(IsElevated ? "sim" : "não")}");
        sb.AppendLine($"PawnIO · serviço (WMI): {probe.Service}");
        sb.AppendLine($"Imagem registrada · {probe.Path}");
        sb.AppendLine($"Versão do arquivo · {probe.Version}");
        sb.AppendLine($"Acesso ao dispositivo · {probe.Access}");
        sb.AppendLine("A leitura de MSR pode exigir elevação autorizada. Serviço ativo não garante acesso.");
        sb.AppendLine($"Inicialização: {_openFailure ?? (IsOpen ? "OK" : "pendente")} · erro de coleta: {_cpuFailure ?? "nenhum reportado"}");
        sb.AppendLine($"Última coleta · {_sampleTime?.ToString("O") ?? "indisponível"}");
        sb.AppendLine(Fresh && CpuTemperature is float c ? $"CPU · maior temperatura absoluta válida: {c:0.#} °C"
            : "Sem temperatura confiável. " + Explain(DiagnoseCpuSensors()));
        sb.AppendLine("Sensores da CPU · LibreHardwareMonitor · — indica leitura ausente, inválida ou vencida");
        foreach (var r in Rows.Where(r => r.HardwareType == HardwareType.Cpu))
            sb.AppendLine($"{r.Name} · {(r.IsMargin ? "Margem térmica" : r.Category)} · {(Fresh ? r.Value : "—")}");
        return sb.ToString();
    }
}

public partial class MainWindow
{
    private async void CpuReport_Click(object sender, RoutedEventArgs e)
    {
        CpuReportButton.IsEnabled = false;
        try
        {
            var probe = await Task.Run(DriverProbe.Read).WaitAsync(TimeSpan.FromSeconds(12));
            if (_closing) return;
            var panel = new DockPanel { Margin = new Thickness(16) };
            var copy = new Button { Content = "Copiar relatório", Style = (Style)FindResource("OutlineButton"), Margin = new Thickness(0,10,0,0) };
            var report = Preflight() + _monitor.CpuReport(probe)+"\n"+_monitor.Timing+"\nLogs · "+JournalLog.Folder;
            JournalLog.Write("sensors","diagnóstico · "+_monitor.Timing);
            var logs = new Button { Content="Logs e WinGet", Style=(Style)FindResource("OutlineButton") };
            logs.Click+=OpenDiagnostics;
            DockPanel.SetDock(logs,Dock.Bottom);
            panel.Children.Add(logs);
            copy.Click += (_, _) =>
            {
                try { Clipboard.SetText(report); copy.Content = "Relatório copiado"; }
                catch (ExternalException) { copy.Content = "Área de transferência ocupada. Tentar novamente"; }
            };
            DockPanel.SetDock(copy, Dock.Bottom);
            panel.Children.Add(copy);
            panel.Children.Add(new TextBox { Text = report, IsReadOnly = true, AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            new Window { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Title = "Diagnóstico da CPU", Width = 670, Height = 510, Content = panel,
                Background = (System.Windows.Media.Brush)FindResource("Bg") }.ShowDialog();
        }
        catch (Exception ex) { if (!_closing) StatusText.Text = $"Diagnóstico indisponível ({ex.GetType().Name})"; }
        finally { CpuReportButton.IsEnabled = true; }
    }
}
