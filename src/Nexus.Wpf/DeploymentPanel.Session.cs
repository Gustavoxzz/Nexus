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
        var pe=Section("Windows PE · somente VM descartável");
        var enabled=Flag(pe,"Usar o script WinPE do Schneegans em vez do assistente padrão");
        var controls=new StackPanel{Visibility=Visibility.Collapsed};
        pe.Children.Add(controls);
        enabled.Checked+=(_,_)=>controls.Visibility=Visibility.Visible;
        enabled.Unchecked+=(_,_)=>controls.Visibility=Visibility.Collapsed;
        Label(controls,"Selecione uma imagem. O script usa o índice ou o nome escolhido. No destino, prepare manualmente S: (sistema) e W: (Windows) antes de continuar. DISM e BCDBoot alteram essas partições. Use somente mídia confiável e uma VM sem discos físicos mapeados.");
        var edition=Flag(controls,"Selecionar pela edição do catálogo original em vez do índice");
        var compact=Flag(controls,"Aplicar imagem comprimida · Compact OS");
        var pause=Flag(controls,"Pausar antes de reiniciar a VM",true);
        var initial=Field(controls,"Paginação inicial em MiB · deixe ambos vazios para automático",false);
        var maximum=Field(controls,"Paginação máxima em MiB",false);
        var confirm=Field(controls,"Para gerar, digite APLICAR NA VM",false);
        static int? Number(TextBox box)=>box.Text.Length==0?null:
            int.TryParse(box.Text,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int value)
            ?value:throw new InvalidDataException("Use números inteiros em MiB.");
        sessionReaders.Add(s=>{
            if(enabled.IsChecked!=true)return;
            if(confirm.Text!="APLICAR NA VM")throw new InvalidDataException("Confirme o uso exclusivo em VM.");
            s.PE=new(edition.IsChecked==true,compact.IsChecked==true,pause.IsChecked==true,Number(initial),Number(maximum));
        });
        var accounts=Section("Contas locais · sem login automático");
        Label(accounts,"Inclua ao menos um administrador. Esta lista substitui o modo interativo de contas.");
        var obscure=Flag(accounts,"Obscurecer senhas no XML (reversível)",true);
        sessionReaders.Add(s=>s.Obscure=obscure.IsChecked==true);
        var cleanup=Flag(accounts,"Remover cópias de respostas do Panther e Wifi.xml no primeiro login da VM");
        Label(accounts,"Requer contas interativas e primeiro acesso administrativo. O original na mídia permanece. A limpeza pode falhar, use credenciais temporárias.");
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
        var zone=Flag(pc,"Usar fuso implícito do Windows");
        var host=Field(pc,"Nome do PC via PowerShell");
        var wallpaper=Field(pc,"Papel de parede via PowerShell");
        var screen=Field(pc,"Tela de bloqueio via PowerShell");
        var pins=Field(pc,"Windows 11 · JSON pinnedList");
        var tiles=Field(pc,"Windows 10 · blocos em XML");
        var taskbar=Field(pc,"Barra de tarefas em XML");
        sessionReaders.Add(s=>{
            s.PromptName=prompt.IsChecked==true;s.ImplicitZone=zone.IsChecked==true;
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
