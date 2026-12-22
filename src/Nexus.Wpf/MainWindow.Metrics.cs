using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ResetExplode;

public partial class MainWindow
{
    private static bool IsSystemDisk(DriveCard disk) =>
        string.Equals(disk.Letter.TrimEnd('\\', ':'), System.IO.Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\', ':'),
            StringComparison.OrdinalIgnoreCase);

    private void UpdateTiles()
    {
        void Show(TextBlock value, TextBlock sub, ProgressBar bar, double? load, string detail)
        {
            bool valid = load is >= 0 and <= 100;
            value.Text = valid ? $"{load:0}%" : "—";
            sub.Text = detail;
            bar.Visibility = valid ? Visibility.Visible : Visibility.Hidden;
            bar.Value = valid ? load.GetValueOrDefault() : 0;
        }
        var cpu = _monitor.CpuTemperature;
        var gpu = MainGpuTemp();
        Show(TileCpu, TileCpuSub, TileCpuBar, _monitor.CpuLoad, F(cpu, "0", " °C"));
        Show(TileGpu, TileGpuSub, TileGpuBar, MainGpuLoad(), F(gpu, "0", " °C"));
        TileCpuSub.Foreground = cpu >= 90 ? (Brush)FindResource("Danger") : Muted;
        TileGpuSub.Foreground = gpu >= 85 ? (Brush)FindResource("Danger") : Muted;
        var (total, free) = Optimizer.MemoryStatus();
        Show(TileRam, TileRamSub, TileRamBar, total > 0 ? 100d * (total - free) / total : null,
            total > 0 ? $"{(total - free) / 1073741824d:0.0} GB" : "—");
        var drive = _drives.FirstOrDefault(IsSystemDisk);
        Show(TileDisk, TileDiskSub, TileDiskBar, drive is { Total: > 0 } ? 100 * drive.UsedFraction : null,
            drive is { Total: > 0 } ? $"{DriveCard.Fmt(drive.Free)} livres" : "—");
        SampleStatus.Text = _dash.Count == 0 ? "Coletando…" :
            _monitor.Fresh ? $"Última coleta às {_dash[^1].At:HH:mm:ss}" : "Sensores indisponíveis";
        ExportMetrics.IsEnabled = _dash.Count > 0;
    }

    internal static List<DashSample> WindowSamples(IEnumerable<DashSample> data, long now, int seconds) =>
        data.Where(s => s.Tick <= now && now - s.Tick < seconds * 1000L).ToList();

    internal static string Stats(IEnumerable<float?> values)
    {
        var valid = values.OfType<float>().Where(float.IsFinite).ToArray();
        return valid.Length == 0 ? "—" : $"{valid.Min():0.#} / {valid.Average():0.#} / {valid.Max():0.#}";
    }

    internal static void WriteMetrics(string path, IEnumerable<DashSample> samples)
    {
        using var file = new System.IO.FileStream(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write, System.IO.FileShare.None);
        using var csv = new System.IO.StreamWriter(file, new System.Text.UTF8Encoding(true));
        csv.WriteLine("data_iso8601;cpu_c;gpu_c;cpu_pct;gpu_pct;cpu_w;gpu_w");
        foreach (var s in samples)
        {
            var row = new[] { s.CpuT, s.GpuT, s.CpuL, s.GpuL, s.CpuW, s.GpuW };
            csv.WriteLine($"{s.At:O};" + string.Join(";", row.Select(v =>
                v is float n && float.IsFinite(n) ? n.ToString("R", CultureInfo.InvariantCulture) : "")));
        }
    }

    private async void ExportMetrics_Click(object sender, RoutedEventArgs e)
    {
        var samples = WindowSamples(_dash, Environment.TickCount64, int.Parse(CheckedTag(DashRangePanel) ?? "300"));
        if (samples.Count == 0) return;
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = $"Nexus-{DateTime.Now:yyyyMMdd-HHmmss}.csv", Filter = "CSV (*.csv)|*.csv",
            Title = "Exportar métricas para um arquivo novo", OverwritePrompt = false
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            string path = dialog.FileName;
            await Task.Run(() => WriteMetrics(path, samples));
            if (!_closing) Toast("Métricas exportadas", $"{samples.Count} amostras em {path}", "");
        }
        catch (Exception ex)
        {
            if (!_closing) MessageBox.Show(this, $"Exportação incompleta. Escolha um nome novo. {ex.Message}", "Nexus · CSV");
        }
    }
}
