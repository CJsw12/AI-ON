using System;

// Display palettes, not a simulation of a user's vision and not a medical correction.
// Categorical colors draw on Tol/Okabe-Ito choices, with game-specific luminance spacing.
// Reference: https://sronpersonalpages.nl/~pault/ ; actual user evaluation is still required.
public static class ColorVisionPalette
{
    public static readonly string[] ModeNames = { "기본", "적색약 보조", "녹색약 보조", "청황색각 보조" };
    public static readonly string[] Names = { "빨강", "파랑", "초록", "노랑", "보라", "분홍", "무색" };
    public static readonly int[] OriginalPreview = { 0xE64D59, 0x4073F2, 0x66CC73, 0xFFD940, 0x9966BF, 0xFF73B3, 0xEBF2FF };
    // red, blue, green, yellow, purple, pink, clear. Same observed name always maps identically.
    static readonly int[,] Colors = {
        { 0xE64D59, 0x4073F2, 0x66CC73, 0xFFD940, 0x9966BF, 0xFF73B3, 0xEBF2FF },
        { 0xE69F00, 0x0072B2, 0x56B4E9, 0xF0E442, 0x332288, 0xCC79A7, 0xF2F2F2 },
        { 0xD55E00, 0x0072B2, 0x56B4E9, 0xF0E442, 0x332288, 0xCC79A7, 0xF2F2F2 },
        { 0xCC3311, 0x33BBEE, 0x117733, 0xEECC66, 0x332288, 0xEE7733, 0xF2F2F2 }
    };

    public static int NormalizeMode(int mode) { return mode >= 0 && mode < 4 ? mode : 0; }
    public static int Index(string name)
    {
        switch (name)
        {
            case "red": case "빨강": case "빨간색": case "붉은색": return 0;
            case "blue": case "파랑": case "파란색": case "푸른색": return 1;
            case "green": case "초록": case "초록색": return 2;
            case "yellow": case "노랑": case "노란색": return 3;
            case "purple": case "보라": case "보라색": return 4;
            case "pink": case "분홍": case "분홍색": return 5;
            case "clear": case "무색": return 6;
            default: return -1;
        }
    }
    public static int Get(int mode, string observedName, int originalRgb)
    {
        mode = NormalizeMode(mode);
        int index = Index(observedName);
        return mode == 0 || index < 0 ? originalRgb : Colors[mode, index];
    }
    static double Linear(int value)
    {
        double c = value / 255.0;
        return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
    }
    public static double Luminance(int rgb)
    {
        return .2126 * Linear((rgb >> 16) & 255) + .7152 * Linear((rgb >> 8) & 255) + .0722 * Linear(rgb & 255);
    }
    public static double ContrastRatio(int a, int b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }
    public static int BestTextRgb(int background)
    {
        return ContrastRatio(background, 0) >= ContrastRatio(background, 0xFFFFFF) ? 0 : 0xFFFFFF;
    }
}
