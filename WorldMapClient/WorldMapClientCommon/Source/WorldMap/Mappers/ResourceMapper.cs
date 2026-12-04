using System.IO.Compression;
using BitCraft;
using BitCraft.Spacetime;
using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace WorldMapClientCommon.Source.WorldMap.Mappers;

public class ResourceMapper(AppSettings.MapperSettings_Resource resourceMapperSettings) : WorldMapper(resourceMapperSettings)
{
    public GlobalResourceMapData _resourceMapData;

    private Dictionary<Vector2Int, MegaHexTilePolygon> landMegaHexTiles = new ();
    private Dictionary<Vector2Int, MegaHexTilePolygon> waterMegaHexTiles = new ();
    public override string MetricsLabel => "Resources";

    protected override Task GenerateMapLayer()
    {
        // using var _ = Metrics.MapGenerationTime.WithLabels([MetricsLabel]).NewTimer();

        _resourceMapData = new GlobalResourceMapData(resourceMapperSettings.ChunkWidthMegaHex);
        
        if (resourceMapperSettings.DisplayTerrainIcons)
        {
            Logger.Info("Mapping resources . . .");

            if (AppSettings.Instance.SaveImage)
            {
                var svg = CreateSVGSurface();

                ResetTiles();
            
                FindLandAndWaterTiles();
                PlaceIcons(svg.Canvas, landMegaHexTiles, waterMegaHexTiles);
            }
            
            SaveData();
        }
        
        return Task.CompletedTask;
    }

    private void ResetTiles()
    {
        foreach (var poly in landMegaHexTiles.Values)
        {
            poly.Dispose();
        }

        foreach (var poly in waterMegaHexTiles.Values)
        {
            poly.Dispose();
        }

        landMegaHexTiles.Clear();
        waterMegaHexTiles.Clear();
    }

    private void FindLandAndWaterTiles()
    {
        var megaHexTileSize = (int)((float)TerrainChunkState.Width / resourceMapperSettings.ChunkWidthMegaHex);

        WorldMapperUtilities.IterateOverWorldAndDo(resourceMapperSettings.ImageSize, Width, Height,
            resourceMapperSettings.ChunkWidthMegaHex, resourceMapperSettings.HexOrientation, PlaceHex);

        return;
        
        void PlaceHex(int x, int y, float cx, float cy)
        {
            var flippedY = Height - cy;

            var foundBaseColor = CoordinateUtilities.GetChunk((int)Math.Round(cx), (int)Math.Round(flippedY), resourceMapperSettings.ImageSize,
                AppSettings.WorldSize, out var chunk, out var largeHexTile, MathUtilities.OneDivSqrt3Div2);
            if (!foundBaseColor) return;
                
            var index = chunk.GetIndex(largeHexTile);
            var elevation = chunk.GetElevation(index);
            var waterLevel = chunk.GetWaterLevel(index);
            var megaHexTile =
                new MegaHexTilePolygon(new Vector2Int(x, y), largeHexTile, new SKPath(), megaHexTileSize);
            var gridPosition = new Vector2Int(x, y);
            if (elevation > waterLevel)
            {
                landMegaHexTiles[gridPosition] = megaHexTile;
            }
            else
            {
                waterMegaHexTiles[gridPosition] = megaHexTile;
            }
        }
    }

    public void PlaceIcons(SKCanvas canvas, Dictionary<Vector2Int, MegaHexTilePolygon> landMegaHexTiles,
        Dictionary<Vector2Int, MegaHexTilePolygon> waterMegaHexTiles)
    {
        Logger.Info("Placing terrain icons . . .");

        var largeHexTileToMegaHexTileRatio = TerrainChunkState.Width / resourceMapperSettings.ChunkWidthMegaHex;
        var largeHexTileToMegaHexTileRatioHalf = (int)Math.Round(largeHexTileToMegaHexTileRatio / 2f);

        var megaHexPixelRadius = (float)resourceMapperSettings.ImageSize / AppSettings.WorldSize /
                                 resourceMapperSettings.ChunkWidthMegaHex / 2f;

        var iconSize = (megaHexPixelRadius * 2) * resourceMapperSettings.ForestIconSizeMultiplier;
        var iconSizeHalf = iconSize / 2f;
        var hexSize = AppSettings.GetLargeHexTileSize(resourceMapperSettings.ImageSize);
        var imageSize = resourceMapperSettings.ImageSize;
        
        // await GetResourcesAndLocations();

        Logger.Info("Placing icons . . .");
        
        var iconCache = new Dictionary<int, SKBitmap>();
        foreach (var megaHexTilePolygon in landMegaHexTiles.Values)
        {
            var treeCount = 0;
            // var rockCount = 0;
            var largeHexTileCount = 0;
            // var smallHexTileCount = 0;

            if (!TerrainChunkState.TryGet(megaHexTilePolygon.LargeHexTile.ChunkCoordinates,
                    out var megaHexTileChunk)) continue;
            var megaHexTileIndex = megaHexTileChunk.GetIndex(megaHexTilePolygon.LargeHexTile);
            var megaHexTileBiome = megaHexTileChunk.GetBiome(megaHexTileIndex);

            foreach (var largeHexTile in megaHexTilePolygon.LargeHexTile.CoordinatesInRadius(
                         largeHexTileToMegaHexTileRatioHalf))
            {
                if (!TerrainChunkState.TryGet(largeHexTile.ChunkCoordinates, out var chunk)) continue;
                largeHexTileCount++;

                var index = chunk.GetIndex(largeHexTile);
                var biome = chunk.GetBiome(index);

                // var hasTreeOnLargeHex = false;
                // var hasRockOnLargeHex = false;
                if (!LocationState.TryGetEntitiesOnLargeTile(largeHexTile, out var largeHexTileEntities)) continue;
                
                foreach (var resourceState in largeHexTileEntities
                                              .Select(a =>
                                                  ResourceState.TryGetResource(a.Item1, out var rs) ? rs : null)
                                              .Where(a => a != null))
                
                {
                    // smallHexTileCount++;
                    
                    var resourceDesc = resourceState.Resource;
                    if (resourceDesc == null)
                    {
                        Logger.Info("resource desc is null");
                        continue;
                    }

                    if (resourceDesc.Tag.Contains("Tree") || resourceDesc.Tag.Contains("Sapling"))
                    {
                        treeCount++;
                        // hasTreeOnLargeHex = true;
                    }
                    else if (resourceDesc.Tag.Contains("Rock") || resourceDesc.Tag.Contains("Ore"))
                    {
                        // rockCount++;
                        // hasRockOnLargeHex = true;
                    }
                }
            }

            var treePercentage = treeCount / (float)largeHexTileCount;

            if (treePercentage >
                resourceMapperSettings.TreeIconDisplayPercentageThresholdPerBiome[(int)megaHexTileBiome] &&
                MapIcons.GetForestIcon(megaHexTileBiome, out var forestIconPath))
            {
                //add icon
                var pixelPosition = CoordinateUtilities.GetPixelPositionForLargeHexTile(megaHexTilePolygon.LargeHexTile,
                    hexSize, imageSize);
                var pixelPositionX = (float)(pixelPosition.x - iconSizeHalf); //center
                var pixelPositionZ = (float)(pixelPosition.y - iconSizeHalf); //center

                // Load the forest icon image from the provided path
                if (!iconCache.TryGetValue((int)megaHexTileBiome, out var iconBitmap))
                {
                    iconBitmap = SKBitmap.Decode(forestIconPath);
                    if (iconBitmap == null)
                    {
                        Logger.Error($"Failed to load icon from path: {forestIconPath}");
                        continue;
                    }
                    iconCache[(int)megaHexTileBiome] = iconBitmap;
                }

                var aspectRatio = (float)iconBitmap.Width / iconBitmap.Height;
                
                // Create an image paint to draw the icon
                using var iconPaint = new SKPaint();

                // Draw the icon on the canvas
                canvas.DrawBitmap(iconBitmap,
                    new SKRect(pixelPositionX, pixelPositionZ, pixelPositionX + iconSize * aspectRatio,
                        pixelPositionZ + iconSize/* * aspectRatio*/),
                    iconPaint);
            }
        }
        
        //dispose
        foreach (var bitmap in iconCache.Values)
        {
            bitmap.Dispose();
        }
        iconCache.Clear();
    }

    #region Data

    private void SaveData()
    {
        var worldSize = AppSettings.WorldSize;
        var megaHexesPerChunk = resourceMapperSettings.ChunkWidthMegaHex;
        var megaHexWidth = worldSize * megaHexesPerChunk;
        var largeHexTileToMegaHexTileRatio = TerrainChunkState.Width / resourceMapperSettings.ChunkWidthMegaHex;
        var largeHexTileToMegaHexTileRatioHalf = (int)Math.Round(largeHexTileToMegaHexTileRatio / 2f);
        
        for (var x = 0; x < megaHexWidth; x++)
        {
            for (var z = 0; z < megaHexWidth; z++)
            {
                // Calculate rotated coordinates
                var newX = z;
                var newZ = x;

                var treeCount = 0;
                // var rockCount = 0;
                var largeHexTileCount = 0;
                // var smallHexTileCount = 0;
                short displayedBiome = -1;

                //get chunk
                if (CoordinateUtilities.GetChunk(newX, newZ, megaHexWidth,
                        AppSettings.WorldSize, out var megaHexTileChunk, out var megaHexTileChunkLargeHexTile,
                        MathUtilities.OneDivSqrt3Div2))
                {

                    var megaHexTileIndex = megaHexTileChunk.GetIndex(megaHexTileChunkLargeHexTile);
                    var megaHexTileBiome = megaHexTileChunk.GetBiome(megaHexTileIndex);

                    short biome = -1;
                    var hasWater = false;
                    foreach (var largeHexTile in megaHexTileChunkLargeHexTile.CoordinatesInRadius(
                                 largeHexTileToMegaHexTileRatioHalf))
                    {
                        if (!TerrainChunkState.TryGet(largeHexTile.ChunkCoordinates, out var chunk)) continue;
                        
                        var index = chunk.GetIndex(largeHexTile);
                        biome = (byte)chunk.GetBiome(index);
                        var elevation = chunk.GetElevation(index);
                        var waterLevel = chunk.GetWaterLevel(index);
                        if (elevation <= waterLevel)
                        {
                            hasWater = true;
                            break;
                        }

                        largeHexTileCount++;

                        // var hasTreeOnLargeHex = false;
                        // var hasRockOnLargeHex = false;
                        if (!LocationState.TryGetEntitiesOnLargeTile(largeHexTile, out var largeHexTileEntities)) continue;
                
                        foreach (var resourceState in largeHexTileEntities
                                                      .Select(a =>
                                                          ResourceState.TryGetResource(a.Item1, out var rs) ? rs : null)
                                                      .Where(a => a != null))
                        {
                            var resourceDesc = resourceState.Resource;
                            if (resourceDesc == null) continue;

                            if (resourceDesc.Tag.Contains("Tree") || resourceDesc.Tag.Contains("Sapling"))
                            {
                                treeCount++;
                                // hasTreeOnLargeHex = true;
                            }
                            else if (resourceDesc.Tag.Contains("Rock") || resourceDesc.Tag.Contains("Ore"))
                            {
                                // rockCount++;
                                // hasRockOnLargeHex = true;
                            }
                        }
                    }

                    if (!hasWater)
                    {
                        var treePercentage = treeCount / (float)largeHexTileCount;

                        if (treePercentage >
                            resourceMapperSettings.TreeIconDisplayPercentageThresholdPerBiome[(int)megaHexTileBiome])
                        {
                            //add biome
                            displayedBiome = biome;
                        }
                        
                        // Logger.Info($"tree count {treeCount} ({treePercentage}%)  biome {displayedBiome}");
                    }
                }

                _resourceMapData.AddResource(new GWM_Resource(displayedBiome));
            }
        }
    }
    
    protected override async Task SaveAndUploadMapData()
    {
        for (var version = 0; version <= resourceMapperSettings.Version; version++)
        {
            Logger.Info($"Saving resource map data v{version} . . .");

            var filePath = GetMapDataFilePath(version);

            await using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            await using (var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal))
            {
                _resourceMapData.Serialize(version, gzipStream);
            }

            await SaveAndUploadMapData(filePath);
        }
    }


    #endregion

}