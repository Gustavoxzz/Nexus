using System.Windows;
using System.Windows.Media;

namespace ResetExplode;

/// <summary>
/// Troca entre modo escuro e claro substituindo os pincéis da paleta (Theme.xaml). O XAML os referencia com DynamicResource,
/// então a troca vale na hora, sem recarregar janelas. Overlay e aviso de dispositivo ficam sempre escuros (aparecem sobre jogos).
/// </summary>
public static class ThemeManager
{
    public static bool IsLight { get; private set; }

    private static readonly (object Key, string Dark, string Light)[] Palette =
    {
        ("Accent", "#818CF8", "#4F46B8"),
        ("Bg", "#10141D", "#FFFFFF"),
        ("Panel", "#151C29", "#F2F2F2"),
        ("Card", "#1A2130", "#FFFFFF"),
        ("Hover", "#242D40", "#E4E4E4"),
        ("Line", "#303949", "#CFCFCF"),
        ("LineStrong", "#46546B", "#8A8A8A"),
        ("Fg", "#F1F5F9", "#111111"),
        ("Muted", "#94A3B8", "#3F3F3F"),
        ("Faint", "#72829B", "#5C5C5C"),
        ("Ink", "#10141D", "#FFFFFF"),
        ("ThumbBrush", "#2E2E2E", "#CFCFCF"),
        ("ThumbHover", "#6A6A6A", "#A5A5A5"),
        ("ThumbDrag", "#9A9A9A", "#7A7A7A"),
        (SystemColors.ControlBrushKey, "#10141D", "#FFFFFF"),
        (SystemColors.HighlightBrushKey, "#242D40", "#E4E4E4"),
        (SystemColors.InactiveSelectionHighlightBrushKey, "#242D40", "#E4E4E4"),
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
