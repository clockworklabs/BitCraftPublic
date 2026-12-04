using SkiaSharp;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class ColorUtilities
{
    private static readonly Random _random = new();

    public static SKColor GetRandomColor()
    {
        return new SKColor((byte)_random.Next(256), (byte)_random.Next(256), (byte)_random.Next(256));
    }

    public static SKColor AdjustColorByElevation(SKColor color, float elevation, float minElevation, float maxElevation,
        float underwaterColorPower, float terrainColorSoftener, float elevationLightingMultiplierMax)
    {
        // Normalize elevation to a range from -1 to +1
        var normalized = Math.Clamp((elevation - minElevation) / (maxElevation - minElevation) * 2f - 1f, -1f, 1f);

        if (normalized < 0) // Underwater
        {
            // Apply underwater darkening effect
            var darkenMultiplier = 1f - MathF.Pow(1f + normalized, underwaterColorPower);
            return DarkenColor(color, darkenMultiplier);
        }
        else // Land (above water)
        {
            // Apply softener effect to smooth out brightness changes
            var lightenMultiplier = 1f - MathF.Pow(1f - normalized, terrainColorSoftener);
            return LightenColor(color, lightenMultiplier, elevationLightingMultiplierMax);
        }
    }

    public static SKColor DarkenColor(SKColor color, float multiplier)
    {
        multiplier = Math.Clamp(multiplier, 0f, 1f);

        var r = (byte)Math.Clamp(color.Red * (1 - multiplier), 0, 255);
        var g = (byte)Math.Clamp(color.Green * (1 - multiplier), 0, 255);
        var b = (byte)Math.Clamp(color.Blue * (1 - multiplier), 0, 255);

        return new SKColor(r, g, b, color.Alpha);
    }

    public static SKColor LightenColor(SKColor color, float multiplier, float multiplierMax = 0.4f)
    {
        multiplier = Math.Clamp(multiplier, 0f, multiplierMax);

        var r = (byte)Math.Clamp(color.Red * (1 - multiplier) + 255 * multiplier, 0, 255);
        var g = (byte)Math.Clamp(color.Green * (1 - multiplier) + 255 * multiplier, 0, 255);
        var b = (byte)Math.Clamp(color.Blue * (1 - multiplier) + 255 * multiplier, 0, 255);

        return new SKColor(r, g, b, color.Alpha);
    }

    public static SKColor ToGrayscale(SKColor color)
    {
        // Use luminance formula to get perceived brightness
        var gray = (byte)(color.Red * 0.299 + color.Green * 0.587 + color.Blue * 0.114);
        return new SKColor(gray, gray, gray, color.Alpha);
    }

    public static SKColor BlendColors(params SKColor[] colors)
    {
        if (colors.Length == 0) return SKColors.Black;

        int totalR = 0, totalG = 0, totalB = 0, count = 0;

        foreach (var color in colors)
        {
            if (color.Alpha == 0) continue; // Skip transparent colors
            totalR += color.Red;
            totalG += color.Green;
            totalB += color.Blue;
            count++;
        }

        if (count == 0) return SKColors.Black;

        return new SKColor((byte)(totalR / count), (byte)(totalG / count), (byte)(totalB / count), 255);
    }

    public static SKColor FromArgb(int? argb)
    {
        if (!argb.HasValue) return SKColors.Transparent; // Default fallback

        var colorValue = (uint)argb.Value;
        var a = (byte)((colorValue >> 24) & 0xFF);
        var r = (byte)((colorValue >> 16) & 0xFF);
        var g = (byte)((colorValue >> 8) & 0xFF);
        var b = (byte)(colorValue & 0xFF);

        return new SKColor(r, g, b, a);
    }

    public static SKColor FromArgb(byte a, byte r, byte g, byte b)
    {
        return new SKColor(r, g, b, a);
    }

    public static int ToArgb(this SKColor color)
    {
        return (color.Alpha << 24) | (color.Red << 16) | (color.Green << 8) | color.Blue;
    }

}