using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Nexus.Core;
using Nexus.Platform;

namespace Nexus.App;
public sealed class MainWindow : Window
{
    private readonly SystemInventory _inventory = new();
    private readonly TextBlock _system = new() { Text = "Coletando inventário...", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _memory = new() { Text = "Aguardando coleta..." };
    private readonly TextBlock _cpu = new() { Text = "Aguardando coleta..." };
    private readonly TextBlock _findings = new() { Text = "Diagnóstico ainda não executado.", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _status = new() { Text = "Coleta local e somente leitura." , TextWrapping = TextWrapping.Wrap };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly CancellationTokenSource _stop = new();
    private Snapshot? _snapshot;
    private bool _busy;
    public MainWindow()
    {
        Title = "Nexus — visão geral"; Width = 1040; Height = 720; MinWidth = 760; MinHeight = 520;
        Background = Brush.Parse("#101820");
        var analyze = new Button { Content = "Analisar computador", Margin = new Thickness(0,10,12,0) };
        analyze.Click += (_, _) => { if (_snapshot is { } s) _findings.Text = string.Join("\n\n", Diagnosis.Evaluate(s).Select(x => $"{x.Severity} • {x.Evidence}\n{x.Recommendation}")); };
        var exportJson = new Button { Content = "Exportar JSON", Margin = new Thickness(0,10,12,0) };
        exportJson.Click += async (_, _) => await Export(false);
        var exportHtml = new Button { Content = "Exportar HTML", Margin = new Thickness(0,10,0,0) };
        exportHtml.Click += async (_, _) => await Export(true);
        var profile = new ComboBox { ItemsSource = new[] { "Equilibrado", "Gaming", "Produtividade", "Desenvolvimento", "Criação", "Notebook", "Entusiasta", "Suporte técnico", "Personalizado" }, SelectedIndex = 0, MinWidth = 220 };
        var panel = new StackPanel { Spacing = 15, Margin = new Thickness(32), Children = {
            new TextBlock { Text = "NEXUS", FontSize = 17, Foreground = Brush.Parse("#55D5D0") },
            new TextBlock { Text = "Visão geral", FontSize = 34, FontWeight = FontWeight.SemiBold },
            new TextBlock { Text = "Monitoramento local • versão de desenvolvimento", Opacity = 0.75 },
            Card("SISTEMA", _system), Card("MEMÓRIA FÍSICA", _memory), Card("CPU • USO TOTAL", _cpu),
            new TextBlock { Text = "PERFIL DE USO • apenas seleção nesta versão" }, profile,
            new WrapPanel { Children = { analyze, exportJson, exportHtml } }, Card("DIAGNÓSTICO RÁPIDO", _findings),
            new TextBlock { Text = "GPU, temperatura, SMART e demais módulos: planejados ou indisponíveis.", TextWrapping = TextWrapping.Wrap, Opacity = 0.75 }, _status
        }};
        Content = new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Opened += async (_, _) => { await Refresh(); _timer.Start(); };
        _timer.Tick += async (_, _) => await Refresh();
        Closed += (_, _) => { _timer.Stop(); _stop.Cancel(); };
    }
    private static Control Card(string title, Control body) => new Border { Background = Brush.Parse("#1B2A33"), CornerRadius = new CornerRadius(10), Padding = new Thickness(18), Child = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = title, Foreground = Brush.Parse("#77C8C6"), FontSize = 12 }, body } } };
    private async Task Refresh()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var s = await Task.Run(() => _inventory.CollectAsync(_stop.Token));
            if (_stop.IsCancellationRequested) return;
            _snapshot = s;
            _system.Text = $"{s.OperatingSystem} • {s.Architecture} • {s.LogicalProcessors} processadores lógicos";
            _memory.Text = s.TotalMemoryBytes.Value is { } total && s.AvailableMemoryBytes.Value is { } free ? $"{free / 1073741824.0:F2} GiB disponíveis de {total / 1073741824.0:F2} GiB • {s.TotalMemoryBytes.Source}" : s.TotalMemoryBytes.Status;
            _cpu.Text = s.CpuPercent.Value is { } cpu ? $"{cpu:F1}% • {s.CpuPercent.Source}" : s.CpuPercent.Status;
            _status.Text = $"Atualizado às {s.CollectedAt.ToLocalTime():T} • somente leitura";
        }
        catch (OperationCanceledException) { _status.Text = "Coleta cancelada."; }
        catch (Exception ex) { _status.Text = $"Falha na coleta ({ex.GetType().Name})."; }
        finally { _busy = false; }
    }
    private async Task Export(bool html)
    {
        if (_snapshot is not { } s) { _status.Text = "Aguarde a primeira coleta."; return; }
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Salvar relatório", SuggestedFileName = html ? "nexus-relatorio.html" : "nexus-relatorio.json", DefaultExtension = html ? "html" : "json" });
            if (file is null) return;
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream);
            await writer.WriteAsync(html ? Report.Html(s) : Report.Json(s));
            _status.Text = "Relatório salvo. Revise o conteúdo antes de compartilhá-lo.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException) { _status.Text = $"Não foi possível salvar o relatório ({ex.GetType().Name})."; }
    }
}
