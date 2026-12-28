using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace ResetExplode;

public partial class App : Application
{
    // Uma única instância: abrir o NEXUS de novo só traz a janela que já está aberta para a frente.
    private static Mutex? _single;
    private static System.IO.FileStream? _verified;
    internal static bool InstallPending => _verified!=null;

    // Retain the read lock from the final hash check until ShellExecute.
    internal static void ScheduleInstall(System.IO.FileStream verified) => _verified=verified;

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        _single?.Dispose();
        if (_verified is not { } file) return;
        using (file)
        {
            try
            {
                using var started=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file.Name) {
                    WorkingDirectory=System.IO.Path.GetDirectoryName(file.Name)!, UseShellExecute=true, Verb="runas", Arguments="/NEXUSREOPEN=1"
                }) ?? throw new System.IO.IOException();
            }
            catch
            {
                MessageBox.Show("Instalação cancelada ou bloqueada pelo Windows. Reabra o Nexus para tentar novamente.", "Nexus");
            }
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string? cls, string title);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);

    protected override void OnStartup(StartupEventArgs e)
    {
        // A instância elevada aguarda a anterior encerrar para obter o mutex próprio do Nexus.
        if (e.Args.Length == 2 && e.Args[0] == "--nexus-wait-parent" && int.TryParse(e.Args[1], out int parent) && parent > 0)
        {
            try { using var process = System.Diagnostics.Process.GetProcessById(parent); process.WaitForExit(10000); }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
        }
        bool first;
        try { _single = new Mutex(true, @"Local\Nexus.Wpf.SingleInstance", out first); }
        catch (UnauthorizedAccessException) { first = false; } // criado por outra instância com outro nível de permissão

        if (!first)
        {
            IntPtr h = FindWindow(null, "Nexus");
            if (h != IntPtr.Zero)
            {
                if (IsIconic(h)) ShowWindow(h, 9); // SW_RESTORE
                SetForegroundWindow(h);
            }
            Shutdown();
            return;
        }
        base.OnStartup(e);
        new MainWindow().Show();
    }
}
