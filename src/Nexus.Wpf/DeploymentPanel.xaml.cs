using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ResetExplode;

public partial class DeploymentPanel:UserControl
{
    static readonly string[] Labels=["Visão geral","ISO Analyzer","Unattend Creator","Perfis","Editor XML","Validação","Exportação"];
    public DeploymentPanel()
    {
        InitializeComponent();
        Profiles.ItemsSource=SetupPlan.Profiles;
        Profiles.SelectedIndex=0;
        for(int i=0;i<Labels.Length;i++)
        {
            var b=new Button{Tag=i,Content=Labels[i],Padding=new Thickness(10,6,10,6)};
            b.Click+=Navigate;
            System.Windows.Automation.AutomationProperties.SetAutomationId(b,"Deploy"+i);
            Steps.Children.Add(b);
        }
        Editor.SelectionChanged+=(_,_)=>Position.Text="Linha "+(Editor.GetLineIndexFromCharacterIndex(Editor.CaretIndex)+1);
        Show(0);
    }
    IEnumerable<CheckBox> Apps=>Programs.Children.OfType<CheckBox>();
    void Populate()
    {
        if(Apps.Any()) return;
        foreach(var id in SetupPlan.Optional.Where(x=>AppPolicy.Title(x)!=null))
            RemoveApps.Children.Add(new CheckBox{Content=AppPolicy.Title(id),Tag=id});
        foreach(var app in AppInstaller.Catalog())
            Programs.Children.Add(new CheckBox{Content=app.Category+" · "+app.Name,Tag=app.WingetId});
    }
    void Filter(object sender,TextChangedEventArgs e)
    {
        foreach(var app in Apps) app.Visibility=((string)app.Content).Contains(Search.Text,StringComparison.OrdinalIgnoreCase)?Visibility.Visible:Visibility.Collapsed;
    }
    void Show(int index)
    {
        Heading.Text=Labels[index];
        if(index==2) Populate();
        if(index==5) Matrix.Text=DeploymentMatrix.Describe(Images.SelectedItem as SetupImage);
        for(int i=0;i<Pages.Children.Count;i++)
        {
            Pages.Children[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
            var button=(Button)Steps.Children[i];
            button.SetResourceReference(BackgroundProperty,i==index?"Selected":"Bg");
            button.SetResourceReference(ForegroundProperty,i==index?"Accent":"Fg");
        }
        if(index==4 && Editor.Text.Length==0) Run(()=>Editor.Text=Xml());
    }
    void Navigate(object sender,RoutedEventArgs e)=>Show(Convert.ToInt32(((Button)sender).Tag));
    void Run(Action action)
    {
        try { Result.Text=""; action(); }
        catch(Exception ex){Result.Text="Não concluído · "+ex.Message;}
    }
    SetupPlan Plan()=>new((string)Profiles.SelectedItem,Computer.Text.Trim(),Company.Text.Trim(),Brazil.IsChecked==true,
        Privacy.IsChecked==true,Extensions.IsChecked==true,Hidden.IsChecked==true,LongPaths.IsChecked==true,
        Apps.Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag).ToArray())
        { Debloat=RemoveApps.Children.OfType<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag).ToArray() };
    string Xml()
    {
        var image=Images.SelectedItem as SetupImage;
        if(image!=null && ByName.IsChecked==true && Images.Items.Cast<SetupImage>().Count(x=>string.Equals(x.Name,image.Name,StringComparison.OrdinalIgnoreCase))!=1)
            throw new InvalidDataException("Nome de imagem ambíguo.");
        return AnswerFile.Generate(Plan(),image,ByName.IsChecked==true);
    }
    void Apply(SetupPlan plan)
    {
        plan.Check();
        if(MessageBox.Show("Substituir o projeto e a prévia atuais?","Nexus",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
        Populate();
        Profiles.SelectedItem=plan.Profile;
        Computer.Text=plan.Host; Company.Text=plan.Organization;
        Brazil.IsChecked=plan.Brazil; Privacy.IsChecked=plan.Privacy;
        Extensions.IsChecked=plan.Extensions; Hidden.IsChecked=plan.Hidden; LongPaths.IsChecked=plan.LongPaths;
        foreach(var app in RemoveApps.Children.OfType<CheckBox>()) app.IsChecked=plan.Debloat.Contains((string)app.Tag);
        foreach(var app in Apps) app.IsChecked=plan.Apps.Contains((string)app.Tag);
        Images.ItemsSource=null; Editor.Clear(); Show(2);
        Result.Text="Projeto carregado. Confira a mídia e gere uma nova prévia.";
    }
    void ApplyPreset(object sender,RoutedEventArgs e)=>Run(()=>Apply(SetupPlan.Preset((string)Profiles.SelectedItem)));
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
        if(Details!=null) Details.Text=Images.SelectedItem is SetupImage i?$"Windows {i.Release} · {i} · Instalação não testada":"Seleção manual";
    }
    async void Analyze(object sender,RoutedEventArgs e)
    {
        try
        {
            string path;
            if(((Button)sender).Tag!=null)
            {
                var d=new OpenFolderDialog();
                if(d.ShowDialog()!=true)return;
                path=d.FolderName;
            }
            else
            {
                var d=new OpenFileDialog{Filter="Mídia Windows|*.iso;*.wim;*.swm;*.esd"};
                if(d.ShowDialog()!=true)return;
                path=d.FileName;
            }
            Images.ItemsSource=null;
            IsEnabled=false; Busy.Visibility=Visibility.Visible; Busy.IsIndeterminate=true;
            Result.Text="Consultando DISM…";
            var images=await SetupMedia.Scan(path);
            Images.ItemsSource=images;
            Result.Text=$"{images.Length} imagens · Selecione um índice ou mantenha a escolha manual.";
        }
        catch(Exception ex){Result.Text=ex.Message;}
        finally{IsEnabled=true;Busy.IsIndeterminate=false;Busy.Visibility=Visibility.Collapsed;}
    }
    void Generate(object sender,RoutedEventArgs e)=>Run(()=>{
        if(Editor.Text.Length==0||MessageBox.Show("Substituir a prévia atual?","Nexus",MessageBoxButton.YesNo)==MessageBoxResult.Yes) Editor.Text=Xml();
    });
    void Import(object sender,RoutedEventArgs e)=>Run(()=>{
        var d=new OpenFileDialog{Filter="Resposta|*.xml"};
        if(d.ShowDialog()==true) { var xml=AnswerFile.Parse(AnswerFile.Read(d.FileName)); if(xml.Descendants().Any(x=>x.Name.LocalName is "Password" or "ProductKey" or "Credentials" or "AutoLogon")) throw new InvalidDataException("Remova credenciais antes de importar."); Editor.Text=xml.ToString(); }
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
    void Copy(object sender,RoutedEventArgs e)=>Run(()=>Clipboard.SetText(Editor.Text));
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
        AnswerFile.Save(Path.Combine(d.FolderName,"autounattend.xml"),xml);
        Result.Text="Arquivo criado. Valide no Windows SIM antes de usar.";
    });
    void Report(object sender,RoutedEventArgs e)=>Run(()=>Save("Plano.txt",$"Nexus · {Profiles.Text}\n{Details.Text}\nDisco, licença, rede e contas manuais. Valide no Windows SIM e teste em VM.\n{Xml()}\nProgramas para instalar manualmente no Software Center\n"+string.Join("\n",Plan().Apps)));
}
