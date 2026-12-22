// Escala e séries adaptadas de ResetExplode/MainWindow.Dash.cs (MIT).
// Copyright (c) 2026 Gustavo (GustavoReset). Veja docs/licenses/ResetExplode-MIT.txt.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Nexus.Core;

namespace Nexus.App;

public sealed class MonitorChart : Control
{
    public IReadOnlyList<DashboardPoint> Samples { get; set; } = [];
    public string Metric { get; set; } = "load";
    public int Minutes { get; set; } = 5;
    public bool Dark { get; set; } = true;
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double w = Bounds.Width, h = Bounds.Height;
        if (w < 10 || h < 10) return;
        var grid = new Pen(Brush.Parse(Dark ? "#303949" : "#D5DFE8"), 1);
        for (int i = 0; i <= 4; i++) context.DrawLine(grid, new Point(0, h * i / 4), new Point(w, h * i / 4));
        DateTimeOffset end = DateTimeOffset.UtcNow, begin = end.AddMinutes(-Math.Clamp(Minutes, 1, 15));
        var points = Samples.Where(p => p.At >= begin && p.At <= end).OrderBy(p => p.At).ToArray();
        var values = points.SelectMany(p => { var pair = DashboardSeries.Select(p, Metric); return new[] { pair.Cpu, pair.Gpu }; }).Where(v => v.HasValue && double.IsFinite(v.Value)).Select(v => v!.Value).ToArray();
        if (values.Length == 0) return;
        double min = Math.Min(0, values.Min()), max = Math.Max(Metric == "load" ? 100 : 10, values.Max() * 1.1);
        if (max <= min) max = min + 1;
        void Draw(bool cpu, string color)
        {
            Point? previous = null;
            var pen = new Pen(Brush.Parse(color), 2);
            foreach (var p in points)
            {
                var pair = DashboardSeries.Select(p, Metric); var value = cpu ? pair.Cpu : pair.Gpu;
                if (value is not { } n || !double.IsFinite(n)) { previous = null; continue; }
                double x = (p.At - begin).TotalSeconds / (end - begin).TotalSeconds * w;
                double y = h - Math.Clamp((n - min) / (max - min), 0, 1) * h;
                var next = new Point(x, y);
                if (previous is { } prev) context.DrawLine(pen, prev, next);
                previous = next;
            }
        }
        Draw(true, "#818CF8"); Draw(false, "#2DD4BF");
    }
}
