namespace Nexus.Core;

public record Reading<T>(T? Value, string Status, string Source, DateTimeOffset At);
public record Snapshot(string OperatingSystem, string Architecture, int LogicalProcessors,
    Reading<ulong?> TotalMemoryBytes, Reading<ulong?> AvailableMemoryBytes,
    Reading<double?> CpuPercent, DateTimeOffset CollectedAt);
public record Finding(string Severity, string Evidence, string Recommendation);
public interface IHardwareInventory { Task<Snapshot> CollectAsync(CancellationToken cancellationToken); }

public static class Diagnosis
{
    public static IReadOnlyList<Finding> Evaluate(Snapshot snapshot, string language = "pt-BR", HardwareInventory? hardware = null)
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
        var volumes = hardware?.Volumes ?? [];
        var valid = volumes.Where(v => v.TotalBytes is > 0 && v.AvailableBytes is >= 0 && v.AvailableBytes <= v.TotalBytes).ToArray();
        int low = valid.Count(v => (double)v.AvailableBytes!.Value / v.TotalBytes!.Value < 0.10);
        if (valid.Length == 0)
            findings.Add(en ? new("Not evaluated", "Local volume capacity is unavailable.", "Check available disk space using a supported source.") : new("Não avaliado", "Capacidade dos volumes locais indisponível.", "Verifique o espaço disponível por uma fonte suportada."));
        else if (low > 0)
            findings.Add(en ? new("Attention", $"{low} of {valid.Length} fixed volumes have less than 10% available space.", "Review storage usage before selecting files to remove.") : new("Atenção", $"{low} de {valid.Length} volumes fixos têm menos de 10% de espaço disponível.", "Revise o uso de armazenamento antes de selecionar arquivos para remover."));
        else
            findings.Add(en ? new("Information", $"{valid.Length} fixed volumes were checked for available capacity.", "Capacity alone does not establish disk health.") : new("Informação", $"{valid.Length} volumes fixos tiveram a capacidade disponível verificada.", "Capacidade, isoladamente, não comprova a saúde do disco."));
        if (volumes.Count > valid.Length)
            findings.Add(en ? new("Unknown", "Some volume capacities could not be read.", "Review volume permissions and availability.") : new("Desconhecido", "Não foi possível ler a capacidade de alguns volumes.", "Verifique a disponibilidade e as permissões dos volumes."));
        findings.Add(en ? new("Not evaluated", "SMART, temperatures and devices were not checked.", "Do not interpret this partial diagnosis as overall approval.") : new("Não avaliado", "SMART, temperaturas e dispositivos não foram verificados.", "Não interprete este diagnóstico parcial como aprovação geral."));
        return findings;
    }
}
