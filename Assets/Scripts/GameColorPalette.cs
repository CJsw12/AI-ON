using UnityEngine;

public static class GameColorPalette
{
    public static bool Active => ColorVisionPalette.NormalizeMode(GameSettings.ColorVisionMode) != 0;
    public static Color FromRgb(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    static int ToRgb(Color color) => Mathf.RoundToInt(color.r * 255) << 16 | Mathf.RoundToInt(color.g * 255) << 8 | Mathf.RoundToInt(color.b * 255);
    public static Color Resolve(string name, Color original)
    {
        // Preserve exact float colors (and alpha) in original mode and for unknown/unobserved values.
        if (!Active || ColorVisionPalette.Index(name) < 0) return original;
        Color result = FromRgb(ColorVisionPalette.Get(GameSettings.ColorVisionMode, name, ToRgb(original)));
        result.a = original.a;
        return result;
    }
    public static Color Foreground(Color background) => FromRgb(ColorVisionPalette.BestTextRgb(ToRgb(background)));
}
