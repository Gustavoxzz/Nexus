// Adapted from Schneegans UnattendGenerator modifier/Optimizations.cs, cd033fc.
// Copyright (c) 2024-2026 Christoph Schneegans. MIT, docs/licenses/Schneegans-MIT.txt.
// The target is a fixed set of registry commands, never imported PowerShell.
using System.IO;
using System.Text.Json;
namespace ResetExplode;

internal sealed record VisualGroup(string Id,string Title,string[] Modes,Dictionary<string,string> Fields);
internal static class VisualModifier
{
    internal static readonly VisualGroup[] Groups=[
        new("EffectsMode","Efeitos visuais",["Default","Appearance","Performance","Custom"],new(){
            ["ControlAnimations"]="Animações de controles",
            ["AnimateMinMax"]="Animar janelas",
            ["TaskbarAnimations"]="Animações da barra",
            ["DWMAeroPeekEnabled"]="Aero Peek",
            ["MenuAnimation"]="Animar menus",
            ["TooltipAnimation"]="Animar dicas",
            ["SelectionFade"]="Suavizar seleção",
            ["DWMSaveThumbnailEnabled"]="Miniaturas de janelas",
            ["CursorShadow"]="Sombra do cursor",
            ["ListviewShadow"]="Sombras de ícones",
            ["ThumbnailsOrIcon"]="Exibir miniaturas",
            ["ListviewAlphaSelect"]="Seleção translúcida",
            ["DragFullWindows"]="Mostrar janela ao arrastar",
            ["ComboBoxAnimation"]="Animar listas",
            ["FontSmoothing"]="Suavizar fontes",
            ["ListBoxSmoothScrolling"]="Rolagem suave",
            ["DropShadow"]="Sombra das janelas",
        }),
        new("DesktopIconsMode","Ícones da área de trabalho",["Default","Custom"],new(){
            ["IconMusic"]="Música",
            ["IconThisPC"]="Este Computador",
            ["IconDownloads"]="Downloads",
            ["IconPictures"]="Imagens",
            ["IconControlPanel"]="Painel de Controle",
            ["IconUserFiles"]="Arquivos pessoais",
            ["IconRecycleBin"]="Lixeira",
            ["IconVideos"]="Vídeos",
            ["IconDocuments"]="Documentos",
            ["IconDesktop"]="Área de trabalho",
            ["IconGallery"]="Galeria",
            ["IconNetwork"]="Rede",
            ["IconHome"]="Início",
        }),
        new("StartFoldersMode","Pastas do menu Iniciar",["Default","Custom"],new(){
            ["StartFolderSettings"]="Configurações",
            ["StartFolderFileExplorer"]="Explorador",
            ["StartFolderDocuments"]="Documentos",
            ["StartFolderDownloads"]="Downloads",
            ["StartFolderMusic"]="Música",
            ["StartFolderPictures"]="Imagens",
            ["StartFolderVideos"]="Vídeos",
            ["StartFolderNetwork"]="Rede",
            ["StartFolderPersonalFolder"]="Pasta pessoal",
        }),
        new("StickyKeysMode","Teclas de aderência",["Default","Disabled","Custom"],new(){
            ["StickyKeysHotKeyActive"]="Atalho ativo",
            ["StickyKeysIndicator"]="Indicador",
            ["StickyKeysTriState"]="Bloqueio ao pressionar duas vezes",
            ["StickyKeysTwoKeysOff"]="Desligar com duas teclas",
            ["StickyKeysAudibleFeedback"]="Feedback sonoro",
            ["StickyKeysHotKeySound"]="Som do atalho",
        }),
    ];
    internal static void Check(Dictionary<string,string> settings)
    {
        if(settings==null)throw new InvalidDataException("Preferências inválidas.");
        int known=0;
        foreach(var group in Groups)
        {
            string mode=settings.GetValueOrDefault(group.Id,"Default");
            if(!group.Modes.Contains(mode))throw new InvalidDataException(group.Title+" · modo inválido.");
            if(settings.ContainsKey(group.Id))known++;
            foreach(var id in group.Fields.Keys)
                if(settings.TryGetValue(id,out string? value))
                {
                    if(mode!="Custom"||value!="On")throw new InvalidDataException(group.Title+" · escolha Personalizado.");
                    known++;
                }
        }
        if(known!=settings.Count)throw new InvalidDataException("Opção desconhecida.");
    }
    sealed record Icon(string Id,string Guid);
    sealed record Folder(string DisplayName,byte[] Bytes);
    static T[] Read<T>(string name)
    {
        using var stream=typeof(VisualModifier).Assembly.GetManifestResourceStream("Nexus.Unattend."+name+".json")!;
        return JsonSerializer.Deserialize<T[]>(stream)!;
    }
    internal static void Apply(Destination d,Action<string,string,string,string> set)
    {
        var s=d.Visual;
        Check(s);
        const string explorer=@"Software\Microsoft\Windows\CurrentVersion\Explorer";
        string mode=s.GetValueOrDefault("EffectsMode","Default");
        if(mode!="Default")
        {
            if(d.Choices.Intersect(new[]{"ThumbnailsOrIcon","FontSmoothing"}).Any())
                throw new InvalidDataException("Desmarque as opções isoladas de fontes e miniaturas antes de aplicar efeitos.");
            foreach(string effect in Groups[0].Fields.Keys)
            {
                bool enabled=mode=="Appearance"||mode=="Custom"&&s.ContainsKey(effect);
                set(explorer+@"\VisualEffects\"+effect,"DefaultValue","REG_DWORD",enabled?"1":"0");
            }
            set(explorer+@"\VisualEffects","VisualFXSetting","REG_DWORD",mode=="Appearance"?"1":mode=="Performance"?"2":"3");
        }
        if(s.GetValueOrDefault("DesktopIconsMode")=="Custom")
            foreach(string key in new string[]{"ClassicStartMenu","NewStartPanel"})
                foreach(var icon in Read<Icon>("DesktopIcon"))
                    set(explorer+@"\HideDesktopIcons\"+key,icon.Guid,"REG_DWORD",s.ContainsKey("Icon"+icon.Id)?"0":"1");
        if(s.GetValueOrDefault("StartFoldersMode")=="Custom")
        {
            var places=Read<Folder>("StartFolder").OrderBy(x=>x.DisplayName,StringComparer.Ordinal)
                .Where(x=>s.ContainsKey("StartFolder"+x.DisplayName.Replace(" ",""))).SelectMany(x=>x.Bytes).ToArray();
            set(@"Software\Microsoft\Windows\CurrentVersion\Start","VisiblePlaces","REG_BINARY",Convert.ToHexString(places));
        }
        if(s.GetValueOrDefault("StickyKeysMode","Default")!="Default")
        {
            int result=0x00000002|0x00000008;
            foreach(StickyKeys flag in Enum.GetValues<StickyKeys>())
                if(s.ContainsKey("StickyKeys"+flag))result|=(int)flag;
            set(@"Control Panel\Accessibility\StickyKeys","Flags","REG_SZ",result.ToString());
        }
    }
public enum StickyKeys
{
  HotKeyActive = 0x00000004,
  Indicator = 0x00000020,
  TriState = 0x00000080,
  TwoKeysOff = 0x00000100,
  AudibleFeedback = 0x00000040,
  HotKeySound = 0x00000010,
}

}
