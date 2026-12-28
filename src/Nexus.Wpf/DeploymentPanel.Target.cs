using System.Windows;
using System.Windows.Controls;

namespace ResetExplode;

public partial class DeploymentPanel
{
    IEnumerable<CheckBox> Preferences=>Tweaks.Children.OfType<CheckBox>();
    void InitTarget()
    {
        void Bind(ComboBox box,UnattendAdapter.Entry[] entries)
        {
            box.DisplayMemberPath="DisplayName";
            box.SelectedValuePath="Id";
            box.IsTextSearchEnabled=true;
            box.ItemsSource=entries;
        }
        Bind(SetupLang,UnattendAdapter.Languages);
        Bind(DisplayLang,UnattendAdapter.Languages);
        Bind(LocaleChoice,UnattendAdapter.Locales);
        Bind(KeyboardChoice,UnattendAdapter.Keyboards);
        Bind(ZoneChoice,UnattendAdapter.Zones);
        GpuChoice.ItemsSource=Destination.Gpus.Select(x=>x==""?"Escolher fabricante…":x).ToArray();
        PowerChoice.ItemsSource=Destination.Plans.Select(x=>x==""?"Manter plano atual":x).ToArray();
        foreach(var pair in Destination.Options.Where(x=>x.Key!="Nexus"))
            Tweaks.Children.Add(new CheckBox{Tag=pair.Key,Content=new TextBlock{Text=pair.Value,MaxWidth=240,TextWrapping=TextWrapping.Wrap},Margin=new Thickness(0,8,0,0)});
        SetTarget(new());
    }
    void SetTarget(Destination d)
    {
        SetupLang.SelectedValue=d.Setup;
        DisplayLang.SelectedValue=d.Display;
        LocaleChoice.SelectedValue=d.Locale;
        KeyboardChoice.SelectedValue=d.Keyboard;
        ZoneChoice.SelectedValue=d.Zone;
        GpuChoice.SelectedIndex=Array.IndexOf(Destination.Gpus,d.Gpu);
        PowerChoice.SelectedIndex=Array.IndexOf(Destination.Plans,d.Power);
        GpuModel.Text=d.Model;
        CheckNexus.IsChecked=d.Choices.Contains("Nexus");
        UseQueue.IsChecked=d.Queue;
        foreach(var box in Preferences) box.IsChecked=d.Choices.Contains((string)box.Tag);
        OptionFilter.Clear();
    }
    Destination ReadTarget()=>new(){
        Setup=(string)SetupLang.SelectedValue,Display=(string)DisplayLang.SelectedValue,
        Locale=(string)LocaleChoice.SelectedValue,Keyboard=(string)KeyboardChoice.SelectedValue,
        Zone=(string)ZoneChoice.SelectedValue,Gpu=Destination.Gpus[Math.Max(0,GpuChoice.SelectedIndex)],
        Model=GpuModel.Text,Power=Destination.Plans[Math.Max(0,PowerChoice.SelectedIndex)],
        Queue=UseQueue.IsChecked==true,
        Choices=Preferences.Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag)
            .Concat(CheckNexus.IsChecked==true?new[]{"Nexus"}:Array.Empty<string>()).ToArray()
    };
    static async Task Logo(Image image,string id)
    {
        try { image.Source=await BrandAssets.Read(id,false); }
        catch(Exception){image.Visibility=Visibility.Collapsed;}
    }
    void Stores(object sender,RoutedEventArgs e)
    {
        foreach(var box in Apps.Where(x=>Destination.Stores.Contains((string)x.Tag)))
            box.IsChecked=((Button)sender).Tag!=null;
        Search.Clear();
    }
    void FilterOptions(object sender,TextChangedEventArgs e)
    {
        if(Tweaks==null)return;
        foreach(var box in Preferences)
            box.Visibility=Destination.Options[(string)box.Tag].Contains(OptionFilter.Text,StringComparison.OrdinalIgnoreCase)?Visibility.Visible:Visibility.Collapsed;
    }
    static string Describe(SetupPlan p)
    {
        var d=p.Target;
        return string.Join("\n",new[]{
            d.Gpu==""?"":"GPU · "+d.Gpu+" "+d.Model+" · revisão manual",
            d.Power==""?"":"Plano no destino · "+d.Power,
            d.Queue?"Fila autorizada no primeiro login":"Fila desligada · apps, remoções, energia e Nexus manuais",
            string.Join(" · ",d.Choices.Select(x=>Destination.Options[x])),
            p.Apps.Length>0?"Programas · "+string.Join(", ",p.Apps):"",
            p.Debloat.Length>0?"Remover · "+string.Join(", ",p.Debloat):""
        }.Where(x=>x.Length>0));
    }
    void ShowQueue(object sender,RoutedEventArgs e)=>Run(()=>{
        QueuePreview.Clear();
        var p=Plan();
        QueuePreview.Text=Describe(p)+"\n\n"+Provisioning.Script(p);
    });
    static bool Approve(SetupPlan p)
    {
        if(!p.Target.Queue)return true;
        return MessageBox.Show("O primeiro login pode ter privilégios administrativos. A fila pode aceitar termos de pacotes do WinGet, remover dados do usuário e alterar o plano de energia. Revise o script no editor.\n\n"+
            Describe(p)+"\n\nAutorizar estas ações no destino?","Nexus · primeiro login",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    }
}
