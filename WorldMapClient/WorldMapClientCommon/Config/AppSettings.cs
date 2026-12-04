using BitCraft.Spacetime;
using WorldMapClientCommon.Source.WorldMap;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;

namespace WorldMapClientCommon.Config;

public class AppSettings
{
    public static int WorldSize => (short)Math.Ceiling(Math.Sqrt(ExplorationChunksState.TotalChunks));

    public static AppSettings Instance { get; set; } = null!;

    public string AuthToken { get; set; }

    public bool SavePNG { get; set; }

    public string FontFamily { get; set; } = "";
    public string FontFamilyFileName { get; set; } = "";
    public ulong DebugEntityId { get; set; }
    public string Environment { get; set; } = "";
    public string GlobalServer { get; set; } = "";
    public string GlobalModule { get; set; } = "";
    public string PrometheusHostname { get; set; } = "localhost";

    public string LocalFilePath { get; set; } = "";

    public bool OnlySaveLocally { get; set; }
    public bool SaveSVG { get; set; }

    public MapperSettings_Terrain TerrainMapperSettings { get; set; } = new();
    public MapperSettings_Settlement SettlementMapperSettings { get; set; } = new();
    public MapperSettings_Empire EmpireMapperSettings { get; set; } = new();
    public MapperSettings_Resource ResourceMapperSettings { get; set; } = new();

    public AWS AWSSettings { get; set; } = new();
    public bool SaveImage => SavePNG || SaveSVG;

    public static float GetLargeHexTileSize(int imageSize) => (float)imageSize / WorldSize / TerrainChunkState.Width;

    public static float GetSmallHexTileSize(int imageSize) => GetLargeHexTileSize(imageSize) / 3f;
    public static float GetLargeHexTileRadius(int imageSize) => GetLargeHexTileSize(imageSize) * .57735f;
    
    public class AWS
    {
        public string AccessKey { get; set; } = "";
        public string SecretKey { get; set; } = "";
        public string ServiceURL { get; set; } = "";
        public string BucketName { get; set; } = "";
        public string BucketDirectory { get; set; } = "";
        public bool IsValid  => !string.IsNullOrEmpty(AccessKey) &&
                                !string.IsNullOrEmpty(SecretKey) &&
                                !string.IsNullOrEmpty(ServiceURL) &&
                                !string.IsNullOrEmpty(BucketName) &&
                                !string.IsNullOrEmpty(BucketDirectory);
    }
    
    public class MapperSettings_Terrain : MapperSettings
    {
        public string[] BiomeColors { get; set; } = [];
        public float MegaHexTilePixelRadiusBuffer { get; set; }
        public string WaterColor { get; set; } = "";
        public int MinElevation { get; set; }
        public int MaxElevation { get; set; }
        public float UnderwaterColorPower { get; set; }
        public float TerrainColorSoftener { get; set; }
        public bool UseGrayscale { get; set; }
        public string TerrainColor { get; set; } = "";
        public bool UseTerrainColor { get; set; }
        public string LandAreaOutlineStrokeColor { get; set; } = "";
        public float LandAreaOutlineStrokeWidth { get; set; }
        public bool BlendTerrainColors { get; set; }
        public float TerrainColorBlendRadius { get; set; }
        public bool OutlineLandAreas { get; set; }
        public float ElevationColorLightenMultiplierMax { get; set; }
        public HexOrientation HexOrientation { get; set; }
    }

    public class MapperSettings_Resource : MapperSettings
    {
        public bool DisplayTerrainIcons { get; set; }
        public float[] TreeIconDisplayPercentageThresholdPerBiome { get; set; } = [];
        public int MountainIconElevationThreshold { get; set; }
        public float MountainIconElevationPercentageThreshold { get; set; }
        public float ForestIconSizeMultiplier { get; set; }
        public int ChunksPerQuery_Locations { get; set; }
        public HexOrientation HexOrientation { get; set; }
        public int TimeMsBetweenEachLocationSubscription { get; set; }
    }

    public class MapperSettings_Empire : MapperSettings
    {
        public int EmpireAreaCombineDistanceInLargeHexTilesScaled => (int)(AreaCombineDistanceInLargeHexTiles *
                                                                           (TerrainChunkState.Width / (float)ChunkWidthMegaHex));
        public bool DebugMapLabels { get; set; }   

        public float LabelFillAlpha { get; set; }
        public float LabelOutlineAlpha { get; set; }
        public int AreaLargeHexTileCountDisplayThreshold { get; set; }
        public float MegaHexTilePixelRadiusBuffer { get; set; }

        public int AreaCombineDistanceInLargeHexTiles { get; set; }
        public float ConvexHullTolerance { get; set; }
        
        //AREA
        public float AreaOutlineStrokeWidth { get; set; }
        public float AreaLabelTextStrokeWidth { get; set; }
        public float AreaLabelFontSizeMultiplier { get; set; }
        public float AreaLabelLetterSpacingMultiplier { get; set; }
        public float AreaLabelMinFontSize { get; set; }
        public int AreaLabelAreaCountThreshold { get; set; }
        public string AreaLabelTextStrokeColor { get; set; } = "";
        public float AreaLabelTextStrokeOpacity { get; set; }
        public float AreaLabelTextDropShadowOffsetMultiplierX { get; set; }
        public float AreaLabelTextDropShadowOffsetMultiplierY { get; set; }
        public float AreaLabelTextDropShadowOpacity { get; set; }
        public string AreaLabelDropShadowColor { get; set; } = "";
        public float AreaLabelTextFillAlpha { get; set; }
        public float AreaLabelMaxFontSize { get; set; }
        public float AreaLabelLineSimplificationTolerance { get; set; }
        public int AreaLabelLineSimplificationWindow { get; set; }
        public PathfindingStrategyCode AreaLabelPathFitnessFunctionStrategy { get; set; } = PathfindingStrategyCode.Longest;
        public float AreaLabelPathFitnessFunctionBorderPenalty { get; set; }
        public float AreaLabelPathFitnessFunctionVerticalPenalty { get; set; }
        public float AreaLabelPathFitnessFunctionAnglePenalty { get; set; }
        public int AreaLabelPerimeterPointCountMin { get; set; }
        public int AreaLabelPerimeterPointCountMax { get; set; }
        public float AreaLabelPerimeterPointCountMultiplier { get; set; }
        public float AreaLabelPathOffset { get; set; }
        public float AreaLabelMeasurementStep { get; set; }
        
        //VORONOI
        public float VoronoiInteriorPointCountMultiplier { get; set; }
        public int VoronoiInteriorPointCountMin { get; set; }
        public int VoronoiInteriorPointCountMax { get; set; }
        public float VoronoiBoundaryPointCountMultiplier { get; set; }
        public int VoronoiBoundaryPointCountMin { get; set; }
        public int VoronoiBoundaryPointCountMax { get; set; }
        public float VoronoiInteriorPointPaddingPercentage { get; set; }
        public float VoronoiPlaneDistanceTolerance { get; set; }
        public float VoronoiBoundaryPadding { get; set; }
        public HexOrientation HexOrientation { get; set; }
    }

    public class MapperSettings_Settlement : MapperSettings
    {
        public bool DisplaySettlements { get; set; }
        public float IconSize { get; set; }
        public string LabelColorFill { get; set; } = "";
        public string LabelColorStroke { get; set; } = "";
        public float LabelStrokeWidth { get; set; }
        public float IconLabelHorizontalOffset { get; set; }
        public float IconLabelVerticalOffset { get; set; }
        public float LabelFontSize { get; set; }
        public float LabelStrokeOpacity { get; set; }
        public int SettlementNumTilesDisplayThreshold { get; set; }
    }

    public class MapperSettings
    {
        public int Version { get; set; }
        public string FileNamePrefix { get; set; } = "";
        public bool SimulateData { get; set; }
        public int ImageSize { get; set; }
        public int ChunkWidthMegaHex { get; set; }
        public float UpdateTimeSeconds { get; set; }
    }
}
