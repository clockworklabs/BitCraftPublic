using SkiaSharp;
using WorldMapClientCommon.Config;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels;

public static class FontManager
{
    private static readonly List<SKTypeface> CustomFonts = new();

    public static string FontFamily => AppSettings.Instance.FontFamily;

    public static void InitializeFonts()
    {
        var fontPath = Path.Combine(AppContext.BaseDirectory,"Resources", "Fonts", AppSettings.Instance.FontFamilyFileName);
        
        if (File.Exists(fontPath))
        {
            var typeface = SKTypeface.FromFile(fontPath);
            if (typeface != null)
            {
                CustomFonts.Add(typeface);
                Console.WriteLine($"Loaded font: {AppSettings.Instance.FontFamilyFileName}");
            }
        }
        else
        {
            Console.WriteLine($"Font file not found: {fontPath}");
        }
    }

    public static SKTypeface GetCustomFont()
    {
        return CustomFonts.Count > 0 ? CustomFonts[0] : SKTypeface.Default;
    }

    public static SKTypeface GetCustomFont(string fontFamily)
    {
        return CustomFonts.FirstOrDefault(a=>a.FamilyName == fontFamily) ?? SKTypeface.Default;
    }
}