// Adapted from Schneegans UnattendGenerator modifier/Optimizations.cs, cd033fc.
// Copyright (c) 2024-2026 Christoph Schneegans. MIT, docs/licenses/Schneegans-MIT.txt.
// UI schema only. The original engine applies the selected values.
using System.IO;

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
}
