using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace ResetExplode;

internal static class WingetHealth
{
    internal static string? Restriction(bool found,bool elevated) => !found ? "Alias WinGet ausente" :
        elevated ? "Abra o Nexus sem elevação" : null;
    internal static string? RestrictionNow => Restriction(AppInstaller.WingetAvailable,SensorMonitor.IsElevated);
    internal static string Clean(string value) => Regex.Replace(value,@"\x1B\[[0-?]*[ -/]*[@-~]","",
        RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(300)).Replace('\r','\n');
    internal static string Describe(string id,int code,string output)
    {
        if(code!=0) return State(code,output,id);
        var clean=Clean(output);
        var value=id switch
        {
            "versão" => Regex.Match(clean,@"\bv\d+\.\d+\.\d+\b").Value,
            "fontes" => string.Join(", ",clean.Split('\n').Select(line=>
                Regex.Match(line.Trim(),@"^([\w.-]+)\s+https?://").Groups[1].Value).Where(x=>x.Length>0)),
            _=>State(code,clean,id)
        };
        return value.Length==0?"Resposta inconclusiva":value;
    }

    internal static string State(int code,string output,string id) => unchecked((uint)code) switch
    {
        0 when Software.Parse(output).Any(x=>x.Id.Equals(id,StringComparison.OrdinalIgnoreCase)) => "Disponível",
        0 => "Resposta inconclusiva",
        0x8A150014 => "Não localizado",
        0x8A150045 or 0x8A15000F or 0x8A150012 or 0x8A150015 => "Fonte indisponível",
        0x800704EC or 0x8A15003A => "Restrito por política",
        _ => "Falha de consulta"
    };

    internal static async Task<string> Lookup(string id,CancellationToken token)
    {
        if(!Software.Known(id)) return "Operação não suportada";
        if(RestrictionNow is string block) return block;
        try
        {
            var r=await Software.Run(["search","--id",id,"--exact"],token);
            var version=Software.Parse(r.Output).FirstOrDefault(x=>x.Id.Equals(id,StringComparison.OrdinalIgnoreCase)).Version;
            return State(r.Code,r.Output,id)+(r.Code==0 && version!=null ? " · "+version : $" · 0x{r.Code:X8}");
        }
        catch(TimeoutException){return "Tempo esgotado";}
        catch(OperationCanceledException){throw;}
        catch(Exception e){JournalLog.Write("winget",e.GetType().Name,true);return "Falha de consulta";}
    }

    internal static async Task<string> Diagnose(CancellationToken token)
    {
        var sb=new StringBuilder();
        string path=AppInstaller.WingetPath;
        sb.AppendLine($"Alias do perfil · {path}\nExiste · {File.Exists(path)} · Administrador · {SensorMonitor.IsElevated}");
        if(RestrictionNow is string block) { JournalLog.Write("winget",block,true); return sb.AppendLine(block).ToString(); }
        foreach(string id in new[]{"versão","fontes","Valve.Steam","Google.Chrome","Discord.Discord"})
        {
            string[] args=id switch {
                "versão"=>["--version"], "fontes"=>["source","list","--disable-interactivity"],
                _=>["search","--id",id,"--exact","--source","winget","--disable-interactivity"] };
            var sw=Stopwatch.StartNew();
            try
            {
                var r=await Software.Run(args,token,raw:true);
                string status=Describe(id,r.Code,r.Output);
                sb.AppendLine($"{id} · {status} · 0x{r.Code:X8} · {sw.ElapsedMilliseconds} ms");
            }
            catch(OperationCanceledException) { throw; }
            catch(Exception ex)
            {
                string reason=ex is TimeoutException?"Tempo esgotado":ex.GetType().Name;
                sb.AppendLine($"{id} · {reason} · {sw.ElapsedMilliseconds} ms");
                JournalLog.Write("winget",reason,true);
            }
        }
        return sb.ToString();
    }
}

public partial class MainWindow
{
    private void OpenDiagnostics(object? sender,RoutedEventArgs e)
    {
        using var cancel=new CancellationTokenSource();
        var host=new Window { Owner=this, Width=780, Height=550,Title="Diagnósticos do Nexus",
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Card,Foreground=Foreground };
        var panel=new DockPanel{Margin=new Thickness(16)};
        var top=new WrapPanel();
        DockPanel.SetDock(top,Dock.Top);
        panel.Children.Add(top);
        var module=new ComboBox { ItemsSource=new[]{"Todos","nexus","sensors","stress","benchmark","winget","operations","updater"},SelectedIndex=0,Width=120 };
        var level=new ComboBox { ItemsSource=new[]{"Todos","INFO","ERRO"},SelectedIndex=0,Width=90 };
        top.Children.Add(module); top.Children.Add(level);
        var output=new TextBox { IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,AcceptsReturn=true };
        var path=new TextBlock{Text=JournalLog.Folder+" · nexus.log · "+(JournalLog.Failure??"até 500 eventos"),Margin=new Thickness(0,8,0,8),Foreground=Foreground};
        DockPanel.SetDock(path,Dock.Top); panel.Children.Add(path);
        panel.Children.Add(output);
        async Task Refresh(bool clear=false)
        {
            var m=module.SelectedItem.ToString()!;
            var l=level.SelectedItem.ToString()!;
            output.Text=await Task.Run(()=>JournalLog.Review(m,l,clear));
            output.ScrollToEnd();
        }
        void ButtonFor(string label, Func<Task> action)
        {
            var b=new Button { Content=label,Style=(Style)FindResource("OutlineButton"),Padding=new Thickness(9,5,9,5),Margin=new Thickness(3) };
            b.Click+=async (_,_)=>{
                top.IsEnabled=false;
                try { await action(); }
                catch(Exception ex){output.Text="Falha · "+ex.GetType().Name;}
                finally {top.IsEnabled=true;}
            };
            top.Children.Add(b);
        }
        ButtonFor("Ler logs",()=>Refresh());
        ButtonFor("Diagnosticar WinGet",async ()=>{ output.Text="Consultando…"; output.Text=await WingetHealth.Diagnose(cancel.Token); });
        ButtonFor("Copiar",()=>{Clipboard.SetText(output.Text);return Task.CompletedTask;});
        ButtonFor("Exportar",async ()=>{
            var save=new Microsoft.Win32.SaveFileDialog{FileName="Nexus-diagnostico.txt",Filter="Texto|*.txt"};
            if(save.ShowDialog(host)!=true)return;
            await using var file=new FileStream(save.FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            await file.WriteAsync(Encoding.UTF8.GetBytes(output.Text));
        });
        ButtonFor("Limpar",async ()=>{
            if(MessageBox.Show(host,"Excluir os dois arquivos de log do Nexus neste perfil?","Confirmar",MessageBoxButton.YesNo)==MessageBoxResult.Yes) await Refresh(true);
        });
        host.Loaded+=async (_,_)=>{try{await Refresh();}catch(Exception ex){output.Text=ex.GetType().Name;}};
        host.Closed+=(_,_)=>cancel.Cancel();
        host.Content=panel;
        host.ShowDialog();
    }
}
