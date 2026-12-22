namespace Nexus.Core;

public record Reading<T>(T? Value, string Status, string Source, DateTimeOffset At);
public record Snapshot(string OperatingSystem, string Architecture, int LogicalProcessors,
    Reading<ulong?> TotalMemoryBytes, Reading<ulong?> AvailableMemoryBytes,
    Reading<double?> CpuPercent, DateTimeOffset CollectedAt);
public record Finding(string Severity, string Evidence, string Recommendation);
public interface IHardwareInventory { Task<Snapshot> CollectAsync(CancellationToken cancellationToken); }

public static class Diagnosis
{
    public static IReadOnlyList<Finding> Evaluate(Snapshot snapshot, string language = "pt-BR")
    {
        bool en = language == "en-US";
        var culture = System.Globalization.CultureInfo.GetCultureInfo(en ? "en-US" : "pt-BR");
        var findings = new List<Finding>();
        var total = snapshot.TotalMemoryBytes.Value;
        var available = snapshot.AvailableMemoryBytes.Value;
        if (total is > 0 && available is not null && available <= total)
        {
            double remaining = (double)available.Value / total.Value;
            string percent = remaining.ToString("P1", culture);
            if (remaining < 0.10)
                findings.Add(en ? new("Attention", $"Physical memory available: {percent}.", "Check application memory use before closing any program.") : new("Atenção", $"Memória física disponível: {percent}.", "Verifique o consumo dos aplicativos antes de fechar qualquer programa."));
            else
                findings.Add(en ? new("Information", $"Physical memory available: {percent}.", "This single reading does not establish system stability or health.") : new("Informação", $"Memória física disponível: {percent}.", "Esta leitura isolada não comprova estabilidade ou saúde do computador."));
        }
        else findings.Add(en ? new("Unknown", "Physical memory unavailable.", "Available memory could not be evaluated.") : new("Desconhecido", "Memória física indisponível.", "Não foi possível avaliar a disponibilidade de memória."));
        findings.Add(en ? new("Not evaluated", "SMART, temperatures and devices were not checked.", "Do not interpret this partial diagnosis as overall approval.") : new("Não avaliado", "SMART, temperaturas e dispositivos não foram verificados.", "Não interprete este diagnóstico parcial como aprovação geral."));
        return findings;
    }
}
