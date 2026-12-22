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
    public static AnonymousReport Create(Snapshot s) => new("0.1.0-dev", OperatingSystemFamily(s.OperatingSystem), s.Architecture,
        s.LogicalProcessors, s.TotalMemoryBytes, s.AvailableMemoryBytes, s.CpuPercent, s.CollectedAt, Diagnosis.Evaluate(s));
    public static string Json(Snapshot s) => JsonSerializer.Serialize(Create(s), new JsonSerializerOptions { WriteIndented = true });
    public static async Task WriteAsync(Stream destination, Snapshot snapshot, bool html, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (destination.CanSeek) { destination.Position = 0; destination.SetLength(0); }
        await using var writer = new StreamWriter(destination, new System.Text.UTF8Encoding(false), 1024, leaveOpen: true);
        await writer.WriteAsync((html ? Html(snapshot) : Json(snapshot)).AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }
    public static string Html(Snapshot s)
    {
        string data = WebUtility.HtmlEncode(Json(s));
        return "<!doctype html><html lang=\"pt-BR\"><meta charset=\"utf-8\"><title>Nexus — relatório</title>" +
            "<body><h1>Relatório Nexus</h1><p>Dados locais selecionados; diagnóstico parcial.</p><pre>" + data + "</pre></body></html>";
    }
}
