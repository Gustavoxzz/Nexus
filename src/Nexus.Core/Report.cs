using System.Net;
using System.Text.Json;

namespace Nexus.Core;
public sealed record ExportedSensor(string Category, int Index, double? Value, string Unit, string Status, string Source, DateTimeOffset At);
public record AnonymousReport(string Version, string OperatingSystem, string Architecture, int LogicalProcessors,
    Reading<ulong?> TotalMemoryBytes, Reading<ulong?> AvailableMemoryBytes, Reading<double?> CpuPercent,
    DateTimeOffset CollectedAt, IReadOnlyList<Finding> Findings, IReadOnlyList<ExportedSensor> Sensors);
public static class Report
{
    // Free-form OS descriptions can contain build-user or host information. Export only a fixed family label.
    public static string OperatingSystemFamily(string description)
    {
        if (description.StartsWith("Windows", StringComparison.OrdinalIgnoreCase)) return "Windows";
        if (description.Contains("Linux", StringComparison.OrdinalIgnoreCase) || description.StartsWith("Ubuntu", StringComparison.OrdinalIgnoreCase) || description.StartsWith("Debian", StringComparison.OrdinalIgnoreCase)) return "Linux";
        return "Other";
    }
    private static Reading<T> Localize<T>(Reading<T> reading, string language)
    {
        if (language != "en-US") return reading;
        string status = reading.Status switch { "Disponível" => "Available", "Indisponível" => "Unavailable", "Sem permissão" => "Permission denied", "Falha de leitura" => "Read error", "Leitura inválida" => "Invalid reading", "Aguardando segunda amostra" => "Waiting for second sample", "Falha do sensor" => "Sensor fault", "Limitado" => "Limited", "Não suportado nesta versão" => "Unsupported in this version", _ => reading.Status };
        return reading with { Status = status };
    }
    private static string SafeSensorStatus(string status, string language)
    {
        bool known = status is "Disponível" or "Indisponível" or "Sem permissão" or "Falha de leitura" or "Leitura inválida" or "Aguardando segunda amostra" or "Falha do sensor" or "Limitado" or "Não suportado" or "Não suportado nesta versão";
        if (!known) return language == "en-US" ? "Unknown" : "Desconhecido";
        if (status == "Não suportado") return language == "en-US" ? "Unsupported" : status;
        return Localize(new Reading<double?>(null, status, "", DateTimeOffset.UnixEpoch), language).Status;
    }
    private static IReadOnlyList<ExportedSensor> ExportSensors(IReadOnlyList<SensorSample>? sensors, string language, int intervalSeconds)
    {
        var result = new List<ExportedSensor>(); var now = DateTimeOffset.UtcNow; bool en = language == "en-US";
        foreach (var sensor in (sensors ?? []).Take(400))
        {
            string? category = null, source = null;
            if (sensor.Source.StartsWith("Linux hwmon · hwmon", StringComparison.Ordinal) && sensor.Unit == "°C") { category = en ? "Temperature" : "Temperatura"; source = "Linux hwmon"; }
            else if (sensor.Source == "Linux thermal sysfs" && sensor.Unit == "°C") { category = en ? "Thermal zone" : "Zona térmica"; source = "Linux thermal sysfs"; }
            else if (sensor.Source == "Linux /proc/stat" && sensor.Unit == "%") { category = en ? "Logical CPU" : "CPU lógica"; source = "Linux /proc/stat"; }
            else if (sensor.Source == "Linux DRM sysfs" && sensor.Name.EndsWith(" · GPU", StringComparison.Ordinal) && sensor.Unit == "%") { category = en ? "GPU utilization" : "Uso de GPU"; source = "Linux DRM sysfs"; }
            else if (sensor.Source == "Linux DRM sysfs" && sensor.Name.EndsWith(" · VRAM usada", StringComparison.Ordinal) && sensor.Unit == "MiB") { category = en ? "VRAM used" : "VRAM usada"; source = "Linux DRM sysfs"; }
            else if (sensor.Source == "Linux DRM sysfs" && sensor.Name.EndsWith(" · VRAM total", StringComparison.Ordinal) && sensor.Unit == "MiB") { category = "VRAM total"; source = "Linux DRM sysfs"; }
            else if (sensor.Source == "LibreHardwareMonitor" && sensor.Unit is "°C" or "%" or "MHz" or "W" or "V" or "A" or "RPM" or "GB" or "MB" or "B/s" or "Hz" or "mWh" or "L/h") { category = en ? "Hardware sensor" : "Sensor de hardware"; source = "LibreHardwareMonitor"; }
            else if (sensor.Source == "SO" && sensor.Unit == "°C") { category = en ? "Temperature" : "Temperatura"; source = en ? "OS" : "SO"; }
            if (category is null || source is null) continue;
            bool fresh = ReadingFreshness.IsFresh(sensor.At, now, intervalSeconds);
            bool usable = SensorQuality.IsUsable(sensor, now, intervalSeconds);
            string status = !fresh ? (en ? "Stale" : "Obsoleto") : !usable && sensor.Status == "Disponível" ? (en ? "Invalid reading" : "Leitura inválida") : SafeSensorStatus(sensor.Status, language);
            result.Add(new(category, result.Count + 1, usable ? sensor.Value : null, sensor.Unit, status, source, sensor.At));
        }
        return result;
    }
    public static AnonymousReport Create(Snapshot s, string language = "pt-BR", HardwareInventory? hardware = null, IReadOnlyList<SensorSample>? sensors = null, int intervalSeconds = 3) => new("0.2.0-alpha.1", OperatingSystemFamily(s.OperatingSystem), s.Architecture,
        s.LogicalProcessors, Localize(s.TotalMemoryBytes, language), Localize(s.AvailableMemoryBytes, language), Localize(s.CpuPercent, language), s.CollectedAt, Diagnosis.Evaluate(s, language, hardware), ExportSensors(sensors, language, intervalSeconds));
    public static string Json(Snapshot s, string language = "pt-BR", HardwareInventory? hardware = null, IReadOnlyList<SensorSample>? sensors = null, int intervalSeconds = 3) => JsonSerializer.Serialize(Create(s, language, hardware, sensors, intervalSeconds), new JsonSerializerOptions { WriteIndented = true });
    public static async Task WriteAsync(Stream destination, Snapshot snapshot, bool html, CancellationToken cancellationToken = default, string language = "pt-BR", HardwareInventory? hardware = null, IReadOnlyList<SensorSample>? sensors = null, int intervalSeconds = 3)
    {
        ArgumentNullException.ThrowIfNull(destination);
        // Construct the report before changing a seekable destination.
        string content = html ? Html(snapshot, language, hardware, sensors, intervalSeconds) : Json(snapshot, language, hardware, sensors, intervalSeconds);
        cancellationToken.ThrowIfCancellationRequested();
        if (destination.CanSeek) { destination.Position = 0; destination.SetLength(0); }
        await using var writer = new StreamWriter(destination, new System.Text.UTF8Encoding(false), 1024, leaveOpen: true);
        await writer.WriteAsync(content.AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }
    public static string Html(Snapshot s, string language = "pt-BR", HardwareInventory? hardware = null, IReadOnlyList<SensorSample>? sensors = null, int intervalSeconds = 3)
    {
        bool en = language == "en-US";
        string data = WebUtility.HtmlEncode(Json(s, language, hardware, sensors, intervalSeconds));
        string lang = en ? "en-US" : "pt-BR";
        string title = en ? "Nexus — report" : "Nexus — relatório";
        string header = en ? "Nexus report" : "Relatório Nexus";
        string description = en ? "Selected local data; partial diagnosis." : "Dados locais selecionados; diagnóstico parcial.";
        return $"<!doctype html><html lang=\"{lang}\"><meta charset=\"utf-8\"><title>{title}</title>" +
            $"<body><h1>{header}</h1><p>{description}</p><pre>" + data + "</pre></body></html>";
    }
}
