using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ResetExplode;
public partial class MainWindow
{
    private void About_Click(object sender, RoutedEventArgs e)
    {
        var content = new StackPanel { Margin = new Thickness(24) };
        content.Children.Add(new Image { Source = (ImageSource)FindResource("NexusLogo"), Width = 38, Height = 38, HorizontalAlignment = HorizontalAlignment.Left });
        content.Children.Add(new TextBlock { Text = "NEXUS", FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("Accent") });
        content.Children.Add(new TextBlock { Text = $"Windows x64 · v{typeof(App).Assembly.GetName().Version?.ToString(3)}", Margin = new Thickness(0, 6, 0, 14) });
        content.Children.Add(new TextBlock { Text = "Monitoramento e diagnóstico de hardware para Windows.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        content.Children.Add(new TextBlock
        {
            Text = "Criado e desenvolvido por Gustavo Stelzer",
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16)
        });
        content.Children.Add(new TextBlock { Text = "Licenças e avisos de terceiros estão disponíveis na pasta de licenças distribuída com o Nexus. Drivers de terceiros não estão incluídos nesta versão.", TextWrapping = TextWrapping.Wrap });
        new Window { Title = "Sobre o Nexus", Owner = this, Width = 510, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = content, Background = (Brush)FindResource("Bg"), Foreground = (Brush)FindResource("Fg") }.ShowDialog();
    }
    private void Elevate_Click(object sender, RoutedEventArgs e)
    {
        if (SensorMonitor.IsElevated) { MessageBox.Show(this, "O Nexus já está aberto como administrador.", "Nexus"); return; }
        if (_winCts != null || _optimizing || _launchCts != null || TestRunning || AnyBenchRunning || _ocRunning || _drvBusy || _makerBusy || _appsBusy)
        { MessageBox.Show(this, "Encerre as operações em andamento antes de reabrir.", "Nexus"); return; }
        if (MessageBox.Show(this, "Reabrir o Nexus como administrador? O Windows solicitará confirmação. Salve seu trabalho antes de continuar.", "Elevação opcional", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            string exe = Environment.ProcessPath ?? throw new InvalidOperationException("Executável não identificado.");
            var process = Process.Start(new ProcessStartInfo(exe, $"--nexus-wait-parent {Environment.ProcessId}") { UseShellExecute = true, Verb = "runas" });
            if (process is not null) Close();
        }
        catch (System.ComponentModel.Win32Exception ex) { MessageBox.Show(this, "Não foi possível elevar: " + ex.Message, "Nexus"); }
        catch (InvalidOperationException ex) { MessageBox.Show(this, ex.Message, "Nexus"); }
    }
}
