namespace Nexus.Core;

public record Reading<T>(T? Value, string Status, string Source, DateTimeOffset At);
public record Snapshot(string OperatingSystem, string Architecture, int LogicalProcessors,
    Reading<ulong?> TotalMemoryBytes, Reading<ulong?> AvailableMemoryBytes,
    Reading<double?> CpuPercent, DateTimeOffset CollectedAt);
public record Finding(string Severity, string Evidence, string Recommendation);
public interface IHardwareInventory { Task<Snapshot> CollectAsync(CancellationToken cancellationToken); }

public static class Diagnosis
{
    public static IReadOnlyList<Finding> Evaluate(Snapshot snapshot)
    {
        var findings = new List<Finding>();
        var total = snapshot.TotalMemoryBytes.Value;
        var available = snapshot.AvailableMemoryBytes.Value;
        if (total is > 0 && available is not null && available <= total)
        {
            double remaining = (double)available.Value / total.Value;
            if (remaining < 0.10)
                findings.Add(new("Atenção", $"Memória física disponível: {remaining:P1}.", "Verifique o consumo dos aplicativos antes de fechar qualquer programa."));
            else
                findings.Add(new("Informação", $"Memória física disponível: {remaining:P1}.", "Esta leitura isolada não comprova estabilidade ou saúde do computador."));
        }
        else findings.Add(new("Desconhecido", "Memória física indisponível.", "Não foi possível avaliar a disponibilidade de memória."));
        findings.Add(new("Não avaliado", "SMART, temperaturas e dispositivos não foram verificados.", "Não interprete este diagnóstico parcial como aprovação geral."));
        return findings;
    }
}
