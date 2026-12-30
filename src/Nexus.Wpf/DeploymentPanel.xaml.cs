using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ResetExplode;

public partial class DeploymentPanel:UserControl
{
    static readonly string[] Labels=["Visão geral","Imagem","Instalação","Aplicativos","Editor XML","Validação","Exportação","Boot Creator"];
    static readonly string[] Icons=["\uE80F","\uE7F1","\uE713","\uE71D","\uE943","\uE9D5","\uE74E","\uE88E"];
    static readonly string[] Titles=["Escolha seu perfil","Imagem do Windows","Configurar o Windows","Aplicativos e Debloat","Editor XML","Verificar compatibilidade","Revisão e exportação","Nexus Boot Creator"];
    static readonly string[] Help=[
        "Escolha um ponto de partida. Todos os perfis são editáveis.",
        "Analise uma ISO, WIM, ESD ou SWM compatível ou deixe a seleção para o Setup.",
        "Defina a identidade, a região e as preferências do primeiro acesso.",
        "Escolha os programas e revise a fila opcional do computador de destino.",
        "autounattend.xml   /   UTF-8   /   x64",
        "A conferência local não substitui o teste com a imagem escolhida.",
        "Confira o projeto antes de gravar os arquivos.",
        "Somente análise · gravação física bloqueada."];
    static readonly string[] Symbols=["\uE7FC","\uE9E9"];
    static readonly string[] Descriptions=["Steam, Discord, Visual C++ x64, extensões e Modo de Jogo. Escolha a GPU do destino.","Região brasileira e instalação interativa. Sem aplicativos, remoções ou otimizações adicionais."];
    string profile="Personalizado";
    int current;
    public DeploymentPanel()
    {
        InitializeComponent();
#if RUFUS_LAB
        InspectNative.Visibility=Visibility.Visible;
#endif
        InitTarget();
        for(int i=0;i<Labels.Length;i++)
        {
            var row=new DockPanel();
            var icon=Glyph(Icons[i],15);
            icon.Margin=new Thickness(0,0,9,0);
            row.Children.Add(icon);
            row.Children.Add(new TextBlock{Text=Labels[i],TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center});
            var b=new Button{Tag=i,Content=row,Style=(Style)FindResource("Tile"),Padding=new Thickness(10,10,6,10),Margin=new Thickness(0,0,0,4)};
            b.Click+=Navigate;
            System.Windows.Automation.AutomationProperties.SetAutomationId(b,"Deploy"+i);
            System.Windows.Automation.AutomationProperties.SetName(b,Labels[i]);
            Steps.Children.Add(b);
        }
        SizeChanged+=(_,_)=>{
            Rail.Width=ActualWidth<630?136:158;
            Cards.Columns=ActualWidth<560?1:2;
        };
        DataObject.AddCopyingHandler(Editor,(_,e)=>{if(SessionActive)e.CancelCommand();});
        DataObject.AddCopyingHandler(SessionRows,(_,e)=>e.CancelCommand());
        Editor.SelectionChanged+=(_,_)=>UpdatePosition();
        Editor.TextChanged+=(_,_)=>{
            Numbers.Text=string.Join("\n",Enumerable.Range(1,1+Editor.Text.Count(c=>c=='\n')));
            Syntax.Inlines.Clear();
            ColorPreview.IsExpanded=false;
            UpdatePosition();
        };
        Editor.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((_,e)=>Gutter.ScrollToVerticalOffset(e.VerticalOffset)));
        DrawCards();
        Show(0);
    }
    void UpdatePosition()=>Position.Text="Linha "+(1+Editor.Text.AsSpan(0,Math.Clamp(Editor.CaretIndex,0,Editor.Text.Length)).Count('\n'));
    TextBlock Glyph(string text,int size)=>new(){Text=text,FontFamily=(System.Windows.Media.FontFamily)FindResource("Icons"),FontSize=size,VerticalAlignment=VerticalAlignment.Center};
    void DrawCards()
    {
        ProfileName.Text=profile;
        Cards.Children.Clear();
        for(int i=0;i<SetupPlan.Visible.Length;i++)
        {
            var name=SetupPlan.Visible[i];
            bool active=profile==name;
            var stack=new StackPanel();
            var top=new DockPanel();
            var symbol=Glyph(Symbols[i],19);
            symbol.SetResourceReference(ForegroundProperty,"Accent");
            var badge=new Border{Child=symbol,Padding=new Thickness(8),CornerRadius=new CornerRadius(10)};
            badge.SetResourceReference(BackgroundProperty,active?"Card":"Selected");
            top.Children.Add(badge);
            var state=Glyph(active?"\uE73E":"\uECCA",16);
            state.HorizontalAlignment=HorizontalAlignment.Right;
            state.SetResourceReference(ForegroundProperty,active?"Accent":"Faint");
            top.Children.Add(state);
            stack.Children.Add(top);
            stack.Children.Add(new TextBlock{Text=name,FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,14,0,0),TextWrapping=TextWrapping.Wrap});
            stack.Children.Add(new TextBlock{Text=Descriptions[i],Style=(Style)FindResource("Hint"),FontSize=12});
            var button=new Button{Content=stack,Margin=new Thickness(5),Style=(Style)FindResource("Tile"),ToolTip="Aplicar "+name};
            if(active)
            {
                button.SetResourceReference(BackgroundProperty,"Selected");
                button.SetResourceReference(BorderBrushProperty,"Accent");
            }
            System.Windows.Automation.AutomationProperties.SetAutomationId(button,"Preset"+i);
            System.Windows.Automation.AutomationProperties.SetName(button,name+(active?" selecionado":""));
            button.Click+=(_,_)=>Run(()=>Apply(SetupPlan.Preset(name),true));
            Cards.Children.Add(button);
        }
    }
    void Highlight(object sender,RoutedEventArgs e)
    {
        Syntax.Inlines.Clear();
        if(Editor.Text.Length>40000){ Syntax.Text="Prévia limitada a 40 mil caracteres.";return; }
        foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(Editor.Text,"<[^>]*>|[^<]+|<"))
        {
            var run=new System.Windows.Documents.Run(m.Value);
            run.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty,m.Value.StartsWith('<')?"Accent":"Fg");
            Syntax.Inlines.Add(run);
        }
    }
    void Advance(object sender,RoutedEventArgs e)=>Show(current+1);
    void Previous(object sender,RoutedEventArgs e)=>Show(current-1);
    void Review()
    {
        var p=Plan();
        var options=new List<string>();
        if(p.Brazil) options.Add($"WinPE {p.Target.Setup} · Windows {p.Target.Display} · Região {p.Target.Locale} · {p.Target.Input} · {p.Target.Zone}");
        if(p.Privacy) options.Add("Sem ajustes expressos");
        if(p.Extensions) options.Add("Extensões visíveis");
        if(p.Hidden) options.Add("Arquivos ocultos visíveis");
        if(p.LongPaths) options.Add("Caminhos longos");
        Summary.Text=$"{profile}   /   {Details.Text}\n{(p.Host==""?"Nome automático":p.Host)}   ·   {(p.Organization==""?"Sem organização":p.Organization)}\nDisco manual · confirme as opções de conta e rede\n{string.Join("\n",options)}\nAplicativos · {p.Apps.Length}     Debloat · {p.Debloat.Length}\n"+Describe(p);
        try
        {
            AnswerFile.Validate(Editor.Text,Xml());
            ReviewState.Text="XML consistente com o projeto";
            ReviewState.SetResourceReference(ForegroundProperty,"Good");
        }
        catch(Exception)
        {
            ReviewState.Text="Gere ou confira a prévia no editor antes de exportar.";
            ReviewState.SetResourceReference(ForegroundProperty,"Warn");
        }
    }
    void DrawImage(SetupImage? image)
    {
        Facts.Children.Clear();
        foreach(var (label,value) in new[]{("WINDOWS",image?.Release),("BUILD",image?.Version),("EDIÇÃO",image?.Edition),("ARQUITETURA",image?.Architecture=="9"?"x64":image?.Architecture)})
        {
            var stack=new StackPanel();
            stack.Children.Add(new TextBlock{Text=label,Style=(Style)FindResource("Label")});
            stack.Children.Add(new TextBlock{Text=value??"—",FontSize=16,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
            Facts.Children.Add(new Border{Style=(Style)FindResource("Box"),Child=stack,Margin=new Thickness(4)});
        }
        Compatibility.Text=DeploymentMatrix.Describe(image).Split('\n')[0]+" · Sem homologação em VM.";
    }
    IEnumerable<CheckBox> Apps=>Programs.Children.OfType<CheckBox>();
    void Populate()
    {
        if(Apps.Any()) return;
        foreach(var id in SetupPlan.Optional.Where(x=>AppPolicy.Title(x)!=null))
            RemoveApps.Children.Add(new CheckBox{Margin=new Thickness(0,3,0,5),Content=AppPolicy.Title(id),Tag=id});
        foreach(var app in AppInstaller.Catalog())
        {
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            var image=new Image{Width=18,Height=18,Margin=new Thickness(0,0,6,0)};
            line.Children.Add(image);
            line.Children.Add(new TextBlock{Text=app.Category+" · "+app.Name,TextWrapping=TextWrapping.Wrap,MaxWidth=240});
            var box=new CheckBox{Margin=new Thickness(0,3,0,5),Content=line,Tag=app.WingetId,ToolTip=app.Description};
            Programs.Children.Add(box);
            _=Logo(image,app.WingetId);
        }
    }
    void Filter(object sender,TextChangedEventArgs e)
    {
        foreach(var app in Apps) app.Visibility=(((TextBlock)((StackPanel)app.Content).Children[1]).Text).Contains(Search.Text,StringComparison.OrdinalIgnoreCase)?Visibility.Visible:Visibility.Collapsed;
    }
    void Show(int index)
    {
        if(index<0||index>=Labels.Length) return;
        if(Running)return;
        if(index!=7) ResetPlan();
        if(index==7) PreparePage();
        current=index;
        Heading.Text=Titles[index];
        Subtitle.Text=Help[index];
        Counter.Text=$"ETAPA {index+1:00}   /   08";
        Progress.Value=index+1;
        Back.Visibility=index==0?Visibility.Collapsed:Visibility.Visible;
        Next.Visibility=index==7?Visibility.Collapsed:Visibility.Visible;
        Next.Content=index==6?"Criar pendrive bootável": "Avançar   →";
        Result.Text="";
        if(index==1) DrawImage(Images.SelectedItem as SetupImage);
        if(index==6) Review();
        Dispatcher.InvokeAsync(()=>Counter.BringIntoView());
        if(index==3) Populate();
        if(index==5) Matrix.Text=DeploymentMatrix.Describe(Images.SelectedItem as SetupImage);
        for(int i=0;i<Pages.Children.Count;i++)
        {
            Pages.Children[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
            var button=(Button)Steps.Children[i];
            button.SetResourceReference(BackgroundProperty,i==index?"Selected":"Bg");
            button.SetResourceReference(ForegroundProperty,i==index?"Accent":"Fg");
        }
        if(index==4) { QueueReview.IsExpanded=false; QueuePreview.Clear(); }
        if(index==4 && !SessionActive && Editor.Text.Length==0 && !Plan().Target.Queue) Run(()=>Editor.Text=Xml());
    }
    void Navigate(object sender,RoutedEventArgs e)=>Show(Convert.ToInt32(((Button)sender).Tag));
    void Run(Action action)
    {
        if(Running)return;
        try { Result.Text=""; action(); }
        catch(Exception ex){Result.Text="Não concluído · "+ex.Message;}
    }
    SetupPlan Plan()=>new(profile,Computer.Text.Trim(),Company.Text.Trim(),Brazil.IsChecked==true,
        Privacy.IsChecked==true,Extensions.IsChecked==true,Hidden.IsChecked==true,LongPaths.IsChecked==true,
        Apps.Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag).Order().ToArray())
        { Target=ReadTarget(), Debloat=RemoveApps.Children.OfType<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag).ToArray() };
    string Xml()
    {
        var image=Images.SelectedItem as SetupImage;
        if(image!=null && ByName.IsChecked==true && Images.Items.Cast<SetupImage>().Count(x=>string.Equals(x.Name,image.Name,StringComparison.OrdinalIgnoreCase))!=1)
            throw new InvalidDataException("Nome de imagem ambíguo.");
        if(!SessionActive)return AnswerFile.Generate(Plan(),image,ByName.IsChecked==true);
        try { return AnswerFile.Generate(Plan(),image,ByName.IsChecked==true,ReadSession()); }
        catch(InvalidDataException){throw;}
        catch(Exception){throw new InvalidDataException("Revise contas, rede, scripts e marcação XML. Verifique duplicatas e o administrador local.");}
    }
    void Apply(SetupPlan plan,bool preset=false)
    {
        if(Running)return;
        plan=plan.Migrate();
        var old=Plan();
        bool changed=SessionActive || Editor.Text.Length>0 || Images.ItemsSource!=null ||
            JsonSerializer.Serialize(old)!=JsonSerializer.Serialize(SetupPlan.Preset(profile) with {Apps=SetupPlan.Preset(profile).Apps.Order().ToArray()});
        if(changed && MessageBox.Show("Substituir o projeto e a prévia atuais?","Nexus",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
        CloseSession();
        Populate();
        profile=plan.Profile; SetTarget(plan.Target); DrawCards();
        Computer.Text=plan.Host; Company.Text=plan.Organization;
        Brazil.IsChecked=plan.Brazil; Privacy.IsChecked=plan.Privacy;
        Extensions.IsChecked=plan.Extensions; Hidden.IsChecked=plan.Hidden; LongPaths.IsChecked=plan.LongPaths;
        foreach(var app in RemoveApps.Children.OfType<CheckBox>()) app.IsChecked=plan.Debloat.Contains((string)app.Tag);
        foreach(var app in Apps) app.IsChecked=plan.Apps.Contains((string)app.Tag);
        isoPath=null; IsoStatus.Text="Nenhuma ISO selecionada."; Expected.Clear();
        Images.ItemsSource=null; ByName.IsChecked=false; Search.Clear(); Editor.Clear(); Show(preset?0:2);
        if(!preset) Result.Text="Projeto carregado. Confira a mídia e gere uma nova prévia.";
    }
    void Save(string name,string value)
    {
        var dialog=new SaveFileDialog{FileName=name,Filter="Arquivo Nexus|*"+Path.GetExtension(name)};
        if(dialog.ShowDialog()!=true) return;
        AnswerFile.Save(dialog.FileName,value);
        Result.Text="Salvo · "+dialog.FileName;
    }
    void SaveSelection(object sender,RoutedEventArgs e)=>Run(()=>{
        var module=(string)((Button)sender).Tag;
        Save("Nexus-"+module+".json",JsonSerializer.Serialize(Plan().Selection(module)));
    });
    void SaveProject(object sender,RoutedEventArgs e)=>Run(()=>{var p=Plan();p.Check();Save("Nexus.json",JsonSerializer.Serialize(p));});
    void LoadProject(object sender,RoutedEventArgs e)=>Run(()=>{
        var d=new OpenFileDialog{Filter="Projeto|*.json"};
        if(d.ShowDialog()==true) Apply(JsonSerializer.Deserialize<SetupPlan>(AnswerFile.Read(d.FileName))??throw new InvalidDataException());
    });
    void Manual(object sender,RoutedEventArgs e)=>Images.ItemsSource=null;
    void ImageChanged(object sender,SelectionChangedEventArgs e)
    {
        if(Details==null || Facts==null || Compatibility==null)return;
        DrawImage(Images.SelectedItem as SetupImage);
        Details.Text=Images.SelectedItem is SetupImage i?$"Windows {i.Release} · {i} · {i.BootDetails} · Instalação não testada":"Seleção manual";
    }
    async void Analyze(object sender,RoutedEventArgs e)
    {
        if(Running)return;
        try
        {
            string path;
            if(((Button)sender).Tag is "folder")
            {
                var d=new OpenFolderDialog();
                if(d.ShowDialog()!=true)return;
                path=d.FolderName;
            }
            else
            {
                var d=new OpenFileDialog{Filter=((Button)sender).Tag is "iso"?"ISO|*.iso":"Mídia Windows|*.iso;*.wim;*.swm;*.esd"};
                if(d.ShowDialog()!=true)return;
                path=d.FileName;
            }
            await InspectSource(path);
        }
        catch(Exception ex){ Result.Text=ex.Message; }
    }
    async Task InspectSource(string path)
    {
        if(Running)return;
        try
        {
            ResetPlan();
            isoPath=null;
            Expected.Clear();
            IsoStatus.Text="Nenhuma ISO selecionada.";
            Images.ItemsSource=null;
            IsEnabled=false; Busy.Visibility=Visibility.Visible; Busy.IsIndeterminate=true;
            Result.Text="Consultando DISM…";
            if(path.EndsWith(".iso",StringComparison.OrdinalIgnoreCase))BootStorage.CheckIso(path);
            var images=await SetupMedia.Scan(path);
            Images.ItemsSource=images;
            if(path.EndsWith(".iso",StringComparison.OrdinalIgnoreCase))
            {
                isoPath=path;
                IsoStatus.Text=Path.GetFileName(path)+"\n"+string.Join("\n",images.Take(6).Select(x=>x.ToString()))+"\n"+images.First().BootDetails;
            }
            Result.Text=$"{images.Length} imagens · Selecione um índice ou mantenha a escolha manual.";
        }
        catch(Exception ex){Result.Text=IsoStatus.Text=ex.Message;}
        finally{IsEnabled=true;Busy.IsIndeterminate=false;Busy.Visibility=Visibility.Collapsed;}
    }
    void Generate(object sender,RoutedEventArgs e)=>Run(()=>{
        if(Editor.Text.Length==0||MessageBox.Show("Substituir a prévia atual?","Nexus",MessageBoxButton.YesNo)==MessageBoxResult.Yes) Editor.Text=Xml();
    });
    void Import(object sender,RoutedEventArgs e)=>Run(()=>{
        var d=new OpenFileDialog{Filter="Resposta|*.xml"};
        if(d.ShowDialog()==true && (Editor.Text.Length==0 || MessageBox.Show("Substituir a prévia atual?","Nexus",MessageBoxButton.YesNo)==MessageBoxResult.Yes)) { var xml=AnswerFile.Parse(AnswerFile.Read(d.FileName)); if(xml.Descendants().Any(x=>x.Name.LocalName is "Password" or "ProductKey" or "Credentials" or "AutoLogon")) throw new InvalidDataException("Remova credenciais antes de importar."); Editor.Text=xml.ToString(); }
    });
    void Format(object sender,RoutedEventArgs e)=>Run(()=>Editor.Text=AnswerFile.Parse(Editor.Text).ToString());
    void Compare(object sender,RoutedEventArgs e)=>Run(()=>{
        var lines=AnswerFile.Parse(Editor.Text).ToString().Split('\n');
        var other=Xml().Split('\n');
        int same=lines.Zip(other).TakeWhile(x=>x.First==x.Second).Count();
        Result.Text=same==Math.Max(lines.Length,other.Length)?"Conteúdo idêntico":"Primeira diferença na linha "+(same+1);
    });
    sealed record ReviewItem(string Label,string Body);
    void ReviewScript(object sender,RoutedEventArgs e)=>Run(()=>{
        var dialog=new OpenFileDialog{Filter="Script|*.cmd;*.ps1;*.reg"};
        if(dialog.ShowDialog()!=true) return;
        if(Scripts.Items.Count>=20||Path.GetExtension(dialog.FileName).ToLowerInvariant() is not (".cmd" or ".ps1" or ".reg"))
            throw new InvalidDataException("Até 20 arquivos CMD, PS1 ou REG.");
        string body=AnswerFile.Read(dialog.FileName);
        if(body.Contains('\0')) throw new InvalidDataException("Use texto UTF-8 ou Unicode com BOM.");
        Scripts.SelectedIndex=Scripts.Items.Add(new ReviewItem($"{Scripts.Items.Count+1} · {Context.Text} · {dialog.SafeFileName}",body));
    });
    void ClearScripts(object sender,RoutedEventArgs e)=>Scripts.Items.Clear();
    void SelectScript(object sender,SelectionChangedEventArgs e)=>ScriptView.Text=(Scripts.SelectedItem as ReviewItem)?.Body??"";
    void Copy(object sender,RoutedEventArgs e)=>Run(()=>{if(SessionActive)throw new InvalidDataException("Cópia desativada na sessão avançada."); Clipboard.SetText(Editor.Text);});
    void FindText(object sender,RoutedEventArgs e)=>Run(()=>{
        int i=Editor.Text.IndexOf(Query.Text,Editor.SelectionStart+Editor.SelectionLength,StringComparison.OrdinalIgnoreCase);
        if(i<0)i=Editor.Text.IndexOf(Query.Text,StringComparison.OrdinalIgnoreCase);
        if(i<0){Result.Text="Nada encontrado";return;}
        Editor.Focus(); Editor.Select(i,Query.Text.Length);Editor.ScrollToLine(Editor.GetLineIndexFromCharacterIndex(i));
    });
    void Check(object sender,RoutedEventArgs e)=>Run(()=>{
        AnswerFile.Validate(Editor.Text,Xml());
        Result.Text="XML corresponde ao projeto · Windows SIM, idioma do WinPE e instalação em VM pendentes.";
    });
    void Export(object sender,RoutedEventArgs e)=>Run(()=>{
        var xml=Xml();AnswerFile.Validate(Editor.Text,xml);
        var d=new OpenFolderDialog();
        if(d.ShowDialog()!=true)return;
        var p=Plan();
        if(!Approve(p)) return;
        if(SessionActive&&MessageBox.Show("Confirma o XML avançado? Ele pode conter senhas recuperáveis e comandos administrativos. Revise as contas, scripts e rede. Proteja e remova as cópias após a instalação.", "Nexus",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        if(MessageBox.Show("Este XML pode conter dados pessoais e scripts que executam com privilégios de sistema no destino. Use apenas em VM descartável e revise antes de compartilhar. Exportar?",
            "Nexus · arquivo de resposta",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        Provisioning.Export(d.FolderName,xml,p);
        MediaMode.SelectedIndex=1;
        Result.Text="Resposta exportada. Valide no Windows SIM. O Boot Creator permite apenas planejamento.";
    });
    void Report(object sender,RoutedEventArgs e)=>Run(()=>Save("Plano.txt",$"Nexus · {profile}\n{Details.Text}\nDisco e licença interativos. Confira as opções de rede e contas. Valide no Windows SIM e teste em VM.\n{(SessionActive?"XML de sessão omitido":Xml())}\n"+Describe(Plan())));
}
