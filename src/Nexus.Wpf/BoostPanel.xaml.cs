using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ResetExplode;

public partial class MainWindow
{
    BoostPanel? boost;
    int boostTick;
    void OpenBoost(bool gaming=false)
    {
        if (boost==null)
        {
            boost=new BoostPanel(()=>TestRunning || AnyBenchRunning || _optimizing,()=>NavLauncher.IsChecked=true);

            Closing+=(_,args)=>{
                if (boost.Busy || boost.Armed)
                {
                    args.Cancel=true;
                    MessageBox.Show(this,"Conclua ou cancele a operação e encerre a sessão do Nexus Boost antes de sair.","Nexus");
                }
            };
        }
        var host=gaming ? GameBoostHost : (StackPanel)PageOptimize.Content;
        if(boost.Parent!=host)
        {
            (boost.Parent as Panel)?.Children.Remove(boost);
            host.Children.Insert(0,boost);
        }
        boost.Visit(_settings.CustomGames);
        boost.Navigate(gaming);
    }
}

public partial class BoostPanel : UserControl
{
    readonly Func<bool> blocked;
    readonly Action library;
    readonly BoostPower power=new(WindowsTweaks.PowerCfg);
    readonly Queue<double> values=new();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(3)};
    BoostHistory? state;
    CancellationTokenSource? operation;
    CleanReport? preview;
    DateTime cutoff;
    string? game;
    Process? running;
    string? plan;
    bool reduce;
    public bool Armed=>game!=null;
    public bool Busy=>operation!=null;
    public bool ReducedMonitoring=>running!=null && reduce;

    internal BoostPanel(Func<bool> blocked,Action library)
    {
        InitializeComponent();
        this.blocked=blocked;
        this.library=library;
        foreach(var area in CleanArea.Catalog()) Areas.Children.Add(new CheckBox{Content=area.Name,Tag=area,Margin=new Thickness(0,3,0,3)});
        Plans.ItemsSource=BoostPower.Plans.Keys.ToList();
        GamePlan.ItemsSource=BoostPower.Plans.Keys.Skip(2).ToList();
        Profiles.ItemsSource=new[]{"Padrão","Gaming","Desempenho máximo","Personalizado"};
        Profiles.SelectionChanged+=(_,_)=>{
            int i=Profiles.SelectedIndex;
            if(i<0) return;
            var options=GameOptions.For(i);
            Reduced.IsChecked=options.Reduced;
            SessionPower.IsChecked=options.SwitchPlan;
            GamePlan.SelectedIndex=options.Index;
            Reduced.IsEnabled=SessionPower.IsEnabled=GamePlan.IsEnabled=i==3;
        };
        Profiles.SelectedIndex=1;
        Delay.ItemsSource=Enumerable.Range(0,4);
        Speed.ItemsSource=Enumerable.Range(0,32);
        Recent.Checked+=InvalidateScan;
        Recent.Unchecked+=InvalidateScan;
        timer.Tick+=(_,_)=>Watch();
        Guarded(()=>{state=BoostHistory.Load(); RefreshHistory();});
    }

    internal void Visit(List<CustomGame> games)
    {
        Games.ItemsSource=games.ToArray();
        Sample();
    }
    internal void Sample()
    {
        var m=BoostMemory.Read();
        Metrics.Text=m.ToString();
        if (!double.IsFinite(m.Percent)) return;
        values.Enqueue(m.Percent);
        if (values.Count>60) values.Dequeue();
        Graph.Points=new System.Windows.Media.PointCollection(values.Select((v,i)=>new Point(i*10,100-v)));
    }
    void Guarded(Action action)
    {
        try { action(); }
        catch(Exception ex) { Result.Text="Não concluído · "+ex.Message; }
    }
    BoostHistory Log=>state??throw new IOException("Histórico indisponível. Alterações bloqueadas.");
    bool Confirm(string message)
    {
        if (blocked() || Busy || Armed) throw new InvalidOperationException("Finalize a carga, sessão ou operação atual.");
        _=Log;
        return MessageBox.Show(Window.GetWindow(this),message,"Nexus Boost",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    }
    void Record(string message)
    {
        Result.Text=message;
        Log.Note(message);
        Log.Save();
        RefreshHistory();
    }
    void RefreshHistory()
    {
        History.Text=string.Join(Environment.NewLine,Log.Events);
        Changes.ItemsSource=Log.Pending.AsEnumerable().Reverse().ToArray();
        Changes.SelectedIndex=Log.Pending.Count>0?0:-1;
        LastTrim.Text=Log.Events.FirstOrDefault(e=>e.Contains("· RAM ·"))??"Sem otimização de RAM registrada.";
    }
    internal void Navigate(bool gaming)
    {
        BoostHeading.Text=gaming?"GAME BOOST":"NEXUS BOOST";
        if(!Busy) SelectSection(gaming?3:0);
    }
    void Tab(object sender,RoutedEventArgs e)=>SelectSection(int.Parse((string)((Button)sender).Tag));
    void SelectSection(int index)=>Guarded(()=>{

        for(int i=0;i<Sections.Children.Count;i++) Sections.Children[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
        if(index==5) RefreshHistory();
        if(index==2) PowerStatus(this,new RoutedEventArgs());
        if(index==3) { ReadPreferences(); Delay.SelectedIndex=int.Parse(BoostKeys.Get(false)); Speed.SelectedIndex=int.Parse(BoostKeys.Get(true)); }
    });
    void ShowTargets(BoostTarget[] apps,BoostTarget[] selected)
    {
        Targets.Children.Clear();
        foreach(var app in apps)
            Targets.Children.Add(new CheckBox{Content=app.ToString(),Tag=app,Margin=new Thickness(0,4,0,4),
                IsChecked=selected.Any(x=>x.Id==app.Id && x.Born==app.Born && x.Path==app.Path)});
    }
    BoostTarget[] Selection()=>Targets.Children.OfType<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(BoostTarget)x.Tag).ToArray();
    async void Discover(object sender,RoutedEventArgs e)=>await Work(async ct=>{
        if(SensorMonitor.IsElevated) throw new InvalidOperationException("Use a sessão comum para identificar os aplicativos.");
        var apps=await Task.Run(()=>BoostMemory.List().ToArray(),ct);
        ShowTargets(apps,Selection());
        Result.Text=apps.Length==0?"Nenhuma janela elegível reconhecida.":"Selecione apenas aplicativos inativos.";
    });
    internal static string Reduction(long delta) => delta>0?"Redução residente "+RamSample.Mb(delta):
        "Redução residente 0 MiB"+(delta<0?$" · aumento {RamSample.Mb(-delta)}":"");
    async void Trim(object sender,RoutedEventArgs e)
    {
        try
        {
            var selected=Selection();
            if(selected.Length==0)
            {
                if(SensorMonitor.IsElevated) { Result.Text="Execute sem administrador para buscar aplicativos."; return; }
                await Work(async ct=>{
                    var apps=await Task.Run(()=>BoostMemory.List().ToArray(),ct);
                    ShowTargets(apps,[]);
                    Record("RAM · 0 MiB · "+(apps.Length==0?"nenhum processo elegível encontrado":"marque um aplicativo e confirme a limpeza"));
                });
                return;
            }
            if(!Confirm("Reduzir memória residente? Pode aumentar as falhas de página.\n"+string.Join("\n",selected.Select(x=>x.ToString())))) return;
            await Work(async ct=>{
                var before=BoostMemory.Read();
                if(before.Total<=0) throw new IOException("Métrica indisponível");
                long delta=0;
                int skipped=0,done=0;
                var details=new List<string>();
                Progress.IsIndeterminate=false;
                Progress.Maximum=selected.Length;
                Progress.Value=0;
                foreach(var app in selected)
                {
                    if(ct.IsCancellationRequested || blocked()) break;
                    try
                    {
                        long diff=await Task.Run(()=>BoostMemory.Trim(app));
                        delta+=diff;
                        details.Add($"PID {app.Id} · {Reduction(diff)}");
                    }
                    catch(Exception ex)
                    {
                        skipped++;
                        details.Add($"PID {app.Id} · ignorado · {ex.Message}");
                    }
                    Progress.Value=++done;
                }
                var after=BoostMemory.Read();
                Sample();
                ShowTargets(await Task.Run(()=>BoostMemory.List().ToArray()),selected);
                Record($"RAM · {Reduction(delta)} · processados {done-skipped} · ignorados {skipped} · pendentes {selected.Length-done} · disponível "+
                    (after.Total>0?$"{RamSample.Mb(before.Free)} → {RamSample.Mb(after.Free)} · variação {RamSample.Mb(after.Free-before.Free)}":"leitura final indisponível")+
                    "\n"+string.Join("\n",details));
            });
        }
        catch(Exception ex) { Result.Text=ex.Message; }
    }
    void InvalidateScan(object sender,RoutedEventArgs e)
    {
        preview=null;
        foreach(var box in Categories) { box.IsChecked=false; box.Content=((CleanArea)box.Tag).Name; }
        Result.Text="Critério alterado. Analise novamente.";
    }
    void Cancel(object sender,RoutedEventArgs e)=>operation?.Cancel();
    async Task Work(Func<CancellationToken,Task> work)
    {
        if (Busy || blocked() || Armed) { Result.Text="Operação em andamento."; return; }
        operation=new();
        Sections.IsEnabled=false;
        Progress.Visibility=CancelButton.Visibility=Visibility.Visible;
        try { await work(operation.Token); }
        catch(Exception ex) { Result.Text=ex.Message; }
        finally
        {
            operation.Dispose();
            operation=null;
            Sections.IsEnabled=true;
            Progress.Visibility=CancelButton.Visibility=Visibility.Collapsed;
        }
    }
    IEnumerable<CheckBox> Categories=>Areas.Children.OfType<CheckBox>();
    async void Scan(object sender,RoutedEventArgs e)=>await Work(Analyze);
    async Task Analyze(CancellationToken ct)
    {
        preview=null;
        Progress.IsIndeterminate=true;
        cutoff=DateTime.UtcNow.AddDays(Recent.IsChecked==true?0:-7);
        var areas=Categories.Select(c=>(CleanArea)c.Tag).ToArray();
        var progress=new Progress<int>(i=>Result.Text=$"{i} entradas verificadas");
        var r=await Task.Run(()=>BoostStorage.Scan(areas,cutoff,ct,progress));
        Skipped.Text=string.Join("\n",r.Skips);
        foreach(var box in Categories)
        {
            var area=(CleanArea)box.Tag;
            var files=r.Items.Where(x=>x.Area==area).ToArray();
            box.IsChecked=false;
            box.IsEnabled=!r.Cancelled && files.Length>0;
            box.Content=$"{area.Name} · {files.Length} arquivos · {RamSample.Mb(files.Sum(x=>x.Size))}";
        }
        if (!r.Cancelled) preview=r;
        Result.Text=r.Cancelled?"Análise cancelada":$"{r.Items.Count} arquivos · {RamSample.Mb(r.Bytes)} · ignorados {r.Ignored}";
    }
    void All(object sender,RoutedEventArgs e)
    {
        foreach(var box in Categories) box.IsChecked=preview!=null && box.IsEnabled;
    }
    static long? Space(string[] drives)
    {
        try { return drives.Sum(d=>new DriveInfo(d).AvailableFreeSpace); } catch { return null; }
    }
    async void Clean(object sender,RoutedEventArgs e)
    {
        try
        {
            if(preview==null) throw new InvalidOperationException("Analise os arquivos primeiro.");
            var areas=Categories.Where(c=>c.IsChecked==true).Select(c=>(CleanArea)c.Tag).ToArray();
            var items=preview.Items.Where(x=>areas.Contains(x.Area)).ToArray();
            if(items.Length==0) { Result.Text="Marque ao menos uma categoria com arquivos elegíveis."; return; }
            if(!Confirm($"Excluir definitivamente {items.Length} arquivos · {RamSample.Mb(items.Sum(x=>x.Size))}?\n"+
                string.Join("\n",areas.Select(x=>x.Name))+(areas.Any(x=>x.Name.StartsWith("Shaders"))?"\nShaders podem causar travamentos na recompilação.":""))) return;
            await Work(async ct=>{
                preview=null;
                Progress.IsIndeterminate=false;
                Progress.Maximum=items.Length;
                Progress.Value=0;
                var progress=new Progress<int>(n=>{ if(!Progress.IsIndeterminate && Busy) Progress.Value=n; });
                var drives=items.Select(x=>Path.GetPathRoot(x.File)!).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var before=Space(drives);
                var r=await Task.Run(()=>BoostStorage.Remove(items,cutoff,ct,progress));
                Skipped.Text=string.Join("\n",r.Skips);
                foreach(var box in Categories) { box.IsChecked=false; box.Content=((CleanArea)box.Tag).Name; }
                Record($"{(r.Cancelled?"Cancelada":"Limpeza")} · {r.Items.Count} removidos · {RamSample.Mb(r.Bytes)} · variação livre {RamSample.Mb(Space(drives)-before)} · ignorados {r.Ignored}");
                if(!ct.IsCancellationRequested)
                {
                    var summary=Result.Text;
                    await Analyze(ct);
                    Result.Text=summary+"\nNova análise · "+Result.Text;
                    Skipped.Text=string.Join("\n",r.Skips)+"\n"+Skipped.Text;
                }
            });
        }
        catch(Exception ex) { Result.Text=ex.Message; }
    }
    [DllImport("shell32",CharSet=CharSet.Unicode)] static extern int SHEmptyRecycleBinW(nint owner,string? root,uint flags);
    void Bin(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(!Confirm("Excluir definitivamente todo o conteúdo da Lixeira em todas as unidades, incluindo possíveis documentos pessoais?")) return;
        int hr=SHEmptyRecycleBinW(new System.Windows.Interop.WindowInteropHelper(Window.GetWindow(this)).Handle,null,0);
        Record(hr==0?"Lixeira esvaziada":$"Lixeira · cancelado ou incompleto ({hr:X8})");
    });


    void AdvancedRead(object sender,RoutedEventArgs e)=>Guarded(()=>{
        AdvancedStatus.Text=BoostAdvanced.Delivery();
        foreach(var name in new[]{"SysMain","WSearch","NTFS"})
        {
            try { AdvancedStatus.Text+=$"\n{name} · "+(name=="NTFS"?BoostAdvanced.Access():BoostAdvanced.Status(name)); }
            catch(Exception ex) { AdvancedStatus.Text+=$"\n{name} · {ex.Message}"; }
        }
    });
    void Advanced(object sender,RoutedEventArgs e)=>Guarded(()=>{
        string name=(string)((Button)sender).Tag;
        if(!SensorMonitor.IsElevated) throw new InvalidOperationException("Exige administrador e autorização local.");
        if(name=="NTFS")
        {
            string old=BoostAdvanced.Access();
            if(old is not ("0" or "1")) throw new InvalidOperationException("Controle automático preservado.");
            string next=old=="0"?"1":"0";
            if(!Confirm($"Último acesso NTFS · {old} → {next} em todos os volumes. Pode afetar backups e auditoria. Reinicialização possível.")) return;
            var first=true;
            Log.Apply(name,next,()=>{
                var value=BoostAdvanced.Access();
                if(first && value!=old) throw new InvalidOperationException("Estado alterado");
                first=false;
                return value;
            },BoostAdvanced.SetAccess,Log.Save);
        }
        else
        {
            string old=BoostAdvanced.Status(name);
            string next=old.Split('/')[0] switch {
                "Running"=>old.Replace("Running/","Stopped/"),
                "Stopped"=>old.Replace("Stopped/","Running/"),
                _=>throw new InvalidOperationException("Estado transitório")
            };
            if(!Confirm($"{name} · {old} → {next}. Pode afetar pesquisas ou carregamento de aplicativos. Manter inicialização atual?")) return;
            var first=true;
            Log.Apply(name,next,()=>{
                var value=BoostAdvanced.Status(name);
                if(first && value!=old) throw new InvalidOperationException("Estado alterado");
                first=false;
                return value;
            },v=>BoostAdvanced.SetStatus(name,v),Log.Save);
        }
        AdvancedRead(sender,e);
        RefreshHistory();
        Result.Text="Estado verificado · "+name;
    });

    int powerRevision;
    async void PowerStatus(object sender,RoutedEventArgs e)
    {
        int revision=++powerRevision;
        try
        {
            var snapshot=await Task.Run(()=>(power.Description(),power.List()));
            if(revision!=powerRevision) return;
            Active.Text="Ativo · "+snapshot.Item1;
            var previous=Plans.SelectedItem;
            Plans.ItemsSource=BoostPower.Choices(snapshot.Item2);
            if(previous!=null) Plans.SelectedItem=previous;
        }
        catch(Exception ex) { if(revision==powerRevision) Active.Text=ex.Message; }
    }
    void ApplyPlan(string choice)
    {
        ++powerRevision;
        var id=power.Resolve(choice,Log,Log.Save);
        Log.Apply("Energia",id.ToString(),power.Active,power.Activate,Log.Save);
        string description=power.Description();
        Active.Text="Ativo · "+description;
        if(BoostPower.Id(description)!=id) throw new IOException("O plano mudou após a solicitação.");
        Result.Text="Plano confirmado · "+description;
        RefreshHistory();
    }
    void ActivatePlan(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(Plans.SelectedItem is not string choice) { Result.Text="Escolha um plano antes de ativar."; return; }
        if(Confirm($"Ativar {choice}? Ultimate e Nexus Gaming poderão criar um plano persistente. Consumo e temperatura podem aumentar."))
            ApplyPlan(choice);
    });
    Guid Managed=>Log.Gaming??throw new InvalidOperationException("Nexus Gaming indisponível");
    void Cores(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(!Confirm($"CPMinCores atual {power.Parking(Managed)}%. Aplicar 100% na tomada apenas ao Nexus Gaming? Pode aumentar temperatura e consumo.")) return;
        Log.Apply("Núcleos","100",()=>power.Parking(Managed),v=>power.SetParking(Managed,v),Log.Save);
        Record("CPMinCores · 100% na tomada");
    });
    void Keys(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(!Confirm($"Aplicar atraso {Delay.SelectedIndex} e velocidade {Speed.SelectedIndex} à repetição do teclado?")) return;
        Log.Apply("Atraso",Delay.SelectedIndex.ToString(),()=>BoostKeys.Get(false),x=>BoostKeys.Set(false,x),Log.Save);
        Log.Apply("Velocidade",Speed.SelectedIndex.ToString(),()=>BoostKeys.Get(true),x=>BoostKeys.Set(true,x),Log.Save);
        Record("Repetição de teclas confirmada");
    });
    void Restore(BoostChange c)
    {
        switch(c.Key)
        {
            case "Energia": Log.Restore(c,power.Active,power.Activate,Log.Save); Active.Text=power.Description(); break;
            case "Núcleos": Log.Restore(c,()=>power.Parking(Managed),v=>power.SetParking(Managed,v),Log.Save); break;
            case "Atraso": case "Velocidade":
                bool speed=c.Key=="Velocidade";
                Log.Restore(c,()=>BoostKeys.Get(speed),x=>BoostKeys.Set(speed,x),Log.Save); break;
            case string adapter when adapter.StartsWith("Rede/",StringComparison.Ordinal):
                var id=Guid.Parse(adapter[5..]);
                if(!Confirm("Restaurar suspensão seletiva do adaptador "+id+"? Pode interromper a rede. Não prossiga em sessão remota ou VPN.")) throw new InvalidOperationException("Rede preservada");
                Log.Restore(c,()=>BoostWindows.Adapter(id),v=>BoostWindows.Adapter(id,v),Log.Save);
                break;
            case "Entrega":
                Log.Restore(c,LocalDelivery.Read,LocalDelivery.Write,Log.Save); break;
            case string preference when preference.StartsWith("Preferência/",StringComparison.Ordinal):
                var option=GamePreference.For(preference["Preferência/".Length..]);
                Log.Restore(c,option.Read,option.Write,Log.Save); break;
            case string dns when dns.StartsWith("DNS/",StringComparison.Ordinal):
                Guid network=Guid.Parse(dns[4..]);
                if(!Confirm("Restaurar DNS IPv4 da interface "+network+"? Pode interromper conexões. Não continue em VPN.")) throw new IOException("DNS preservado.");
                Log.Restore(c,()=>BoostDns.Read(network),value=>BoostDns.Set(network,value),Log.Save); break;
            case "NTFS": Log.Restore(c,BoostAdvanced.Access,BoostAdvanced.SetAccess,Log.Save); break;
            case "SysMain": case "WSearch":
                Log.Restore(c,()=>BoostAdvanced.Status(c.Key),v=>BoostAdvanced.SetStatus(c.Key,v),Log.Save); break;
            case string key when key.StartsWith("Prioridade/",StringComparison.Ordinal):
                Log.Restore(c,()=>BoostMemory.Priority(key) is string status && status!="Ended"?status:c.Before,
                    v=>BoostMemory.Priority(key,v),Log.Save);
                break;
            default: throw new InvalidDataException();
        }
        RefreshHistory();
        Result.Text="Restaurado · "+c.Key;
    }
    void RestorePlan(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(Log.Pending.LastOrDefault(x=>x.Key=="Energia") is {} c && Confirm("Voltar a "+c.Before+"?")) Restore(c);
    });
    void Undo(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(Changes.SelectedItem is BoostChange c && Confirm($"Restaurar {c.Key} para {c.Before}?")) Restore(c);
    });
    void UndoAll(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(!Confirm($"Restaurar {Log.Pending.Count} alterações reversíveis do Boost, da mais recente à mais antiga?")) return;
        var failures=new List<string>();
        foreach(var c in Log.Pending.AsEnumerable().Reverse().ToArray())
        {
            try { Restore(c); }
            catch(Exception ex) { failures.Add(c.Key+" · "+ex.Message); }
        }
        Record(failures.Count==0?"Restauração concluída":"Pendências · "+string.Join("\n",failures));
    });

    string OptionId(CheckBox box)=>box==Pref1 ? "GPU/"+(Games.SelectedItem as CustomGame)?.Exe : (string)box.Tag;
    void GameChanged(object sender,SelectionChangedEventArgs e)
    {
        if(Pref4!=null) ReadPreferences();
    }
    void ReadPreferences()
    {
        foreach(var (box,label) in new[]{(Pref0,PrefState0),(Pref1,PrefState1),(Pref2,PrefState2),(Pref3,PrefState3),(Pref4,PrefState4)})
        {
            try
            {
                bool? enabled;
                if(box==Pref4)
                {
                    enabled=LocalDelivery.Read()=="HTTP";
                    box.IsEnabled=enabled==false || Log.Pending.Any(x=>x.Key=="Entrega");
                }
                else
                {
                    var option=GamePreference.For(OptionId(box));
                    enabled=option.Enabled(option.Read());
                    box.IsEnabled=true;
                }
                box.IsChecked=enabled==true;
                label.Text=enabled switch {true=>"Configurado · ligado",false=>"Configurado · desligado",_=>"Padrão do Windows"};
                if(box==Pref4 && enabled==false) label.Text="Sem política local de bloqueio";
            }
            catch(Exception ex) { box.IsEnabled=false; box.IsChecked=false; label.Text=ex.Message; }
        }
    }
    void TogglePreference(object sender,RoutedEventArgs e)
    {
        var box=(CheckBox)sender;
        try
        {
            bool enable=box.IsChecked==true;
            if(box==Pref4)
            {
                if(!Confirm("Alterar política local de entrega? O compartilhamento P2P pode mudar. Downloads oficiais permanecem habilitados.")) return;
                if(enable) Log.Apply("Entrega","HTTP",LocalDelivery.Read,LocalDelivery.Write,Log.Save,"Sem política");
                else Restore(Log.Pending.Last(x=>x.Key=="Entrega"));
            }
            else
            {
                var option=GamePreference.For(OptionId(box));
                if(box==Pref1 && !File.Exists(option.ValueName)) throw new IOException("Executável ausente.");
                var before=option.Read();
                var next=option.Change(before,enable);
                if(!Confirm($"{option.Id} · {(enable?"ativar":"desativar")}? Confirme após reabrir o jogo.")) return;
                Log.Apply("Preferência/"+option.Id,next,option.Read,option.Write,Log.Save,before);
            }
            Record("Preferência verificada · "+OptionId(box));
        }
        catch(Exception ex) { Result.Text="Não concluído · "+ex.Message; }
        finally { ReadPreferences(); }
    }
    void ChangeDns(object sender,RoutedEventArgs e)=>Guarded(()=>{
        Guid id=AdapterId;
        string original=BoostDns.Read(id),value=(string)((Button)sender).Tag;
        if(!Confirm($"{((NetworkInterface)Adapters.SelectedItem).Name} · DNS IPv4 {original} → {value}. O provedor receberá consultas. Não prossiga em VPN, acesso remoto ou rede gerenciada.")) return;
        Log.Apply("DNS/"+id,value,()=>BoostDns.Read(id),v=>BoostDns.Set(id,v),Log.Save,original);
        Record("DNS IPv4 confirmado · "+value);
        Network(sender,e);
    });
    void RestoreDns(object sender,RoutedEventArgs e)=>Guarded(()=>{
        string name="DNS/"+AdapterId;
        Restore(Log.Pending.LastOrDefault(x=>x.Key==name)??throw new IOException("Sem alteração para esta interface."));
        Network(sender,e);
    });
    void Library(object sender,RoutedEventArgs e)=>library();
    void SettingsPage(object sender,RoutedEventArgs e)=>Guarded(()=>{
        string page=(string)((Button)sender).Tag;
        if(page is "display-advancedgraphics" or "gaming-gamemode" or "gaming-gamedvr" or "delivery-optimization")
            Process.Start(new ProcessStartInfo("ms-settings:"+page){UseShellExecute=true});
    });
    Guid AdapterId => Adapters.SelectedItem is NetworkInterface n ? Guid.Parse(n.Id) :
        throw new InvalidOperationException("Consulte as interfaces e selecione uma rede física.");
    void AdapterRead(object sender,RoutedEventArgs e)=>Guarded(()=>Result.Text="Suspensão seletiva · "+BoostWindows.Adapter(AdapterId));
    void AdapterChange(object sender,RoutedEventArgs e)=>Guarded(()=>{
        var id=AdapterId;
        var old=BoostWindows.Adapter(id);
        var next=old=="Enabled"?"Disabled":"Enabled";
        if(!Confirm($"Suspensão seletiva de {((NetworkInterface)Adapters.SelectedItem).Name} · {old} → {next}.\nA rede pode reiniciar. Prossiga apenas no console físico sem VPN ou acesso remoto.")) return;
        Log.Apply("Rede/"+id,next,()=>BoostWindows.Adapter(id),v=>BoostWindows.Adapter(id,v),Log.Save,old);
        Record("Suspensão seletiva confirmada · "+next);
    });
    void Delivery(object sender,RoutedEventArgs e)=>Guarded(()=>{
        long size=BoostWindows.DeliveryCache(false);
        if(size==0) { Result.Text="Sem cache de entrega reportado."; return; }
        if(!Confirm($"Cache de Otimização de Entrega · {RamSample.Mb(size)} informados pelo Windows. Excluir conteúdo não fixado? Sem restauração. Pode haver novos downloads.")) return;
        BoostWindows.DeliveryCache(true);
        Record("Limpeza de cache de entrega aceita pelo Windows. Confira novamente após a atualização dos contadores.");
    });

    void Network(object sender,RoutedEventArgs e)=>Guarded(()=>{
        Adapters.ItemsSource=NetworkInterface.GetAllNetworkInterfaces().Where(BoostWindows.IsPhysicalCandidate).ToList();
        DnsList.Text=string.Join("\n",NetworkInterface.GetAllNetworkInterfaces()
            .Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback)
            .Select(n=>$"{n.Name} · {n.NetworkInterfaceType} · {string.Join(", ",n.GetIPProperties().DnsAddresses.Select(x=>x.ToString()))}"));
        if(DnsList.Text=="") DnsList.Text="Nenhuma interface ativa detectada.";
    });

    readonly List<BoostChange> sessionChanges=new();
    bool elevateGame;
    BoostTarget[] lower=[];
    void ChangePriority(string key,BoostTarget? target)
    {
        if(BoostMemory.Priority(key)!="Normal") throw new InvalidOperationException("Prioridade já alterada.");
        Log.Apply(key,target==null?"AboveNormal":"BelowNormal",()=>BoostMemory.Priority(key),
            v=>BoostMemory.Priority(key,v,target,game),Log.Save,"Normal");
    }
    void Arm(object sender,RoutedEventArgs e)=>Guarded(()=>{
        if(Profiles.SelectedIndex==0) { UndoAll(sender,e); return; }
        if(Games.SelectedItem is not CustomGame g || !Path.IsPathFullyQualified(g.Exe) ||
           !g.Exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) || !File.Exists(g.Exe))
            throw new InvalidOperationException("Adicione um executável na Biblioteca e selecione o jogo.");
        string? choice=SessionPower.IsChecked==true ? (string)GamePlan.SelectedItem : null;
        var selected=BackgroundPriority.IsChecked==true ? Targets.Children.OfType<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(BoostTarget)x.Tag).ToArray() : Array.Empty<BoostTarget>();
        if(BackgroundPriority.IsChecked==true && selected.Length==0) throw new InvalidOperationException("Selecione os aplicativos na aba RAM.");
        if(!Confirm($"Elevar prioridade do jogo · {GamePriority.IsChecked}\nReduzir · {string.Join(", ",selected.Select(x=>x.ToString()))}\n{g.Exe}\nPlano · {choice??"manter"}\nMonitoramento reduzido · {Reduced.IsChecked}\nAutorizar até o primeiro encerramento? Um plano criado permanecerá disponível. Pode aumentar consumo e temperatura.")) return;
        lower=selected;
        elevateGame=GamePriority.IsChecked==true;
        game=g.Exe;
        plan=choice;
        reduce=Reduced.IsChecked==true;
        SessionStatus.Text="Aguardando · "+game;
        timer.Start();
    });
    void Watch()
    {
        try
        {
            if(running!=null) { if(running.HasExited) End(); return; }
            if(game==null || Busy || blocked()) return;
            using var self=Process.GetCurrentProcess();
            foreach(var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(game)))
            {
                try
                {
                    if(running==null && p.SessionId==self.SessionId && p.Id!=self.Id &&
                        game.Equals(p.MainModule?.FileName,StringComparison.OrdinalIgnoreCase)) running=p;
                }
                catch { }
                if(p!=running) p.Dispose();
            }
            if(running==null) return;
            if(running.HasExited) { End(); return; }
            if(elevateGame && running.MainWindowHandle==0) { running.Dispose(); running=null; return; }
            int count=Log.Pending.Count;
            try
            {
                if(plan!=null) ApplyPlan(plan);
                if(elevateGame) ChangePriority(BoostMemory.PriorityKey(running.Id,running.StartTime.ToFileTime(),true),null);
                foreach(var target in lower)
                    ChangePriority(BoostMemory.PriorityKey(target.Id,target.Born,false),target);
            }
            finally { sessionChanges.AddRange(Log.Pending.Skip(count)); }
            SessionStatus.Text="Sessão ativa · "+game;
        }
        catch(Exception ex) { Guarded(End); Result.Text="Sessão interrompida · "+ex.Message+" · confira o histórico."; }
    }
    void End()
    {
        timer.Stop();
        game=null;
        running?.Dispose();
        running=null;
        SessionStatus.Text="Sessão encerrada";
        var failed=new List<string>();
        foreach(var c in sessionChanges.AsEnumerable().Reverse())
        {
            try { Restore(c); } catch(Exception ex) { failed.Add(c.Key+" · "+ex.Message); }
        }
        sessionChanges.Clear();
        if(failed.Count>0) Record("Restauração pendente · "+string.Join("\n",failed));
    }
    void Stop(object sender,RoutedEventArgs e)=>Guarded(End);
}
