using System.Net;
using System.Text.Json;

namespace Nexus.Core;
public record AnonymousReport(string Version, string OperatingSystem, string Architecture, int LogicalProcessors,
    Reading<ulong?> TotalMemoryBytes, Reading<ulong?> AvailableMemoryBytes, Reading<double?> CpuPercent,
    DateTimeOffset CollectedAt, IReadOnlyList<Finding> Findings);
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
        string status = reading.Status switch { "Disponível" => "Available", "Indisponível" => "Unavailable", "Sem permissão" => "Permission denied", "Falha de leitura" => "Read error", "Leitura inválida" => "Invalid reading", "Aguardando segunda amostra" => "Waiting for second sample", _ => reading.Status };
        return reading with { Status = status };
    }
    public static AnonymousReport Create(Snapshot s, string language = "pt-BR", HardwareInventory? hardware = null) => new("0.1.0-dev", OperatingSystemFamily(s.OperatingSystem), s.Architecture,
        s.LogicalProcessors, Localize(s.TotalMemoryBytes, language), Localize(s.AvailableMemoryBytes, language), Localize(s.CpuPercent, language), s.CollectedAt, Diagnosis.Evaluate(s, language, hardware));
    public static string Json(Snapshot s, string language = "pt-BR", HardwareInventory? hardware = null) => JsonSerializer.Serialize(Create(s, language, hardware), new JsonSerializerOptions { WriteIndented = true });
    public static async Task WriteAsync(Stream destination, Snapshot snapshot, bool html, CancellationToken cancellationToken = default, string language = "pt-BR", HardwareInventory? hardware = null)
    {
        ArgumentNullException.ThrowIfNull(destination);
        // Construct the report before changing a seekable destination.
        string content = html ? Html(snapshot, language, hardware) : Json(snapshot, language, hardware);
        cancellationToken.ThrowIfCancellationRequested();
        if (destination.CanSeek) { destination.Position = 0; destination.SetLength(0); }
        await using var writer = new StreamWriter(destination, new System.Text.UTF8Encoding(false), 1024, leaveOpen: true);
        await writer.WriteAsync(content.AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }
    public static string Html(Snapshot s, string language = "pt-BR", HardwareInventory? hardware = null)
    {
        bool en = language == "en-US";
        string data = WebUtility.HtmlEncode(Json(s, language, hardware));
        string lang = en ? "en-US" : "pt-BR";
        string title = en ? "Nexus — report" : "Nexus — relatório";
        string header = en ? "Nexus report" : "Relatório Nexus";
        string description = en ? "Selected local data; partial diagnosis." : "Dados locais selecionados; diagnóstico parcial.";
        return $"<!doctype html><html lang=\"{lang}\"><meta charset=\"utf-8\"><title>{title}</title>" +
            $"<body><h1>{header}</h1><p>{description}</p><pre>" + data + "</pre></body></html>";
    }
}
