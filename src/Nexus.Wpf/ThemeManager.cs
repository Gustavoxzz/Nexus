using System.Windows;
using System.Windows.Media;

namespace ResetExplode;

/// <summary>
/// Troca entre modo escuro e claro substituindo os pincéis da paleta (Theme.xaml). O XAML os referencia com DynamicResource,
/// então a troca vale na hora, sem recarregar janelas. O overlay mantém contraste fixo (aparecem sobre jogos).
/// </summary>
public static class ThemeManager
{
    public static bool IsLight { get; private set; }

    private static readonly (object Key, string Dark, string Light)[] Palette =
    {
        ("Accent", "#B69AFF", "#6035CC"),
        ("Cyan", "#51DAF2", "#036D83"),
        ("Good", "#56D9A2", "#08724B"),
        ("Warn", "#FFCB69", "#935300"),
        ("Danger", "#FF818E", "#BD233B"),
        ("Selected", "#312849", "#EDE5FF"),
        ("Bg", "#0E0F14", "#F1F3F8"),
        ("Panel", "#15161E", "#FAFBFF"),
        ("Card", "#1B1C26", "#FFFFFF"),
        ("Hover", "#292B39", "#E6EBF5"),
        ("Line", "#313344", "#D5D9E6"),
        ("LineStrong", "#585B74", "#858CA4"),
        ("Fg", "#F4F4FB", "#19192C"),
        ("Muted", "#C2C2D4", "#404361"),
        ("Faint", "#A0A2BA", "#595D78"),
        ("Ink", "#151126", "#FFFFFF"),
        ("ThumbBrush", "#535670", "#939BB6"),
        ("ThumbHover", "#8283A6", "#747F9D"),
        ("ThumbDrag", "#B69AFF", "#6035CC"),
        (SystemColors.ControlBrushKey, "#15161E", "#FAFBFF"),
        (SystemColors.HighlightBrushKey, "#312849", "#EDE5FF"),
        (SystemColors.InactiveSelectionHighlightBrushKey, "#292B39", "#E6EBF5"),
    };

    public static void Apply(bool light)
    {
        IsLight = light;
        var res = Application.Current.Resources;
        foreach (var (key, dark, lightHex) in Palette)
        {
            var color = (Color)ColorConverter.ConvertFromString(light ? lightHex : dark);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            res[key] = brush; // o XAML usa DynamicResource: trocar o pincel atualiza todos os controles na hora
        }
    }
}
