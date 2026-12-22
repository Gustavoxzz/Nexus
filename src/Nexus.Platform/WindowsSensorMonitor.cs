// Adaptado de ResetExplode/SensorMonitor.cs e SensorRow.cs (MIT), copyright 2026 Gustavo (GustavoReset).
// Consulte docs/licenses/ResetExplode-MIT.txt. Não inclui interface WPF ou instalação de drivers.
using LibreHardwareMonitor.Hardware;
using Nexus.Core;

namespace Nexus.Platform;

public sealed class WindowsSensorMonitor : IAdditionalSensorProvider, IDisposable
{
    private readonly Computer _computer = new() { IsCpuEnabled = true, IsGpuEnabled = true, IsMemoryEnabled = true, IsMotherboardEnabled = true, IsStorageEnabled = true, IsNetworkEnabled = true };
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _open;
    private bool _closed;

    public async Task<IReadOnlyList<SensorSample>> ReadSensorsAsync(CancellationToken ct)
    {
        if (!OperatingSystem.IsWindows()) return [new("Sensores", null, "", "LibreHardwareMonitor", "Não suportado", DateTimeOffset.UtcNow)];
        await _gate.WaitAsync(ct);
        try { return await Task.Run(() => Read(ct), ct); }
        finally { _gate.Release(); }
    }

    private IReadOnlyList<SensorSample> Read(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        if (_closed) return [new("Sensores", null, "", "LibreHardwareMonitor", "Indisponível", now)];
        try
        {
            if (!_open) { _computer.Open(); _open = true; }
            var samples = new List<SensorSample>();
            foreach (var hardware in _computer.Hardware) Walk(hardware, samples, now, ct);
            if (samples.Count == 0) samples.Add(new("Sensores", null, "", "LibreHardwareMonitor", "Indisponível", now));
            return samples;
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception) { return [new("Sensores", null, "", "LibreHardwareMonitor", "Falha de leitura", now)]; }
    }

    // Percurso adaptado de SensorMonitor.Walk; a aplicação apenas lê valores.
    private static void Walk(IHardware hardware, List<SensorSample> samples, DateTimeOffset at, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (samples.Count >= 400) return;
        try { hardware.Update(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            samples.Add(new($"{hardware.HardwareType} · {hardware.Name}", null, "", "LibreHardwareMonitor", "Falha de leitura", at));
            foreach (var child in hardware.SubHardware) Walk(child, samples, at, ct);
            return;
        }
        foreach (var sensor in hardware.Sensors)
        {
            ct.ThrowIfCancellationRequested();
            if (samples.Count >= 400) break;
            var raw = sensor.Value;
            double? value = raw.HasValue && float.IsFinite(raw.Value) ? raw.Value : null;
            samples.Add(new($"{hardware.HardwareType} · {hardware.Name} · {sensor.Name}", value, Unit(sensor.SensorType), "LibreHardwareMonitor", value.HasValue ? "Disponível" : "Indisponível", at, sensor.SensorType.ToString()));
        }
        foreach (var child in hardware.SubHardware) Walk(child, samples, at, ct);
    }

    // Unidades adaptadas de SensorRow.Format, sem arredondar a leitura original.
    public static string Unit(SensorType type) => type switch
    {
        SensorType.Temperature => "°C", SensorType.Load or SensorType.Control or SensorType.Level or SensorType.Humidity => "%",
        SensorType.Clock => "MHz", SensorType.Power => "W", SensorType.Voltage => "V", SensorType.Current => "A",
        SensorType.Fan => "RPM", SensorType.Flow => "L/h", SensorType.Frequency => "Hz", SensorType.Data => "GB",
        SensorType.SmallData => "MB", SensorType.Throughput => "B/s", SensorType.Energy => "mWh", _ => ""
    };

    public void Dispose()
    {
        _gate.Wait();
        try { _closed = true; if (_open) { _computer.Close(); _open = false; } }
        finally { _gate.Release(); }
    }
}
