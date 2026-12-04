using System.IO.Compression;
using BitCraft;
using BitCraft.Spacetime;
using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace WorldMapClientCommon.Source.WorldMap.Mappers;

public class TerrainMapper(AppSettings.MapperSettings_Terrain terrainMapperSettings)
    : WorldMapper(terrainMapperSettings)
{
    public GlobalTerrainMapData _terrainMapData;
    
    private Dictionary<Vector2Int, MegaHexTilePolygon> _landMegaHexTiles = new();
    private Dictionary<Vector2Int, MegaHexTilePolygon> _waterMegaHexTiles = new();
    public override string MetricsLabel => "Terrain";
    
    protected override Task GenerateMapLayer()
    {
        // using var _ = Metrics.MapGenerationTime.WithLabels([MetricsLabel]).NewTimer();

        if (AppSettings.Instance.SaveImage)
        {
            var svg = CreateSVGSurface();
            ResetTiles();
            MapTerrain(svg);

            if (terrainMapperSettings.OutlineLandAreas)
            {
                OutlineLandAreas(svg.Canvas);
            }
        }

        _terrainMapData = new GlobalTerrainMapData(terrainMapperSettings.ChunkWidthMegaHex);
        SaveData();

        return Task.CompletedTask;
    }

    #region HEXES
    
    private void ResetTiles()
    {
        foreach (var poly in _landMegaHexTiles.Values)
        {
            poly.Dispose();
        }

        foreach (var poly in _waterMegaHexTiles.Values)
        {
            poly.Dispose();
        }

        _landMegaHexTiles.Clear();
        _waterMegaHexTiles.Clear();
    }

    private void MapTerrain(SKSurface svg)
    {
        Logger.Info("Mapping terrain . . .");
        var canvas = svg.Canvas;
        var worldSize = AppSettings.WorldSize;

        // clear background
        SVGUtilities.CreateBackground(canvas, Width, Height, SKColors.Transparent, SKColors.Transparent, 2);

        var imageScale = terrainMapperSettings.ImageSize;
        var megaHexPixelRadius = (float)terrainMapperSettings.ImageSize / worldSize /
                                 terrainMapperSettings.ChunkWidthMegaHex / 2f;
        var megaHexPixelRadiusWithBuffer = megaHexPixelRadius + terrainMapperSettings.MegaHexTilePixelRadiusBuffer;
        var blendRadius =
            terrainMapperSettings.TerrainColorBlendRadius * megaHexPixelRadius; // Set the biome blending radius

        var megaHexTileSize = (int)((float)TerrainChunkState.Width / terrainMapperSettings.ChunkWidthMegaHex);

        // Create background
        var backgroundColor = SKColors.Transparent;
        SVGUtilities.CreateBackground(canvas, Width, Height, backgroundColor, backgroundColor, 2);

        var saveSVG = AppSettings.Instance.SaveSVG;
        var hexOrientation = terrainMapperSettings.HexOrientation;

        WorldMapperUtilities.IterateOverWorldAndDo(terrainMapperSettings.ImageSize, Width, Height, terrainMapperSettings.ChunkWidthMegaHex, 
            hexOrientation, PlaceHex);
        return;

        void PlaceHex(int x, int y, float cx, float cy)
        {
            var flippedY = Height - cy;
            var foundBaseColor = GetHexColor(cx, flippedY, imageScale, blendRadius, out var chunk,
                out var largeHexTile,
                out var color);

            var hexPoly = SVGUtilities.DrawHexagon(cx, cy, megaHexPixelRadiusWithBuffer, hexOrientation);
            SVGUtilities.DrawHexagonPathToCanvas(canvas, hexPoly, color);
            if (saveSVG)
            {
                SVGUtilities.DrawHexagonPathToCanvas(MapCanvas_SVG, hexPoly, color);
            }

            if (foundBaseColor)
            {
                var index = chunk.GetIndex(largeHexTile);
                var elevation = chunk.GetElevation(index);
                var waterLevel = chunk.GetWaterLevel(index);
                var megaHexTile =
                    new MegaHexTilePolygon(new Vector2Int(x, y), largeHexTile, hexPoly, megaHexTileSize);
                var gridPosition = new Vector2Int(x, y);
                if (elevation > waterLevel)
                {
                    _landMegaHexTiles[gridPosition] = megaHexTile;
                }
                else
                {
                    _waterMegaHexTiles[gridPosition] = megaHexTile;
                }
            }
        }
    }

    private bool GetHexColor(float x, float z, int imageScale, float blendRadius, out TerrainChunkState chunk, out LargeHexTile largeHexTile, out SKColor color, bool adjustByElevation = true)
    {
        var foundBaseColor = GetColor((int)Math.Round(x), (int)Math.Round(z), imageScale, out  chunk,
            out  largeHexTile, out color);
        if (chunk == null) //Happens for chunks in regions that aren't initialized
        {
            return false;
        }
        var index = chunk.GetIndex(largeHexTile);
        var landType = WorldMapperUtilities.GetLandTypeFromSurfaceType(chunk.GetWaterBodyType(index));
        
        if (foundBaseColor &&
            blendRadius > 0 &&
            landType != (byte)GlobalHexTypeCode.Ocean &&
            !terrainMapperSettings.UseTerrainColor &&
            terrainMapperSettings.BlendTerrainColors)
        {
            color = GetBlendedBiomeColor(x, z, blendRadius);
        }

        if (terrainMapperSettings.UseGrayscale)
        {
            color = ColorUtilities.ToGrayscale(color);
        }

        if (foundBaseColor &&
            adjustByElevation)
        {
            var elevation = chunk.GetElevation(index);
            var waterLevel = chunk.GetWaterLevelInt(index);
            color = ColorUtilities.AdjustColorByElevation(color, elevation - waterLevel,
                terrainMapperSettings.MinElevation, terrainMapperSettings.MaxElevation,
                terrainMapperSettings.UnderwaterColorPower, terrainMapperSettings.TerrainColorSoftener,
                terrainMapperSettings.ElevationColorLightenMultiplierMax);
        }

        return foundBaseColor;
    }

    private SKColor GetBlendedBiomeColor(float cx, float cy, float blendRadius)
    {
        var samples = 0;
        var totalWeight = 0f;
        float rSum = 0f, gSum = 0f, bSum = 0f;

        var imageScale = terrainMapperSettings.ImageSize;
        // Iterate through nearby points within blendRadius
        for (var dx = -blendRadius; dx <= blendRadius; dx += blendRadius / 3f)
        {
            for (var dy = -blendRadius; dy <= blendRadius; dy += blendRadius / 3f)
            {
                var sampleX = cx + dx;
                var sampleY = cy + dy;
                var distance = MathF.Sqrt(dx * dx + dy * dy);

                if (distance > blendRadius || distance == 0) continue;

                if (!GetColor((int)Math.Round(sampleX), (int)Math.Round(sampleY), imageScale, out _, 
                        out var _, out var sampleColor)) continue;

                var weight = MathF.Exp(-(distance * distance) / (2 * blendRadius * blendRadius));
                totalWeight += weight;

                rSum += sampleColor.Red * weight;
                gSum += sampleColor.Green * weight;
                bSum += sampleColor.Blue * weight;
                samples++;
            }
        }

        // Logger.Info($"samples {samples}");
        if (samples == 0 || totalWeight < 0.0001f) return SKColors.Black;

        return ColorUtilities.FromArgb(255, (byte)(rSum / totalWeight), (byte)(gSum / totalWeight),
            (byte)(bSum / totalWeight));
    }

    private bool GetColor(int pixelX, int pixelY, int scale, out TerrainChunkState chunk,
        out LargeHexTile largeHexTile, out SKColor color)
    {
        color = SKColors.Transparent;
        if (!CoordinateUtilities.GetChunk(pixelX, pixelY, scale,
                AppSettings.WorldSize, out chunk, out largeHexTile, MathUtilities.OneDivSqrt3Div2))
        {
            // Logger.Error($"Coordinate {pixelX}, {pixelY} is out of range.");
            return false; //todo default color?
        }

        return GetColor(chunk, largeHexTile, out color);
    }

    private bool GetColor(TerrainChunkState chunk, LargeHexTile largeHexTile, out SKColor color)
    {
        color = SKColors.Transparent;

        try
        {
            //get mega hex
            var index = chunk.GetIndex(largeHexTile);

            // Logger.Info($"{index}: e: {elevation}, w: {waterLevel}");
            var landType = WorldMapperUtilities.GetLandTypeFromSurfaceType(chunk.GetWaterBodyType(index));

            if (terrainMapperSettings.UseTerrainColor)
            {
                color = SKColor.Parse(landType != (byte)GlobalHexTypeCode.Land
                    ? terrainMapperSettings.WaterColor
                    : terrainMapperSettings.TerrainColor);
            }
            else
            {

                var biome = chunk.GetBiome(index);
                // Logger.Info($"Biome for {chunk.ChunkIndex} is {biome}");

                // Logger.Info($"Elevation {elevation-waterLevel}");
                color = SKColor.Parse(landType != (byte)GlobalHexTypeCode.Land
                    ? terrainMapperSettings.WaterColor
                    : terrainMapperSettings.BiomeColors[(byte)biome]);
            }

            return true;
        }
        catch (Exception e)
        {
            Logger.Info($"Error! {e}");
            return false;
        }
    }

    #endregion

    #region OUTLINE

    private void OutlineLandAreas(SKCanvas canvas)
    {
        //get points and clip
        var strokeColor = SKColor.Parse(terrainMapperSettings.LandAreaOutlineStrokeColor);
        var strokeWidth = terrainMapperSettings.LandAreaOutlineStrokeWidth;

        //don't outline if zero width/alpha
        if (strokeWidth <= 0 ||
            strokeColor.Alpha == 0) return;
        
        Logger.Info("Outlining land areas . . .");

        //flood fill land areas and find outline mega hexes
        var landAreas = FindContiguousAreas();
        var saveSVG = AppSettings.Instance.SaveSVG;

        //create land area outlines
        foreach (var megaHexTileArea in landAreas)
        {
            var polygons = megaHexTileArea.MegaHexTilePolygons.Select(a => a.Value.Polygon).ToList();
            var outline = SvgHexOutliner.OutlineHexagonGroups(polygons, out var mergedPolygons);
            
            // Draw outline
            using var outlinePaint = new SKPaint();
            outlinePaint.Style = SKPaintStyle.Stroke;
            outlinePaint.Color = strokeColor;
            outlinePaint.StrokeWidth = strokeWidth;
            outlinePaint.IsAntialias = true;
            canvas.DrawPath(outline, outlinePaint);
            if (saveSVG)
            {
                MapCanvas_SVG?.DrawPath(outline, outlinePaint);
            }
        }
    }

    private List<MegaHexTilePolygonArea> FindContiguousAreas()
    {
        var contiguousAreas = new List<MegaHexTilePolygonArea>();

        var visited = new HashSet<LargeHexTile>();
        var areaRemaining = _landMegaHexTiles.Values.ToList();

        while (areaRemaining.Any())
        {
            var next = areaRemaining.First();
            areaRemaining.RemoveAt(0);

            if (visited.Contains(next.LargeHexTile)) continue;

            var outline = new MegaHexTilePolygonArea();

            var floodFillRemaining = new List<MegaHexTilePolygon>() { next };
            while (floodFillRemaining.Any())
            {
                var floodNext = floodFillRemaining.First();
                floodFillRemaining.RemoveAt(0);

                if (!visited.Add(floodNext.LargeHexTile)) continue;

                //only add if no
                foreach (var neighbor in floodNext.AllNeighbors)
                {
                    if (!_landMegaHexTiles.TryGetValue(neighbor, out var neighborPoly))
                    {
                        //neighbor not in empire, current is perimeter
                    }
                    else
                    {
                        outline.AddPolygon(floodNext);
                        floodFillRemaining.Add(neighborPoly);
                    }
                }
            }

            contiguousAreas.Add(outline);
        }

        return contiguousAreas;
    }

    #endregion
    
    #region Data
    
    private void SaveData()
    {
        var worldSize = AppSettings.WorldSize;
        var megaHexesPerChunk = terrainMapperSettings.ChunkWidthMegaHex;
        var megaHexWidth = worldSize * megaHexesPerChunk;
        
        var minElevation = (float)terrainMapperSettings.MinElevation;
        var maxElevation = (float)terrainMapperSettings.MaxElevation;
        
        for (var x = 0; x < megaHexWidth; x++)
        {
            for (var z = 0; z < megaHexWidth; z++)
            {
                var newX = z;
                var newZ = x;
        
                var foundBaseColor = GetHexColor(newX, newZ, megaHexWidth, 0, out var chunk,
                    out var largeHexTile, out var color, false); //elevation handled on client

                byte landType;
                short elevation;
                if (foundBaseColor)
                {
                    var index = chunk.GetIndex(largeHexTile);
                    var surfaceType = chunk.GetWaterBodyType(index);
                    elevation = (short)(chunk.GetElevation(index) - chunk.GetWaterLevelShort(index));
                    
                    landType = WorldMapperUtilities.GetLandTypeFromSurfaceType(surfaceType);
                }
                else
                {
                    color = new SKColor(0, 0, 0, 0);
                    landType = 0;
                    elevation = 0;
                }

                // Logger.Info($"Color at {newX},{newZ} => {largeHexTile.ToOffsetCoordinates()} - {color.ToULong()}");
                var elevationNormalized = Math.Clamp((elevation - minElevation) / (maxElevation - minElevation), 0f, 1f); //0 - 1
                _terrainMapData.AddHex(new GWM_Hex(color.ToULong(), landType, elevationNormalized));
            }
        }
    }
    
    protected override async Task SaveAndUploadMapData()
    {
        for (var version = 0; version <= terrainMapperSettings.Version; version++)
        {
            Logger.Info($"Saving terrain map data v{version} . . .");

            //
            if (version == 0)
            {
                var minElevation = (float)terrainMapperSettings.MinElevation;
                var maxElevation = (float)terrainMapperSettings.MaxElevation;
                var underwaterColorPower = terrainMapperSettings.UnderwaterColorPower;
                var terrainColorSoftener = terrainMapperSettings.TerrainColorSoftener;
                var elevationLightingMultiplierMax = terrainMapperSettings.ElevationColorLightenMultiplierMax;
                
                //apply elevation in v0 (elevation passed with hex in v1+)
                for (var i = 0; i < _terrainMapData.Hexes.Count; i++)
                {
                    var hex = _terrainMapData.Hexes[i];
                    
                    var colorPacked = (uint)hex.Color;
                    var original = (SKColor)colorPacked;
                    
                    var elevation = Mathf.Lerp(minElevation, maxElevation, hex.ElevationNormalized);
                    original = ColorUtilities.AdjustColorByElevation(original, elevation, minElevation, maxElevation,
                        underwaterColorPower, terrainColorSoftener, elevationLightingMultiplierMax);

                    if (hex.LandType == (byte)GlobalHexTypeCode.Ocean)
                    {
                        original = original.WithAlpha(200);
                    }
                    
                    hex.Color = original.ToULong();
                    _terrainMapData.Hexes[i] = hex;
                }
            }
            
            var filePath = GetMapDataFilePath(version);

            await using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            await using (var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal))
            {
                _terrainMapData.Serialize(version, gzipStream);
            }

            await SaveAndUploadMapData(filePath);
        }

    }
    
    #endregion
}