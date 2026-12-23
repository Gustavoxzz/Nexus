using System.ComponentModel;
using LibreHardwareMonitor.Hardware;

namespace ResetExplode;

/// <summary>Linha do painel de sensores, com notificação de mudança para a UI.</summary>
public class SensorRow : INotifyPropertyChanged
{
    public string Id { get; init; } = "";
    public string Hardware { get; init; } = "";
    public string Category { get; init; } = "";
    public string Name { get; init; } = "";
    public SensorType Type { get; init; }
    public HardwareType HardwareType { get; init; }

    private float? _value, _min, _max;
    internal bool IsMargin => Type == SensorType.Temperature && HardwareType == HardwareType.Cpu &&
        Name.Contains("Distance to TjMax", StringComparison.OrdinalIgnoreCase);
    public float? RawValue => _value;

    internal SensorRow Snapshot()
    {
        var row = new SensorRow { Id = Id, Hardware = Hardware, Category = Category, Name = Name, Type = Type, HardwareType = HardwareType };
        row.Update(_value, _min, _max);
        return row;
    }

    /// <summary>Ordem de exibição por tipo (clocks e temperaturas primeiro, como no GPU-Z).</summary>
    public int Order => Type switch
    {
        SensorType.Clock => 0, SensorType.Temperature => 1, SensorType.Load => 2, SensorType.Fan => 3,
        SensorType.Control => 4, SensorType.Power => 5, SensorType.Voltage => 6, SensorType.Current => 7,
        SensorType.SmallData => 8, SensorType.Data => 9, SensorType.Throughput => 10, _ => 11
    };
    public string Value => Format(_value);
    public string Min => Format(_min);
    public string Max => Format(_max);

    public void Update(float? value, float? min, float? max)
    {
        float? Valid(float? reading)
        {
            if (reading is not float n || !float.IsFinite(n)) return null;
            if (IsMargin) return n is >= 0 and <= 127 ? n : null;
            if (Type == SensorType.Temperature && n <= 0 && HardwareType is HardwareType.Cpu
                or HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel) return null;
            if (HardwareType == HardwareType.Cpu && Type == SensorType.Power &&
                Name.Contains("Package", StringComparison.OrdinalIgnoreCase) && n <= 0) return null;
            if (Type == SensorType.Load && (n < 0 || n > 100)) return null;
            return n;
        }
        void Set(ref float? field, float? next, string property)
        {
            if (field == next) return;
            field = next;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        }
        Set(ref _value, Valid(value), nameof(Value));
        Set(ref _min, Valid(min), nameof(Min));
        Set(ref _max, Valid(max), nameof(Max));
    }

    private string Format(float? v)
    {
        if (v == null) return "—";
        return Type switch
        {
            SensorType.Temperature when IsMargin => $"{v:0.#} Δ°C",
            SensorType.Temperature => $"{v:0.#} °C",
            SensorType.Load or SensorType.Control or SensorType.Level or SensorType.Humidity => $"{v:0.#} %",
            SensorType.Clock => $"{v:0} MHz",
            SensorType.Power => $"{v:0.#} W",
            SensorType.Voltage => $"{v:0.###} V",
            SensorType.Current => $"{v:0.###} A",
            SensorType.Fan => $"{v:0} RPM",
            SensorType.Flow => $"{v:0.#} L/h",
            SensorType.Frequency => $"{v:0.#} Hz",
            SensorType.Data => $"{v:0.##} GB",
            SensorType.SmallData => $"{v:0.#} MB",
            SensorType.Throughput => $"{v / 1048576f:0.##} MB/s",
            SensorType.Energy => $"{v:0.#} mWh",
            _ => $"{v:0.##}"
        };
    }

    public static string CategoryName(SensorType t) => t switch
    {
        SensorType.Temperature => "Temperatura",
        SensorType.Load => "Carga",
        SensorType.Clock => "Clock",
        SensorType.Power => "Consumo",
        SensorType.Voltage => "Tensão",
        SensorType.Current => "Corrente",
        SensorType.Fan => "Ventoinhas",
        SensorType.Control => "Controle",
        SensorType.Level => "Nível",
        SensorType.Data or SensorType.SmallData => "Dados",
        SensorType.Throughput => "Taxa",
        SensorType.Frequency => "Frequência",
        SensorType.Energy => "Energia",
        SensorType.Flow => "Fluxo",
        SensorType.Humidity => "Umidade",
        SensorType.Factor => "Fator",
        _ => t.ToString()
    };

    public event PropertyChangedEventHandler? PropertyChanged;
}
