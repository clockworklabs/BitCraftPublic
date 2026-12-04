using BitCraft;
using QuikGraph;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace WorldMapClientCommon.Source.WorldMap.EmpireArea;

public class EmpireAreaCluster(ulong empireEntityId)
{
    public ulong EmpireEntityId => empireEntityId;
    public int AreaCount => Areas.Sum(a => a.Area.Count);
    public float LetterSpacing;
    public float FontSize;

    public List<EmpireArea> Areas = [];
    public List<LargeHexTile> AreaOutline = [];
    public List<Vector2> AreaLabelPath = [];
    public List<Vector2> AreaPolygonPoints = [];
    public UndirectedGraph<VoronoiNode, Edge<VoronoiNode>> VoronoiGraph = new();
    public bool FlippedText;
    
    public void AddArea(EmpireArea area)
    {
        Areas.Add(area);
    }

    public bool IsCloseTo(EmpireArea targetArea, int distance)
    {
        foreach (var area in Areas)
        {
            if (area.IsCloseTo(targetArea, distance)) return true;
        }
        
        return false;
    }

    public void MergeWith(EmpireAreaCluster cluster)
    {
        foreach (var area in cluster.Areas)
        {
            AddArea(area);
        }
    }

    public void SetAreaOutline(List<LargeHexTile> areaOutline)
    {
        AreaOutline = areaOutline;
    }

    public void UpdateAreaOutline()
    {
        SetAreaOutline(EmpireAreaOutliner.GetAreaOutline(Areas));
    }

    public void UpdateAreaLabelProperties()
    {
        var settings = AppSettings.Instance.EmpireMapperSettings;

        //get points on path
        var areaPolygonPoints = CoordinateUtilities.GetPointsAlongAreaPerimeter(AreaOutline,
            settings.AreaLabelPerimeterPointCountMin,
            settings.AreaLabelPerimeterPointCountMax,
            settings.AreaLabelPerimeterPointCountMultiplier,
            AppSettings.GetLargeHexTileSize(settings.ImageSize),
            settings.ImageSize);
        SetAreaPolygon(areaPolygonPoints);

        SetVoronoiGraph(MapAreaLabeler.GenerateVoronoiGraph(AreaPolygonPoints, settings.VoronoiBoundaryPointCountMin,
            settings.VoronoiBoundaryPointCountMax,
            settings.VoronoiBoundaryPointCountMultiplier, settings.VoronoiBoundaryPadding, 
            settings.VoronoiInteriorPointCountMin, settings.VoronoiInteriorPointCountMax, settings.VoronoiInteriorPointCountMultiplier, 
            settings.VoronoiInteriorPointPaddingPercentage,
            settings.VoronoiPlaneDistanceTolerance));

        SetAreaLabelPath(MapAreaLabeler.GetAreaLabelPath(AreaPolygonPoints, VoronoiGraph,
            settings.AreaLabelPathFitnessFunctionStrategy, settings.AreaLabelPathFitnessFunctionBorderPenalty,
            settings.AreaLabelPathFitnessFunctionVerticalPenalty, 
            settings.AreaLabelPathFitnessFunctionAnglePenalty,
            settings.AreaLabelLineSimplificationWindow,
            settings.AreaLabelLineSimplificationTolerance, out FlippedText));
    }

    private void SetVoronoiGraph(UndirectedGraph<VoronoiNode, Edge<VoronoiNode>> voronoi)
    {
        VoronoiGraph = voronoi;
    }

    private void SetAreaPolygon(List<Vector2> areaPolygonPoints)
    {
        AreaPolygonPoints = areaPolygonPoints;
    }

    public void SetAreaLabelPath(List<Vector2> getAreaLabelPath)
    {
        AreaLabelPath = getAreaLabelPath;
    }
}