using Nexus.Core;
using Nexus.Platform;
using Xunit;
namespace Nexus.Tests;
public sealed class CoreTests
{
    [Fact] public void MemoryParserUsesKibibytesAndRejectsMalformed() { Assert.Equal(4096UL, SystemInventory.ParseMemory(new[] { "MemTotal: 4 kB" }, "MemTotal:")); Assert.Null(SystemInventory.ParseMemory(new[] { "MemTotal: 4 MB" }, "MemTotal:")); }
    [Fact] public void CpuParserIncludesIowaitInIdleAndExcludesGuest() { var x = SystemInventory.ParseCpu("cpu 10 2 3 40 5 1 2 3 999 999\n"); Assert.NotNull(x); Assert.Equal(45UL, x.Value.Idle); Assert.Equal(66UL, x.Value.Total); }
    [Fact] public void MissingMemoryIsNotAHealthPass() { var s = Sample(null, null); Assert.Contains(Diagnosis.Evaluate(s), f => f.Severity == "Desconhecido"); }
    [Fact] public void LowMemoryProducesWarning() { Assert.Contains(Diagnosis.Evaluate(Sample(1000, 50)), f => f.Severity == "Atenção"); }
    [Fact] public void HtmlEscapesOperatingSystem() { Assert.DoesNotContain("<script>", Report.Html(Sample(100,50) with { OperatingSystem = "<script>" })); }
    private static Snapshot Sample(ulong? total, ulong? free) { var t = DateTimeOffset.UtcNow; return new("Test OS", "x64", 4, new(total,"test","fixture",t), new(free,"test","fixture",t), new(null,"test","fixture",t), t); }
}
