using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.Uploaders;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace WorldMapClientCommon.Source.WorldMap.Mappers;

public abstract class WorldMapper(AppSettings.MapperSettings mapperSettings)
{
    protected int Width => mapperSettings.ImageSize;
    protected int Height => mapperSettings.ImageSize;
    public float UpdateTimeSeconds { get; private set; } = mapperSettings.UpdateTimeSeconds;
    
    public MemoryStream MapXmlMemoryStream_SVG { get; set; }
    public SKManagedWStream MapXmlStream_SVG { get; private set; }
    public SKCanvas MapCanvas_SVG { get; private set; }
    public SKSurface Surface_Bitmap { get; private set; }
    public abstract string MetricsLabel { get; }

    public virtual void Init()
    {
        _ = Start();
    }

    private async Task Start()
    {
        await GenerateAndUploadMapImage();

        while (true)
        {
            var periodicTimer = new PeriodicTimer(TimeSpan.FromSeconds(UpdateTimeSeconds));

            while (await periodicTimer.WaitForNextTickAsync())
            {
                try
                {
                    await GenerateAndUploadMapImage();
                    
                    // If the update time has changed, break the loop and restart the timer
                    if (Math.Abs(UpdateTimeSeconds - periodicTimer.Period.TotalSeconds) > 0.01) break;
                }
                catch (Exception ex)
                {
                    Logger.Error($"UpdateMap failed: {ex}");
                }
            }
        }
    }

    protected virtual async Task GenerateAndUploadMapImage()
    {
        await GenerateMapLayer();
        await SaveAndUploadImage();
        await SaveAndUploadMapData();
        
        DisposeExisting();
        CompleteGeneration();
    }
    
    protected virtual void CompleteGeneration()
    {
        
    }

    protected virtual Task SaveAndUploadMapData()
    {
        return Task.CompletedTask;
    }

    protected string GetMapDataFilePath(int version)
    {
        var exportFolder = string.IsNullOrEmpty(AppSettings.Instance.LocalFilePath) ? 
            Path.Combine(AppContext.BaseDirectory, "Export") :
            AppSettings.Instance.LocalFilePath;
        
        var fileName = $"{mapperSettings.FileNamePrefix}{(version > 0 ? $"_v{version}" : "")}";
        var filePath = Path.Combine(exportFolder, $"{fileName}.gwm");
        return filePath;
    }
    
    protected async Task SaveAndUploadMapData(string path)
    {
        //upload png
        if (!AppSettings.Instance.OnlySaveLocally &&
            AppSettings.Instance.AWSSettings.IsValid)
        {
            await S3Uploader.UploadFileAsync(path, AppSettings.Instance.AWSSettings.BucketDirectory,
                AppSettings.Instance.AWSSettings.BucketName, AppSettings.Instance.AWSSettings.ServiceURL, "application/octet-stream");
        }
    }

    protected virtual Task GenerateMapLayer()
    {
        throw new NotImplementedException();
    }

    protected SKSurface CreateSVGSurface()
    {
        if (AppSettings.Instance.SaveSVG)
        {
            MapXmlMemoryStream_SVG = new MemoryStream();
            MapXmlStream_SVG = new SKManagedWStream(MapXmlMemoryStream_SVG);
            MapCanvas_SVG = SKSvgCanvas.Create(new SKRect(0, 0, Width, Height), MapXmlStream_SVG);
        }

        Surface_Bitmap = SKSurface.Create(new SKImageInfo(Width, Height));
        return Surface_Bitmap;
    }
    
    public void SetUpdateTimeSeconds(float updateTimeSeconds)
    {
        UpdateTimeSeconds = updateTimeSeconds;
    }

    private async Task SaveAndUploadImage()
    {
        if (!AppSettings.Instance.SaveImage) return;
        
        var svgBitMap = Surface_Bitmap;
        svgBitMap.Flush();
        
        // Ensure export directory exists 
        var exportFolder = string.IsNullOrEmpty(AppSettings.Instance.LocalFilePath) ? 
            Path.Combine(AppContext.BaseDirectory, "Export") :
            AppSettings.Instance.LocalFilePath;
        Directory.CreateDirectory(exportFolder);
        
        var fileName = $"{mapperSettings.FileNamePrefix}";
        var filePathPNG = Path.Combine(exportFolder, $"{fileName}.png");

        Logger.Info($"Saving map to {filePathPNG}");

        // Create Bitmap & Render SVG
        var filePathSVG = Path.Combine(exportFolder, $"{fileName}.svg");

        SaveImageFiles(filePathSVG, filePathPNG);

        if (!AppSettings.Instance.OnlySaveLocally &&
            AppSettings.Instance.AWSSettings.IsValid)
        {
            if (AppSettings.Instance.SavePNG)
            {
                //upload png
                await S3Uploader.UploadFileAsync(filePathPNG, AppSettings.Instance.AWSSettings.BucketDirectory,
                    AppSettings.Instance.AWSSettings.BucketName, AppSettings.Instance.AWSSettings.ServiceURL, "image/png");
            }
            
            if (AppSettings.Instance.SaveSVG)
            {
                await S3Uploader.UploadFileAsync(filePathSVG, AppSettings.Instance.AWSSettings.BucketDirectory,
                    AppSettings.Instance.AWSSettings.BucketName, AppSettings.Instance.AWSSettings.ServiceURL, "image/svg+xml");

            }
        }
    }

    private void SaveImageFiles(string filePathSVG, string filePathPNG)
    {
        if (AppSettings.Instance.SavePNG)
        {
            ImageFileManager.SaveSurfaceAsPng(Surface_Bitmap, filePathPNG, Width, Height);
        }

        Metrics.MapFileSize.WithLabels([MetricsLabel]).Observe(new FileInfo(filePathPNG).Length / 1024d);
            
        if (AppSettings.Instance.SaveSVG)
        {
            Logger.Info($"Saving map to {filePathSVG}");

            //prepare for export
            MapCanvas_SVG.Flush();
            MapXmlStream_SVG.Flush();
            
            MapCanvas_SVG.Dispose();
            MapCanvas_SVG = null;

            MapXmlStream_SVG.Dispose();
            MapXmlStream_SVG = null;
            
            ImageFileManager.SaveSvg(MapXmlMemoryStream_SVG, filePathSVG, Width, Height);
        }
    }
    
    private void DisposeExisting()
    {
        Surface_Bitmap?.Dispose();
        Surface_Bitmap = null;

        MapCanvas_SVG?.Dispose();
        MapCanvas_SVG = null;

        MapXmlStream_SVG?.Dispose();
        MapXmlStream_SVG = null;

        MapXmlMemoryStream_SVG?.Dispose();
        MapXmlMemoryStream_SVG = null;
    }
}