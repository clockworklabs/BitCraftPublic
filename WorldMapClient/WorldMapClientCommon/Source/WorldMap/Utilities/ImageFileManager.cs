using SkiaSharp;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class ImageFileManager
{
    public static void SaveSurfaceAsPng(SKSurface surface, string filePath, int width, int height)
    {
        // Snapshot the surface to create an image
        using var image = surface.Snapshot();

        // Encode the image as PNG
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        // Save the encoded data to a file
        using var stream = File.OpenWrite(filePath);
        data.SaveTo(stream);
    }
    
    public static void SaveSvg(MemoryStream memoryStream, string filePathSvg, int width, int height)
    {
        memoryStream.Position = 0;

        using var fileStream = File.Create(filePathSvg);
        memoryStream.CopyTo(fileStream);
    }
}