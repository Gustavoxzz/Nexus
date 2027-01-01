using System.Windows;
using System.Windows.Controls;

namespace ResetExplode;

public partial class DeploymentPanel
{
    IEnumerable<CheckBox> Preferences=>Tweaks.Children.OfType<CheckBox>();
    readonly Dictionary<string,(ComboBox Mode,StackPanel Fields)> visualEditors=new();
    void BuildVisual()
    {
        var labels=new Dictionary<string,string>{{"Default","Manter padrão"},{"Custom","Personalizado"},{"Disabled","Desativar"},{"Appearance","Melhor aparência"},{"Performance","Melhor desempenho"}};
        foreach(var g in VisualModifier.Groups)
        {
            var options=new StackPanel();
            var mode=new ComboBox{ItemsSource=g.Modes.Select(x=>labels[x]).ToArray(),Margin=new Thickness(0,6,0,6)};
            mode.SelectionChanged+=(_,_)=>options.Visibility=mode.SelectedIndex>=0&&g.Modes[mode.SelectedIndex]=="Custom"?Visibility.Visible:Visibility.Collapsed;
            foreach(var entry in g.Fields)
                options.Children.Add(new CheckBox{Content=entry.Value,Tag=entry.Key,Margin=new Thickness(0,4,0,4)});
            var note=new TextBlock{Style=(Style)FindResource("Hint"),Text=g.Id switch{
                "EffectsMode"=>"Altera padrões do sistema e efeitos do perfil. Exige novo login. Não combine com miniaturas ou fontes isoladas.",
                "StickyKeysMode"=>"Afeta a acessibilidade do primeiro usuário. Revise o atalho antes de aplicar.",
                _=>"No modo personalizado, itens desmarcados ficam ocultos. O Shell pode ignorar preferências conforme a versão. Entre novamente para conferir."}};
            var content=new StackPanel();
            content.Children.Add(note);content.Children.Add(mode);content.Children.Add(options);
            var section=new Expander{Header=g.Title,Content=content,Margin=new Thickness(0,6,0,6)};
            section.SetResourceReference(ForegroundProperty,"Fg");
            VisualSections.Children.Add(section);
            visualEditors.Add(g.Id,(mode,options));
        }
    }
    Dictionary<string,string> ReadVisual()
    {
        Dictionary<string,string> result=new();
        foreach(var group in VisualModifier.Groups)
        {
            var (mode,fields)=visualEditors[group.Id];
            if(mode.SelectedIndex<=0)continue;
            if((result[group.Id]=group.Modes[mode.SelectedIndex])!="Custom")continue;
            foreach(CheckBox box in fields.Children)
                if(box.IsChecked==true)result[(string)box.Tag]="On";
        }
        return result;
    }
    IEnumerable<CheckBox> SetupPackages=>RemoveDuringSetup.Children.OfType<CheckBox>();
    void FindPackage(object sender,TextChangedEventArgs e)
    {
        if(RemoveDuringSetup==null)return;
        foreach(var box in SetupPackages)
            box.Visibility=($"{box.Content} {box.Tag} {box.ToolTip}").Contains(PackageSearch.Text,StringComparison.OrdinalIgnoreCase)
                ?Visibility.Visible:Visibility.Collapsed;
    }
    Destination Policy()
    {
        static int? Read(TextBox input)
        {
            if(string.IsNullOrWhiteSpace(input.Text))return null;
            if(!int.TryParse(input.Text,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int n))
                return 0; // Sentinela inválida. A validação bloqueia gravação sem interromper a navegação.
            return n;
        }
        var policy=new Destination{PasswordAge=Read(MaxAgeInput),FailureLimit=Read(FailureInput),
            LockMinutes=Read(DurationInput),ResetMinutes=Read(WindowInput)};
        return policy;
    }
    void PolicyChanged(object sender,TextChangedEventArgs e)
    {
        if(PolicyError==null)return;
        try{Policy().CheckPolicy();PolicyError.Text="";}
        catch(System.IO.InvalidDataException ex){PolicyError.Text=ex.Message;}
    }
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
        Bind(HomeGeo,[new("","Padrão do Windows"),..UnattendAdapter.Locations]);
        Bind(RegionTwo,UnattendAdapter.Locales);
        Bind(RegionThree,UnattendAdapter.Locales);
        Bind(InputTwo,UnattendAdapter.Keyboards);
        Bind(InputThree,UnattendAdapter.Keyboards);
        Bind(ZoneChoice,UnattendAdapter.Zones);
        GpuChoice.ItemsSource=Destination.Gpus.Select(x=>x==""?"Escolher fabricante…":x).ToArray();
        PowerChoice.ItemsSource=Destination.Plans.Select(x=>x==""?"Manter plano atual":x).ToArray();
        foreach(var pair in Destination.Options.Where(x=>x.Key!="Nexus"))
            Tweaks.Children.Add(new CheckBox{Tag=pair.Key,Content=new TextBlock{Text=pair.Value,MaxWidth=240,TextWrapping=TextWrapping.Wrap},Margin=new Thickness(0,8,0,0)});
        foreach(var package in UnattendEngine.Packages.OrderBy(x=>x.DisplayName))
            RemoveDuringSetup.Children.Add(new CheckBox{Tag=package.Id,Content=package.DisplayName,
                ToolTip=package.StepsLabel+" · "+string.Join(", ",package.Steps.SelectMany(step=>step.AppliesTo).Distinct()),Margin=new Thickness(0,6,0,4)});
        void Dependencies()
        {
            bool Enabled(string id)=>Preferences.Any(b=>(string)b.Tag==id&&b.IsChecked==true);
            foreach(var box in Preferences)
            {
                var id=(string)box.Tag;
                box.IsEnabled=box.IsChecked==true||id switch{
                    "CapsLock" or "NumLock" or "ScrollLock" or "IgnoreCapsLock" or "IgnoreNumLock" or "IgnoreScrollLock"=>Enabled("ConfigureLocks"),
                    "SkipWifi"=>Enabled("LocalAccount"),
                    "ShowProtected"=>Hidden.IsChecked==true,
                    "ExpressEnable"=>Privacy.IsChecked!=true,
                    "TaskbarSearch" or "SearchIcon" or "SearchLabel"=>!Enabled("SearchIcon")&&!Enabled("SearchLabel")&&!Enabled("TaskbarSearch"),
                    _=>true};
                box.ToolTip=Destination.Options[id];
            }
        }
        foreach(var box in Preferences.Append(Hidden).Append(Privacy))
        {
            box.Checked+=(_,_)=>Dependencies();
            box.Unchecked+=(_,_)=>Dependencies();
        }
        BuildVisual(); SetTarget(new()); Dependencies();
    }
    void SetTarget(Destination d)
    {
        foreach(var g in VisualModifier.Groups)
        {
            var (mode,fields)=visualEditors[g.Id];
            mode.SelectedIndex=Array.IndexOf(g.Modes,d.Visual.GetValueOrDefault(g.Id,"Default"));
            foreach(CheckBox box in fields.Children)box.IsChecked=d.Visual.ContainsKey((string)box.Tag);
        }
        foreach(var box in SetupPackages)box.IsChecked=d.RemoveProvisioned.Contains((string)box.Tag);
        PackageSearch.Clear();
        MaxAgeInput.Text=d.PasswordAge?.ToString()??"";
        FailureInput.Text=d.FailureLimit?.ToString()??"";
        DurationInput.Text=d.LockMinutes?.ToString()??"";
        WindowInput.Text=d.ResetMinutes?.ToString()??"";
        BackgroundColor.Text=d.Background;
        AccentColor.Text=d.Accent;
        AccentBorders.IsChecked=d.AccentBorders;
        AccentStart.IsChecked=d.AccentStart;
        SetupLang.SelectedValue=d.Setup;
        DisplayLang.SelectedValue=d.Display;
        LocaleChoice.SelectedValue=d.Locale;
        KeyboardChoice.SelectedValue=d.Keyboard;
        HomeGeo.SelectedValue=d.HomeLocation;
        RegionTwo.SelectedValue=d.Locale2;RegionThree.SelectedValue=d.Locale3;
        InputTwo.SelectedValue=d.Keyboard2;InputThree.SelectedValue=d.Keyboard3;
        UseSecond.IsChecked=d.UseKeyboard2;UseThird.IsChecked=d.UseKeyboard3;
        ZoneChoice.SelectedValue=d.Zone;
        GpuChoice.SelectedIndex=Array.IndexOf(Destination.Gpus,d.Gpu);
        PowerChoice.SelectedIndex=Array.IndexOf(Destination.Plans,d.Power);
        GpuModel.Text=d.Model;
        CheckNexus.IsChecked=d.Choices.Contains("Nexus");
        UseQueue.IsChecked=d.Queue;
        foreach(var box in Preferences) box.IsChecked=d.Choices.Contains((string)box.Tag);
        OptionFilter.Clear();
    }
    Destination ReadTarget()=>Policy() with{
        Setup=(string)SetupLang.SelectedValue,Display=(string)DisplayLang.SelectedValue,
        Locale=(string)LocaleChoice.SelectedValue,Keyboard=(string)KeyboardChoice.SelectedValue,
        Zone=(string)ZoneChoice.SelectedValue,Gpu=Destination.Gpus[Math.Max(0,GpuChoice.SelectedIndex)],
        Model=GpuModel.Text,Power=Destination.Plans[Math.Max(0,PowerChoice.SelectedIndex)],
        HomeLocation=(string)HomeGeo.SelectedValue,
        Locale2=(string)RegionTwo.SelectedValue,Locale3=(string)RegionThree.SelectedValue,
        Keyboard2=(string)InputTwo.SelectedValue,Keyboard3=(string)InputThree.SelectedValue,
        UseKeyboard2=UseSecond.IsChecked==true,UseKeyboard3=UseSecond.IsChecked==true&&UseThird.IsChecked==true,
        Visual=ReadVisual(),Queue=UseQueue.IsChecked==true,
        RemoveProvisioned=SetupPackages.Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag).ToArray(),
        Background=BackgroundColor.Text.Trim(),Accent=AccentColor.Text.Trim(),AccentBorders=AccentBorders.IsChecked==true,AccentStart=AccentStart.IsChecked==true,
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
        var action=((Button)sender).Tag as string;
        foreach(var box in Apps.Where(x=>action is "all" or "none" || Destination.Stores.Contains((string)x.Tag)))
            box.IsChecked=action is "all" or "add";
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
            string.Join("\n",VisualModifier.Groups.Where(g=>d.Visual.ContainsKey(g.Id)).Select(g=>g.Title+" · "+d.Visual[g.Id]+" "+string.Join(", ",g.Fields.Where(x=>d.Visual.ContainsKey(x.Key)).Select(x=>x.Value)))),
            p.Brazil&&d.HomeLocation!=""?"Região inicial · "+UnattendAdapter.Locations.Single(x=>x.Id==d.HomeLocation).DisplayName:"",
            d.Gpu==""?"":"GPU · "+d.Gpu+" "+d.Model+" · revisão manual",
            d.Power==""?"":"Plano no destino · "+d.Power,
            d.Queue?"Fila autorizada no primeiro login":"Fila de primeiro login desligada · confira separadamente as remoções na instalação",
            string.Join(" · ",d.Choices.Select(x=>Destination.Options[x])),
            d.RemoveProvisioned.Length>0?"Remoção na instalação · "+string.Join(", ",d.RemoveProvisioned):"",
            d.PasswordAge!=null?$"Senha · validade de {d.PasswordAge} dias":"",
            d.FailureLimit!=null?$"Bloqueio · {d.FailureLimit} falhas em {d.ResetMinutes} min, duração de {d.LockMinutes} min":"",
            d.Background!=""?"Fundo · "+d.Background:"",
            d.EffectiveAccent!=""?$"Realce · {d.EffectiveAccent} · Iniciar {(d.AccentStart?"sim":"não")} · bordas {(d.AccentBorders?"sim":"não")}":"",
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
        if((p.Target.FailureLimit!=null||p.Target.PasswordAge!=null)&&MessageBox.Show(
            "As políticas locais podem bloquear o acesso à instalação de destino. Revise os limites antes de autorizar.\n\n"+
            Describe(p)+"\n\nAutorizar a política no XML?","Nexus · contas",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
        if(p.Target.RemoveProvisioned.Length!=0&&MessageBox.Show(
            "O XML removerá pacotes ou recursos do Windows na instalação de destino. Isso pode afetar todos os perfis, remover dados, interromper sincronização e acesso SSH ou exigir reinstalação. Use apenas em VM descartável.\n\n"+
            string.Join(", ",UnattendEngine.Packages.Where(x=>p.Target.RemoveProvisioned.Contains(x.Id)).Select(x=>x.DisplayName))+
            "\n\nAutorizar esta exportação?","Nexus · instalação",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
        if(!p.Target.Queue)return true;
        return MessageBox.Show("O primeiro login pode ter privilégios administrativos. A fila pode aceitar termos de pacotes do WinGet, remover dados do usuário e alterar o plano de energia. Revise o script no editor.\n\n"+
            Describe(p)+"\n\nAutorizar estas ações no destino?","Nexus · primeiro login",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
    }
}
