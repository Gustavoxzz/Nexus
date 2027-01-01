using System.IO;
using System.Windows;
using System.Windows.Controls;
using S=Schneegans.Unattend;

namespace ResetExplode;

public partial class DeploymentPanel
{
    // No DataContext, command binding or JSON deserialization of privileged user input.
    readonly List<Action<DeploymentSession>> sessionReaders=[];
    bool SessionActive=>sessionReaders.Count!=0;

    void CloseSession()
    {
        if(!SessionActive)return;
        sessionReaders.Clear();
        SessionRows.Children.Clear();
        Editor.Clear();
        Syntax.Inlines.Clear();
        Editor.IsUndoEnabled=true;
        SessionToggle.Content="Iniciar sessão avançada";
        ResetPlan();
    }

    void ToggleSession(object sender,RoutedEventArgs e)
    {
        if(Running)return;
        if(SessionActive)
        {
            if(MessageBox.Show("Descartar contas, rede, scripts e prévia desta sessão?","Nexus",MessageBoxButton.YesNo,
                MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes)CloseSession();
            return;
        }
        if(MessageBox.Show("A prévia atual será substituída. Scripts inseridos podem executar como SYSTEM no Windows de destino. O XML pode expor senhas, mesmo obscurecidas. O Windows pode reter cópias em Panther e em Setup\\Scripts. Use somente credenciais temporárias e uma VM descartável. Iniciar?",
            "Nexus · sessão local",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        Editor.Clear();
        Editor.IsUndoEnabled=false;
        SessionToggle.Content="Descartar sessão e limpar prévia";
        BuildSession();
    }

    DeploymentSession? ReadSession()
    {
        if(!SessionActive)return null;
        var result=new DeploymentSession();
        foreach(var read in sessionReaders)read(result);
        return result;
    }

    void BuildSession()
    {
        StackPanel Section(string title)
        {
            var body=new StackPanel{Margin=new Thickness(6)};
            var section=new Expander{Header=title,Content=body,Margin=new Thickness(0,6,0,4)};
            section.SetResourceReference(ForegroundProperty,"Fg");
            SessionRows.Children.Add(section);
            return body;
        }
        static void Label(Panel body,string text)=>body.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,3)});
        static TextBox Field(Panel body,string label,bool multi=true)
        {
            Label(body,label);
            var field=new TextBox{AcceptsReturn=multi,MaxLength=multi?32768:128,MinHeight=multi?75:30,MaxHeight=170,
                TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,IsUndoEnabled=false};
            body.Children.Add(field);
            return field;
        }
        static PasswordBox Secret(Panel body,string label)
        {
            Label(body,label);
            var box=new PasswordBox{MaxLength=127,Padding=new Thickness(5)};
            body.Children.Add(box);
            return box;
        }
        static ComboBox Choose<T>(Panel body,string label,IEnumerable<T> items)
        {
            Label(body,label);
            var box=new ComboBox{ItemsSource=items.ToArray(),SelectedIndex=0,MaxDropDownHeight=245};
            body.Children.Add(box);
            return box;
        }
        static CheckBox Flag(Panel body,string label,bool value=false)
        {
            var box=new CheckBox{Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap},IsChecked=value,Margin=new Thickness(0,6,0,3)};
            body.Children.Add(box);
            return box;
        }
        void Repeat(StackPanel group,string title,Func<StackPanel,Action<DeploymentSession>> draw)
        {
            var list=new StackPanel();
            var add=new Button{Content="+ "+title};
            group.Children.Add(list);
            group.Children.Add(add);
            var reads=new List<Action<DeploymentSession>>();
            sessionReaders.Add(x=>reads.ForEach(f=>f(x)));
            add.Click+=(_,_)=>{
                var row=new StackPanel();
                var read=draw(row);
                var remove=new Button{Content="Remover entrada"};
                row.Children.Add(remove);
                list.Children.Add(row);
                reads.Add(read);
                add.IsEnabled=reads.Count<DeploymentSession.Limit;
                remove.Click+=(_,_)=>{list.Children.Remove(row);reads.Remove(read);add.IsEnabled=true;};
            };
        }
        var removal=Section("Remoções adicionais · somente nesta sessão");
        Label(removal,"A remoção pode impedir o uso do aplicativo Family ou da autenticação facial no Windows instalado. Mantenha outro método de entrada.");
        foreach(string id in UnattendEngine.SessionPackages)
        {
            var item=UnattendEngine.Catalog.Bloatwares[id];
            var option=Flag(removal,"Remover "+item.DisplayName+" · "+string.Join(", ",item.Steps.SelectMany(x=>x.AppliesTo).Distinct()));
            sessionReaders.Add(s=>{if(option.IsChecked==true)s.SessionRemovals.Add(id);});
        }
        var pe=Section("Windows PE · somente VM descartável");
        var enabled=Flag(pe,"Usar o script WinPE do Schneegans em vez do assistente padrão");
        var controls=new StackPanel{Visibility=Visibility.Collapsed};
        pe.Children.Add(controls);
        enabled.Checked+=(_,_)=>controls.Visibility=Visibility.Visible;
        enabled.Unchecked+=(_,_)=>controls.Visibility=Visibility.Collapsed;
        Label(controls,"Selecione uma imagem. O script usa o índice ou o nome escolhido. No modo manual, prepare S: (sistema) e W: (Windows) antes de continuar. DISM e BCDBoot alteram essas partições. Use somente mídia confiável e uma VM sem discos físicos mapeados.");
        var edition=Flag(controls,"Selecionar pela edição do catálogo original em vez do índice");
        var compact=Flag(controls,"Aplicar imagem comprimida · Compact OS");
        var pause=Flag(controls,"Pausar antes de reiniciar a VM",true);
        var initial=Field(controls,"Paginação inicial em MiB · deixe ambos vazios para automático",false);
        var maximum=Field(controls,"Paginação máxima em MiB",false);
        var disk=Flag(controls,"Particionar e formatar o único disco virtual vazio do QEMU");
        var settings=new StackPanel{Visibility=Visibility.Collapsed};
        controls.Children.Add(settings);
        disk.Checked+=(_,_)=>settings.Visibility=Visibility.Visible;
        disk.Unchecked+=(_,_)=>settings.Visibility=Visibility.Collapsed;
        Label(settings,"Apaga todo o disco 0. Use só um arquivo virtual novo, sem passagem de discos físicos, sem hotplug e sem outras unidades. Exige QEMU HARDDISK, IDE/SCSI, WMI e VBScript no WinPE. A pausa antes de formatar é obrigatória.");
        var layout=Choose(settings,"Esquema",new[]{"Automático pelo firmware","GPT · UEFI","MBR · BIOS"});
        var system=Field(settings,"Sistema · 300 a 4096 MiB",false);
        system.Text="300";
        var recovery=Flag(settings,"Criar partição de recuperação do Windows",true);
        var size=Field(settings,"Recuperação · 1000 a 8192 MiB",false);
        size.Text="1000";
        recovery.Checked+=(_,_)=>size.IsEnabled=true;
        recovery.Unchecked+=(_,_)=>size.IsEnabled=false;
        var min=Field(settings,"Capacidade mínima · pelo menos 64 GiB",false);
        min.Text="100";
        var max=Field(settings,"Capacidade máxima · até 2047 GiB ou 4000 em GPT",false);
        max.Text="2047";
        var erase=Field(settings,"Para autorizar a perda dos dados digite APAGAR DISCO VIRTUAL",false);
        disk.Unchecked+=(_,_)=>erase.Clear();
        enabled.Unchecked+=(_,_)=>erase.Clear();
        var confirm=Field(controls,"Para gerar, digite APLICAR NA VM",false);
        static int? Number(TextBox box)=>box.Text.Length==0?null:
            int.TryParse(box.Text,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int value)
            ?value:throw new InvalidDataException("Use números inteiros em MiB.");
        sessionReaders.Add(s=>{
            if(enabled.IsChecked!=true)return;
            if(confirm.Text!="APLICAR NA VM")throw new InvalidDataException("Confirme o uso exclusivo em VM.");
            s.PE=new(edition.IsChecked==true,compact.IsChecked==true,pause.IsChecked==true,Number(initial),Number(maximum));
            if(disk.IsChecked==true)
                s.PE=s.PE with{Disk=new(layout.SelectedIndex switch{
                    0=>S.PartitionLayout.Automatic,1=>S.PartitionLayout.GPT,2=>S.PartitionLayout.MBR,
                    _=>throw new InvalidDataException("Escolha o esquema de particionamento.")},
                    Number(system)??0,recovery.IsChecked==true?(Number(size)??0):null,
                    Number(min)??0,Number(max)??0,erase.Text=="APAGAR DISCO VIRTUAL")};
        });
        var shortNames=Flag(controls,"Desativar e remover nomes 8.3 em W: na VM · programas antigos podem falhar");
        sessionReaders.Add(s=>s.DisableShortNames=enabled.IsChecked==true&&shortNames.IsChecked==true);
        var setup=Section("Windows Setup · edição e ativação");
        Label(setup,"Escolha a imagem correspondente. A chave genérica seleciona uma edição e não ativa o Windows. O firmware e as chaves próprias exigem licença válida e compatível com a imagem.");
        var select=Choose(setup,"Origem da edição",new[]{"Interativa","Catálogo original","Firmware","Chave própria"});
        var options=UnattendEngine.Catalog.WindowsEditions.Values.Where(e=>e.Visible).OrderBy(e=>e.DisplayName).ToArray();
        var catalog=Choose(setup,"Catálogo",options.Select(e=>e.DisplayName));
        var key=Secret(setup,"Chave própria de instalação e ativação");
        var files=Flag(setup,"Usar conjunto de configuração na mídia · o Setup poderá copiar todo o conteúdo");
        var activate=Flag(setup,"Informar chave separada de ativação");
        var activation=Secret(setup,"Chave para a etapa specialize");
        void RefreshMode()
        {
            bool standard=enabled.IsChecked!=true;
            select.IsEnabled=files.IsEnabled=standard;
            catalog.IsEnabled=standard&&select.SelectedIndex==1;
            key.IsEnabled=standard&&select.SelectedIndex==3;
            activate.IsEnabled=!key.IsEnabled;
            activation.IsEnabled=activate.IsEnabled&&activate.IsChecked==true;
            if(!activation.IsEnabled)activation.Clear();
            if(!key.IsEnabled)key.Clear();
        }
        enabled.Click+=(_,_)=>RefreshMode();
        activate.Click+=(_,_)=>RefreshMode();
        select.SelectionChanged+=(_,_)=>RefreshMode();
        RefreshMode();
        sessionReaders.Add(s=>{
            if(select.IsEnabled)
            {
                s.Edition=(DeploymentSession.EditionMode)select.SelectedIndex;
                if(catalog.IsEnabled)s.EditionId=options[catalog.SelectedIndex].Id;
                if(key.IsEnabled)s.SetupKey=key.Password;
                s.ConfigurationSet=files.IsChecked==true;
            }
            if(activation.IsEnabled)
            {
                if(activation.Password.Length==0)throw new InvalidDataException("Digite a chave de ativação.");
                s.Activation=activation.Password;
            }
        });
        var advanced=Section("Máquina virtual · ferramentas e políticas");
        var guest=Choose(advanced,"Instalador na mídia oficial conectada à VM",new[]{"Nenhum"}.Concat(DeploymentSession.GuestTools));
        Label(advanced,"Os scripts originais procuram instaladores nas unidades da VM. Use só imagens oficiais verificadas e desconecte todas as outras mídias. VirtualBox também importa certificados. VirtIO pode carregar drivers no WinPE.");
        var wpbt=Flag(advanced,"Bloquear execução da tabela WPBT do firmware no destino");
        var policy=Field(advanced,"AppLocker · XML de auditoria opcional. Substitui a política local. Use em VM limpa compatível.");
        var trusted=Flag(advanced,"Verifiquei a origem das mídias e a política. Autorizo a configuração na VM descartável.");
        sessionReaders.Add(s=>{
            if(guest.SelectedIndex>0)s.Guest=DeploymentSession.GuestTools[guest.SelectedIndex-1];
            s.Policy=policy.Text.Trim();
            s.DisableWpbt=wpbt.IsChecked==true;
            if((s.Guest!=""||s.Policy!=""||s.DisableWpbt||s.ConfigurationSet)&&trusted.IsChecked!=true)
                throw new InvalidDataException("Confirme as mídias e políticas da máquina virtual.");
        });
        var accounts=Section("Contas locais · primeiro acesso");
        Label(accounts,"Inclua ao menos um administrador. Esta lista substitui o modo interativo de contas.");
        var obscure=Flag(accounts,"Obscurecer senhas no XML (reversível)",true);
        sessionReaders.Add(s=>s.Obscure=obscure.IsChecked==true);
        var cleanup=Flag(accounts,"Remover cópias de respostas do Panther e Wifi.xml no primeiro login da VM");
        Label(accounts,"A limpeza exige primeiro acesso administrativo e pode falhar. O XML original permanece na mídia. Use credenciais temporárias.");
        var once=Flag(accounts,"Solicitar um login do primeiro administrador local da lista · senha temporária de 12 ou mais caracteres");
        var consent=Flag(accounts,"Autorizo dados sensíveis em VM isolada. Chaves e senhas são recuperáveis no XML e a conta pode ficar aberta.");
        sessionReaders.Add(s=>{s.OneSignIn=once.IsChecked==true;s.AllowSensitive=consent.IsChecked==true;});
        sessionReaders.Add(s=>s.CleanupAfterLogon=cleanup.IsChecked==true);
        Repeat(accounts,"Conta",row=>{
            var name=Field(row,"Usuário",false);
            var display=Field(row,"Nome de exibição",false);
            display.MaxLength=256;
            var secret=Secret(row,"Senha temporária obrigatória");
            var group=Choose(row,"Grupo",new[]{S.Constants.UsersGroup,S.Constants.AdministratorsGroup});
            return s=>s.Accounts.Add(new S.Account(name.Text.Trim(),display.Text,secret.Password,(string)group.SelectedItem));
        });
        var network=Section("Wi-Fi · conexão automática");
        var ssid=Field(network,"SSID",false);
        var auth=Choose(network,"Autenticação",Enum.GetValues<S.WifiAuthentications>());
        var password=Secret(network,"Senha de rede segura");
        var hidden=Flag(network,"Rede oculta");
        var wlan=Field(network,"Alternativa · perfil WLAN XML sem os campos acima");
        sessionReaders.Add(s=>{
            var mode=(S.WifiAuthentications)auth.SelectedItem;
            if(ssid.Text!=""||password.Password!=""||wlan.Text!=""||hidden.IsChecked==true||mode!=S.WifiAuthentications.Open)
                s.Network=DeploymentSession.Wifi(ssid.Text,password.Password,mode,hidden.IsChecked==true,wlan.Text);
        });
        var pc=Section("Computador, fuso e personalização");
        var prompt=Flag(pc,"Solicitar o nome do PC na instalação");
        var zones=UnattendAdapter.Zones.OrderBy(z=>z.DisplayName).ToArray();
        var zone=Choose(pc,"Fuso horário independente do idioma",new[]{"Do projeto","Implícito do Windows"}.Concat(zones.Select(z=>z.DisplayName)));
        var host=Field(pc,"Nome do PC via PowerShell");
        var wallpaper=Field(pc,"Papel de parede via PowerShell");
        var screen=Field(pc,"Tela de bloqueio via PowerShell");
        var pins=Field(pc,"Windows 11 · JSON pinnedList");
        var tiles=Field(pc,"Windows 10 · blocos em XML");
        var taskbar=Field(pc,"Barra de tarefas em XML");
        sessionReaders.Add(s=>{
            s.PromptName=prompt.IsChecked==true;s.ImplicitZone=zone.SelectedIndex==1;
            if(zone.SelectedIndex>=2)s.ExplicitZone=zones[zone.SelectedIndex-2].Id;
            s.NameScript=host.Text;s.Wallpaper=wallpaper.Text;s.LockScreen=screen.Text;
            s.Pins=pins.Text;s.Tiles=tiles.Text;s.Taskbar=taskbar.Text;
        });
        foreach(var phase in Enum.GetValues<S.ScriptPhase>())
        {
            var group=Section("Scripts · "+(phase switch {
                S.ScriptPhase.System=>"sistema",S.ScriptPhase.DefaultUser=>"perfil padrão",
                S.ScriptPhase.FirstLogon=>"primeiro login",S.ScriptPhase.UserOnce=>"cada usuário",_=>throw new NotSupportedException()}));
            Repeat(group,"Script",row=>{
                var type=Choose(row,"Tipo",DeploymentSession.Types(phase));
                var code=Field(row,"Conteúdo revisado · somente para o destino");
                return s=>s.Scripts.Add(new S.Script(code.Text,phase,(S.ScriptType)type.SelectedItem));
            });
            if(phase==S.ScriptPhase.UserOnce)
            {
                var restart=Flag(group,"Reiniciar o Explorer após esses scripts");
                sessionReaders.Add(s=>s.RestartExplorer=restart.IsChecked==true);
            }
        }
        var components=Section("Componentes adicionais · XML interno");
        Label(components,"Os campos do projeto têm prioridade. Componentes ocupados aceitam apenas campos complementares compatíveis, como RegisteredOwner em Shell-Setup e UILanguageFallback em International-Core.");
        Repeat(components,"Componente",row=>{
            var pass=Choose(row,"Etapa",Enum.GetValues<S.Pass>());
            var id=Choose(row,"Componente",Array.Empty<string>());
            void Update()
            {
                var stage=(S.Pass)pass.SelectedItem;
                id.ItemsSource=UnattendEngine.Catalog.Components.Values.Where(x=>x.Passes.Contains(stage))
                    .Select(x=>x.Id).Where(DeploymentSession.AllowedComponent).Order().ToArray();
                id.SelectedIndex=0;
            }
            pass.SelectionChanged+=(_,_)=>Update();
            Update();
            var content=Field(row,"Elementos XML sem a tag component");
            return s=>{
                if(id.SelectedItem is not string name||!s.Markup.TryAdd(new(name,(S.Pass)pass.SelectedItem),content.Text))
                    throw new InvalidDataException("Selecione uma combinação única de componente e etapa.");
            };
        });
    }
}
