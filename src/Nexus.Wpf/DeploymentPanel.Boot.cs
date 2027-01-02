using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace ResetExplode;

public partial class DeploymentPanel
{
    string? isoPath;
    long topology;
    bool inventoryRequested,refreshing;
    CancellationTokenSource? mediaStop;
    BootInput? planned;
    MediaConsent? consent;
    internal bool Running=>mediaStop!=null||Busy.Visibility==Visibility.Visible;
    internal void Home()=>Show(0);
    internal void OpenMedia()
    {
        if(Running)return;
        MediaMode.SelectedIndex=0;
        Show(7);
    }
    void PreparePage()
    {
        if(MediaMode.SelectedIndex<0)MediaMode.SelectedIndex=1;
        ResetPlan();
        DescribeMode();
    }
    void DescribeMode()=>MediaChoices.Text=MediaMode.SelectedIndex==1
        ?profile+" · "+Describe(Plan()):"Somente arquivos da Microsoft. Instalação interativa.";
    void ResetPlan()
    {
        planned=null;
        consent=null;
        WriteButton.IsEnabled=false;
        Challenge.Clear();
        PlanText.Text="Confira a ISO, o SHA-256 oficial, o destino e o modo antes de analisar.";
    }
    void InvalidateText(object sender,TextChangedEventArgs e)=>ResetPlan();
    void ConfirmChanged(object sender,TextChangedEventArgs e)
    {
        if(WriteButton!=null)WriteButton.IsEnabled=false;
    }
    void TargetChanged(object sender,SelectionChangedEventArgs e)
    {
        if(WriteButton==null)return;
        ResetPlan();
        if(ClusterPlans!=null)ClusterPlans.ItemsSource=null;
        TargetDetails.Text=Targets.SelectedItem is UsbTarget u
            ?u.Describe()+"\n"+(u.Block(int.MaxValue)??"Verificação preliminar. Confira a identidade antes de prosseguir.")
            :"Nenhum destino escolhido. Conecte um pendrive vazio e atualize.";
        DescribeMode();
    }
    internal async void TopologyChanged()
    {
        long generation=Interlocked.Increment(ref topology);
        if(!inventoryRequested)return;
        mediaStop?.Cancel();
        Targets.ItemsSource=null;
        ResetPlan();
        TargetDetails.Text="Dispositivos alterados. Confirme o destino novamente.";
        await Task.Delay(750);
        if(generation==topology&&!Running&&current==7&&IsVisible)await Refresh();
    }
    async void RefreshTargets(object sender,RoutedEventArgs e)=>await Refresh();
    async Task Refresh()
    {
        if(Running||refreshing)return;
        refreshing=inventoryRequested=true;
        long generation=topology;
        Targets.ItemsSource=null;
        ResetPlan();
        TargetDetails.Text="Consultando o Windows Storage…";
        RefreshUsb.IsEnabled=false;
        try
        {
            var devices=await BootStorage.Discover();
            if(generation!=topology)return;
            Targets.ItemsSource=devices;
            Targets.SelectedIndex=-1;
            TargetDetails.Text=devices.Length==0?"Nenhum disco USB identificado.":"Selecione o USB e confira modelo, série e capacidade.";
        }
        catch(Exception ex){TargetDetails.Text=ex.Message;}
        finally{refreshing=false;RefreshUsb.IsEnabled=true;}
    }

    static string? Dropped(DragEventArgs e)=>e.Data.GetData(DataFormats.FileDrop) is string[] {Length:1} paths&&
        paths[0].EndsWith(".iso",StringComparison.OrdinalIgnoreCase)?paths[0]:null;
    void DragIso(object sender,DragEventArgs e)
    {
        e.Effects=!Running&&Dropped(e)!=null?DragDropEffects.Copy:DragDropEffects.None;
        e.Handled=true;
    }
    async void DropIso(object sender,DragEventArgs e)
    {
        e.Handled=true;
        if(!Running&&Dropped(e) is string path)await InspectSource(path);
    }
    async void LoadFamilies(object sender,RoutedEventArgs e)
    {
        if(Families.ItemsSource!=null||!Families.IsEnabled)return;
        Families.IsEnabled=false;
        try
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(10));
            Families.ItemsSource=await RufusProbe.Families(timeout.Token);
            Families.SelectedIndex=0;
        }
        catch(Exception ex){FamilyInfo.Text=ex.Message;}
        finally{Families.IsEnabled=true;}
    }
    void FamilyChanged(object sender,SelectionChangedEventArgs e)
    {
        ClusterPlans.ItemsSource=null;
        if(Families.SelectedItem is RufusProbe.Family f)
            FamilyInfo.Text=$"{f.Schemes} · {f.Firmware}\n{f.Formats}";
    }

    async void LoadClusters(object sender,RoutedEventArgs e)
    {
        ClusterPlans.ItemsSource=null;
        if(Targets.SelectedItem is not UsbTarget usb||usb.Block(int.MaxValue)!=null||
           Families.SelectedItem is not RufusProbe.Family family)
        {
            FamilyInfo.Text="Escolha um modo e um USB removível elegível no inventário.";
            return;
        }
        long generation=topology;
        using var timer=new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            var rules=await RufusProbe.Clusters(usb.Size,usb.LogicalSectorSize,timer.Token);
            if(generation!=topology||!ReferenceEquals(usb,Targets.SelectedItem)||!ReferenceEquals(family,Families.SelectedItem))return;
            var formats=family.Formats.Split(", ");
            var rows=rules.Where(rule=>formats.Contains(rule.Format)).SelectMany(rule=>rule.Allowed.OrderByDescending(v=>v==rule.Default)
                .Select(v=>rule.Format+" · "+(v==1?"padrão do sistema":v+" bytes"+(v==rule.Default?" (padrão)":"")))).ToArray();
            ClusterPlans.ItemsSource=rows;
            ClusterPlans.SelectedIndex=0;
            FamilyInfo.Text=$"{family.Schemes} · {family.Firmware} · setor {usb.LogicalSectorSize} B · "+(rows.Length==0?"sem opção compatível":"somente simulação de geometria");
        }
        catch(Exception ex){FamilyInfo.Text=ex.Message;}
    }
    async void NativeMedia(object sender,RoutedEventArgs e)
    {
        if(Running||refreshing)return;
        if(SessionActive||Images.SelectedItem!=null||Editor.Text.Length==0)
        {
            TransferLabel.Text="Gere a prévia de um projeto sem sessão avançada e sem edição fixa para a ISO de teste.";
            return;
        }
        var from=new Microsoft.Win32.OpenFileDialog{Filter="ISO autorizada|*.iso"};
        if(from.ShowDialog()!=true||MessageBox.Show($"Extrair {from.FileName} e incluir a resposta do projeto {profile} na pasta temporária do runner? Use só dados de teste.",
            "Nexus · mídia virtual",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        using var stop=new CancellationTokenSource();
        mediaStop=stop;
        LockMedia(true);
        ResetPlan();
        TransferBar.IsIndeterminate=true;
        try
        {
            var plan=Plan();
            var preview=Editor.Text;
            var path=from.FileName;
            var status=new Progress<string>(step=>{if(mediaStop==stop)TransferLabel.Text=step;});
            var output=await Task.Run(()=>VirtualMedia.Assemble(path,plan,preview,status,stop.Token));
            TransferLabel.Text="Estrutura e resposta verificadas em "+output+" · sem teste de inicialização.";
        }
        catch(OperationCanceledException){TransferLabel.Text="Montagem cancelada ou tempo esgotado.";}
        catch(IOException ex){TransferLabel.Text=ex.Message;}
        catch(InvalidDataException ex){TransferLabel.Text=ex.Message;}
        catch(Exception){TransferLabel.Text="Falha na montagem. Confira as permissões e o projeto.";}
        finally {mediaStop=null;LockMedia(false);TransferBar.IsIndeterminate=false;}
    }

    async void NativeCopy(object sender,RoutedEventArgs e)
    {
        if(Running||refreshing)return;
        var from=new Microsoft.Win32.OpenFileDialog{Filter="Imagem bruta|*.img"};
        var to=new Microsoft.Win32.SaveFileDialog{Filter="Novo arquivo IMG|*.img",DefaultExt=".img"};
        if(from.ShowDialog()!=true||to.ShowDialog()!=true)return;
        if(MessageBox.Show($"Copiar {from.FileName} para {to.FileName} em modo DD? O conteúdo será preservado sem incluir XML ou substituir arquivos.",
            "Nexus · Rufus",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        using var stop=new CancellationTokenSource();
        mediaStop=stop;
        LockMedia(true);
        ResetPlan();
        TransferBar.Value=0;
        TransferBar.IsIndeterminate=false;
        TransferLabel.Text="Cópia DD e conferência SHA-256…";
        try {
            await RufusProbe.CopyImage(from.FileName,to.FileName,new Progress<double>(x=>TransferBar.Value=x),stop.Token);
            TransferLabel.Text="Arquivo criado e SHA-256 conferido. Inicialização não verificada.";
        }
        catch(OperationCanceledException){TransferLabel.Text="Cópia cancelada ou tempo esgotado.";}
        catch(Exception ex){TransferLabel.Text=ex.Message;}
        finally {mediaStop=null;LockMedia(false);}
    }
    async void NativeRead(object sender,RoutedEventArgs e)
    {
        if(Running||refreshing)return;
        var dialog=new Microsoft.Win32.OpenFileDialog {Filter="Imagens locais|*.iso;*.img;*.gz;*.zip;*.xz;*.bz2;*.lzma;*.zst;*.Z;*.vtsi"};
        if(dialog.ShowDialog()!=true)return;
        using var stop=new CancellationTokenSource();
        mediaStop=stop;
        LockMedia(true);
        ResetPlan();
        TransferBar.IsIndeterminate=true;
        var digest=Expected.Text.Trim();
        bool windows=digest.Length!=0&&Path.GetExtension(dialog.FileName).Equals(".iso",StringComparison.OrdinalIgnoreCase);
        TransferLabel.Text=windows?"Conferindo SHA-256 antes da leitura Rufus…":"Rufus · lendo em modo isolado…";
        try
        {
            var result=windows?await RufusProbe.InspectWindows(dialog.FileName,digest,stop.Token):
                await RufusProbe.Inspect(dialog.FileName,stop.Token);
            PlanText.Text=Path.GetFileName(dialog.FileName)+"\n"+string.Join("\n",new[]{"MD5","SHA-1","SHA-256","SHA-512"}.Zip(result.Digests,(k,v)=>k+"  "+v))+
                "\nArquivos reconhecidos · "+string.Join(", ",result.Entries.Keys)+
                (result.Report==null?"":"\n"+result.Report)+
                (result.Marker is bool m?"\nMarcador no setor de 512 bytes · "+(m?"presente":"ausente"):"")+
                (result.HasAnswer?"\nResposta já presente. Integração bloqueada para evitar conflito.":"");
            TransferLabel.Text=windows?"SHA-256 informado confere. EFI x64, BOOTMGR e imagem Windows detectados. Apenas leitura, sem validação de assinatura.":
                "Inspeção concluída. Os hashes não comprovam autenticidade ou boot.";
        }
        catch(OperationCanceledException){TransferLabel.Text="Leitura cancelada ou tempo esgotado.";}
        catch(Exception ex){TransferLabel.Text=ex.Message;}
        finally{mediaStop=null;LockMedia(false);TransferBar.IsIndeterminate=false;}
    }
    void OfficialIso(object sender,RoutedEventArgs e)=>Run(()=>Process.Start(
        new ProcessStartInfo("https://www.microsoft.com/software-download/windows11"){UseShellExecute=true}));

    BootInput Input()
    {
        if(isoPath==null)throw new InvalidDataException("Selecione a ISO.");
        if(Targets.SelectedItem is not UsbTarget usb)throw new InvalidDataException("Selecione o pendrive.");
        if(usb.Block(int.MaxValue) is string error)throw new InvalidDataException(error);
        bool custom=MediaMode.SelectedIndex==1;
        if(custom&&ReadSession() is { } local&&(local.PE!=null||local.OneSignIn||local.Activation!=""||local.SetupKey!=""||local.Policy!=""||local.Guest!=""||local.ConfigurationSet||local.DisableWpbt))
            throw new InvalidDataException("Esta sessão está restrita à exportação para VM. Não transfira para USB.");
        var xml=custom?Xml():null;
        if(xml!=null)AnswerFile.Validate(Editor.Text,xml);
        return new(isoPath,Expected.Text.Trim(),usb,xml,custom?Provisioning.Script(Plan()):"",
            custom?profile:"Padrão",topology,custom?Images.SelectedItem as SetupImage:null);
    }
    void LockMedia(bool value)
    {
        MediaMode.IsEnabled=Targets.IsEnabled=MediaSource.IsEnabled=RefreshUsb.IsEnabled=
            Challenge.IsEnabled=PlanButton.IsEnabled=Steps.IsEnabled=Back.IsEnabled=!value;
        AbortMedia.IsEnabled=value;
        WriteButton.IsEnabled=false;
    }
    async void PlanBoot(object sender,RoutedEventArgs e)=>await ExecuteMedia(false);
    async void WriteBoot(object sender,RoutedEventArgs e)=>await ExecuteMedia(true);
    void CancelMedia(object sender,RoutedEventArgs e)
    {
        mediaStop?.Cancel();
        TransferLabel.Text="Cancelando após a operação em curso…";
    }
    sealed class LimitedProgress(Action<Transfer> receive):IProgress<Transfer>
    {
        readonly Stopwatch watch=Stopwatch.StartNew();
        string stage="";
        public void Report(Transfer t)
        {
            if(t.Stage==stage&&watch.ElapsedMilliseconds<125&&t.Done!=t.Total)return;
            stage=t.Stage;watch.Restart();receive(t);
        }
    }
    async Task ExecuteMedia(bool write)
    {
        if(Running||refreshing)return;
        var timer=Stopwatch.StartNew();
        BootInput? attempt=null;
        string outcome="Interrompida";
        try
        {
            var input=Input();
            var authorization=write?consent:null;
            var answer=Challenge.Text;
            if(write)
            {
                if(authorization==null||planned!=input||authorization.Challenge!=answer)
                    throw new InvalidDataException("Plano expirado. Analise novamente.");
                if(input.Xml!=null&&!Approve(Plan())){ResetPlan();return;}
                if(MessageBox.Show("Gravar arquivos no dispositivo abaixo? Não o remova durante a cópia. Falhas podem deixar uma mídia incompleta.\n\n"+
                    input.Usb.Describe()+"\n"+Path.GetFileName(input.Iso)+" · "+input.Mode+
                    "\nUEFI x64 · FAT32 existente · sem formatação","Nexus Boot Creator",MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes){ResetPlan();return;}
                if(input!=planned||input!=Input())throw new IOException("Seleção alterada durante a confirmação.");
                attempt=input;
            }
            ResetPlan();
            using var stop=new CancellationTokenSource();
            mediaStop=stop;
            LockMedia(true);
            TransferBar.IsIndeterminate=true;
            PlanText.Text="Conferindo a identidade da origem e do destino…";
            TransferLabel.Text="Aguarde a análise.";
            var phase=new Stopwatch();
            long phaseTotal=0;
            var progress=new LimitedProgress(t=>Dispatcher.InvokeAsync(()=>{
                if(mediaStop!=stop||stop.IsCancellationRequested)return;
                TransferBar.IsIndeterminate=t.Total==0;
                var pct=t.Total==0?0:100d*t.Done/t.Total;
                TransferBar.Value=pct;
                if(phaseTotal!=t.Total){phase.Restart();phaseTotal=t.Total;}
                double rate=t.Done/Math.Max(0.01,phase.Elapsed.TotalSeconds)/1048576d;
                double seconds=(t.Total-t.Done)/1048576d/rate;
                string estimate=phase.Elapsed.TotalSeconds>=3&&seconds is >0 and <86400
                    ?$" · restante da etapa ≈ {TimeSpan.FromSeconds(seconds):hh\\:mm\\:ss}":"";
                TransferLabel.Text=t.Total==0?t.Stage:
                    $"{t.Stage} · {pct:N1}% · {t.Done/1048576d:N1} / {t.Total/1048576d:N1} MiB · {rate:N1} MiB/s · {t.Files} arquivos · {timer.Elapsed:hh\\:mm\\:ss}{estimate}";
            }));
            var preview=await Task.Run(()=>BootEngine.Run(input,authorization,answer,()=>Interlocked.Read(ref topology),progress,stop.Token));
            stop.Token.ThrowIfCancellationRequested();
            if(input.Epoch!=topology)throw new IOException("Dispositivos alterados.");
            if(!write)
            {
                PlanText.Text=preview.Details+"\n"+input.Usb.Describe()+"\nSomente análise. Gravação bloqueada até homologação.";
                TransferLabel.Text="Plano conferido. Nenhum arquivo gravado no USB.";
                TransferBar.Value=0;
            }
            else
            {
                outcome="Cópia verificada";
                Targets.ItemsSource=null;
                TransferBar.Value=100;
                TransferLabel.Text=outcome+" · "+timer.Elapsed.ToString(@"hh\:mm\:ss");
                PlanText.Text=preview.Details+"\nArquivos relidos e conferidos. Boot ainda sem homologação. Ejete pelo Windows e valide em ambiente isolado.";
            }
        }
        catch(Exception ex)
        {
            ResetPlan();
            outcome=ex is OperationCanceledException?"Cancelada":ex.GetType().Name;
            TransferLabel.Text=write?"Não concluído. Não use uma mídia parcial.":"Plano não aprovado.";
            PlanText.Text=ex is OperationCanceledException?"Operação cancelada ou dispositivo alterado.":ex.Message;
            TransferBar.Value=0;
        }
        finally
        {
            mediaStop=null;
            LockMedia(false);
            TransferBar.IsIndeterminate=false;
            if(attempt!=null)Record(attempt,outcome,timer.Elapsed);
        }
    }
    static string HistoryPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nexus","media.jsonl");
    void Record(BootInput input,string outcome,TimeSpan elapsed)
    {
        try
        {
            var path=HistoryPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var entry=new{date=DateTimeOffset.UtcNow,version=typeof(DeploymentPanel).Assembly.GetName().Version?.ToString(),
                source="ISO",expectedSha256=input.Expected,profile=input.Mode,usbBytes=input.Usb.Size,
                scheme=input.Usb.Scheme,strategy="UEFI x64 FAT32",result=outcome,seconds=(int)elapsed.TotalSeconds};
            File.AppendAllText(path,JsonSerializer.Serialize(entry)+Environment.NewLine);
            ReadHistory();
        }
        catch(Exception){TransferLabel.Text+=" · Histórico indisponível.";}
    }
    void ReadHistory()=>MediaHistory.Text=File.Exists(HistoryPath)?string.Join(Environment.NewLine,File.ReadLines(HistoryPath).TakeLast(100)):"";
    void LoadMediaHistory(object sender,RoutedEventArgs e)=>Run(ReadHistory);
    void ExportMediaHistory(object sender,RoutedEventArgs e)=>Run(()=>{ReadHistory();Save("BootCreator.jsonl",MediaHistory.Text);});
    void ClearMediaHistory(object sender,RoutedEventArgs e)=>Run(()=>{
        if(MessageBox.Show("Limpar histórico local das mídias?","Nexus",MessageBoxButton.YesNo,MessageBoxImage.Question,
            MessageBoxResult.No)==MessageBoxResult.Yes){File.Delete(HistoryPath);ReadHistory();}
    });
}
