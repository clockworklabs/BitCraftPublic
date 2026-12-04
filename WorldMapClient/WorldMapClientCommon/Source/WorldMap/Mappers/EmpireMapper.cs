using System.Collections.Concurrent;
using System.IO.Compression;
using BitCraft;
using BitCraft.Spacetime;
using Global = BitCraft.Global;
using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;
using Prometheus;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;
using WorldMapClientCommon.Source.WorldMap.EmpireArea;
using WorldMapClientCommon.Source.WorldMap.Samples;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace WorldMapClientCommon.Source.WorldMap.Mappers;

public class EmpireMapper(AppSettings.MapperSettings_Empire empireMapperSettings) : WorldMapper(empireMapperSettings)
{
    private GlobalEmpireMapData _empireMapData;
    private ConcurrentDictionary<ulong, List<EmpireAreaCluster>> _empireClusters = new();
    private ConcurrentDictionary<ulong, List<EmpireArea.EmpireArea>> _empireAreaGroups = new();
    private HashSet<LargeHexTile> _megaHexTiles = new();

    private HashSet<ulong> _dirtyEmpires = new();
    private HashSet<ulong> _dirtyEmpireChunks = new();
    private HashSet<ulong> _dirtyEmpireEmblemStates = new();
    private bool _empireMapIsDirty;
    private ConcurrentDictionary<(int i, int j), LargeHexTile> _centerByIndex = new();
    private ConcurrentDictionary<LargeHexTile, (int i, int j)> _indexByCenter = new();
    private ConcurrentDictionary<ulong, HashSet<LargeHexTile>> _ownedByEmpire = new();
    public override string MetricsLabel => "Empires";

    public override void Init()
    {
        base.Init();
        
        InitSubscriptions();
    }

    protected override Task GenerateMapLayer()
    {
        // using var _ = Metrics.MapGenerationTime.WithLabels([MetricsLabel]).NewTimer();

        //note: necessary for data
        CreateSVGSurface();

        //note: don't need to update areas if empire state has changed
        if (_dirtyEmpireChunks.Any())
        {
            MapEmpiresAreas();
        }

        //note: don't need to update labels if empire emblem has changed
        if (_dirtyEmpires.Any()) //note: when a chunk is dirty, it makes state dirty too
        {
            MapEmpireLabels();
        }

        _empireMapData = new GlobalEmpireMapData(empireMapperSettings.ChunkWidthMegaHex, empireMapperSettings.AreaLabelTextStrokeWidth);
        
        //always need to save data if dirty
        SaveData();

        return Task.CompletedTask;
    }

    public void InitSubscriptions()
    {
        //STATE
        SpacetimeService.GlobalConnection.Db.EmpireState.OnInsert += (_, newVal) => SetEmpireStateDirty(newVal.EntityId);
        SpacetimeService.GlobalConnection.Db.EmpireState.OnUpdate += (_, oldVal, newVal) =>
        {
            //only care about name changes
            if (string.Equals(oldVal.Name, newVal.Name, StringComparison.Ordinal)) return;
            SetEmpireChunkDataDirty(newVal.EntityId);
        };
        SpacetimeService.GlobalConnection.Db.EmpireState.OnDelete += (_, delVal) => SetEmpireStateDirty(delVal.EntityId); //note: should be unnecessary since chunks should be deleted too
        
        //EMBLEM
        SpacetimeService.GlobalConnection.Db.EmpireEmblemState.OnInsert += (_, newVal) => SetEmpireEmblemStateDirty(newVal.EntityId);
        SpacetimeService.GlobalConnection.Db.EmpireEmblemState.OnUpdate += (_, oldVal, newVal) =>
        {
            //only care about color changes
            if (oldVal.Color1Id == newVal.Color1Id && oldVal.Color2Id == newVal.Color2Id) return;
            SetEmpireEmblemStateDirty(newVal.EntityId);
        };
        SpacetimeService.GlobalConnection.Db.EmpireEmblemState.OnDelete += (_, delVal) => SetEmpireStateDirty(delVal.EntityId); //note: should be unnecessary since chunks should be deleted too

        //EMPIRE CHUNKS
        SpacetimeService.GlobalConnection.Db.EmpireChunkState.OnInsert += (_, newVal) =>
        {
            if (newVal.EmpireEntityId != 0)
                SetEmpireChunkDataDirty(newVal.EmpireEntityId);
        };
        SpacetimeService.GlobalConnection.Db.EmpireChunkState.OnUpdate += (_, oldVal, newVal) =>         
        {
            if (oldVal.EmpireEntityId != 0)
                SetEmpireChunkDataDirty(oldVal.EmpireEntityId);
            if (newVal.EmpireEntityId != 0)
                SetEmpireChunkDataDirty(newVal.EmpireEntityId);
        };
        SpacetimeService.GlobalConnection.Db.EmpireChunkState.OnDelete += (_, delVal) =>
        {
            if (delVal.EmpireEntityId != 0)
                SetEmpireChunkDataDirty(delVal.EmpireEntityId);
        };

        DirtyAllEmpireData();
    }

    private void DirtyAllEmpireData()
    {
        _empireMapIsDirty = true;
        
        foreach (var empire in SpacetimeService.GlobalConnection.Db.EmpireState.Iter())
        {
            SetEmpireStateDirty(empire.EntityId);
            SetEmpireChunkDataDirty(empire.EntityId);
            SetEmpireEmblemStateDirty(empire.EntityId);
        }
    }

    private void SetEmpireEmblemStateDirty(ulong empireEntityId)
    {
        if (_dirtyEmpireEmblemStates.Add(empireEntityId))
        {
            Logger.Info($"Setting empire EMBLEM dirty {(Global.EmpireState.TryGet(empireEntityId, out var empire) ? empire.Name : empireEntityId)}");
        }
    }
    
    public void SetEmpireChunkDataDirty(ulong empireEntityId)
    {
        if (_dirtyEmpireChunks.Add(empireEntityId))
        {
            Logger.Info($"Setting empire CHUNK dirty {(Global.EmpireState.TryGet(empireEntityId, out var empire) ? empire.Name : empireEntityId)}");
        }

        //add dirty here, too, so that when labeling it catches both dirty empire states and dirty empire chunks
        SetEmpireStateDirty(empireEntityId);
        //note: dirty emblem just re-saves for colors (unless saving image, this can be moved to client)
    }

    public void SetEmpireStateDirty(ulong empireEntityId)
    {
        if (_dirtyEmpires.Add(empireEntityId))
        {
            Logger.Info($"Setting empire STATE dirty {(Global.EmpireState.TryGet(empireEntityId, out var empire) ? empire.Name : empireEntityId)}");
        }
    }

    protected override Task GenerateAndUploadMapImage()
    {
        if (!_empireMapIsDirty && !_dirtyEmpires.Any() && !_dirtyEmpireChunks.Any() && !_dirtyEmpireEmblemStates.Any()) return Task.CompletedTask;

        return base.GenerateAndUploadMapImage();
    }

    protected override void CompleteGeneration()
    {
        _dirtyEmpires.Clear();
        _dirtyEmpireChunks.Clear();
        _dirtyEmpireEmblemStates.Clear();

        _empireMapIsDirty = false;
        Logger.Info("Completed empire map generation");
    }

    private void MapEmpiresAreas()
    {
        Logger.Info("Mapping empires . . .");

        //index empire chunk states by empire id

        //note: this is used for data
        UpdateEmpireClusters();

        // Logger.Info($"There are {_empireClusters.Count} empire clusters.");

        //no need to outline, this is not used for data
        if (AppSettings.Instance.SaveImage)
        {
            var svg = Surface_Bitmap;
            var clusterAreaPolygons = CreateAreaPolygons();
            OutlineAreaPolygons(svg, clusterAreaPolygons);
            
            //dispose
            foreach (var paths in clusterAreaPolygons.Values)
            {
                foreach (var skPath in paths)
                {
                    skPath.Dispose();
                }
            }
        }
    }

    private void UpdateEmpireClusters()
    {
        var worldSize = AppSettings.WorldSize;
        var megaPerChunk = empireMapperSettings.ChunkWidthMegaHex;
        var megaHexWidth = worldSize * megaPerChunk;
        var orientation = empireMapperSettings.HexOrientation;

        var hasCreateMegaHexGrid = _megaHexTiles.Count != 0;

        //clear all first
        foreach (var empireId in _dirtyEmpireChunks)
        {
            _ownedByEmpire.TryRemove(empireId, out _);
            _empireAreaGroups.TryRemove(empireId, out _);
            _empireClusters.TryRemove(empireId, out _);
        }

        //need to construct every time because we don't always know which has changed
        for (var i = 0; i < megaHexWidth; i++)
        for (var j = 0; j < megaHexWidth; j++)
        {
            if (!CoordinateUtilities.GetChunk(
                    j, i, megaHexWidth, worldSize,
                    out var chunk, out var center, MathUtilities.OneDivSqrt3Div2))
                continue;

            if (!hasCreateMegaHexGrid)
            {
                //ignore ocean chunks
                if (chunk.IsOcean) continue;

                _megaHexTiles.Add(center);
                _centerByIndex[(i, j)] = center;
                _indexByCenter[center] = (i, j);
            }

            //ignore if not in grid (i.e. ocean)
            if (!_megaHexTiles.Contains(center)) continue;

            var empireForChunk = Global.EmpireChunkState.GetEmpireForChunk(chunk.ChunkIndex);
            if (empireForChunk == 0) continue;
            
            // 2) bucket into each owning empire’s set
            {
                if (!_ownedByEmpire.TryGetValue(empireForChunk, out var set))
                {
                    set = new HashSet<LargeHexTile>();
                    _ownedByEmpire[empireForChunk] = set;
                }

                set.Add(center);
            }
        }

        //offsets
        (int di,int dj)[] flatDirs = {
            (+1,  0),
            ( 0, +1),
            (-1, +1),
            (-1,  0),
            ( 0, -1),
            (+1, -1),
        };
        (int di,int dj)[] pointyDirs = {
            (+1,  0),
            (+1, -1),
            ( 0, -1),
            (-1,  0),
            (-1, +1),
            ( 0, +1),
        };
        var dirs = orientation == HexOrientation.FlatTop ? flatDirs : pointyDirs;

        // 2) flood-fill per empire over the (i,j) grid
        var threshold = Math.Max(
            1,
            empireMapperSettings.AreaLargeHexTileCountDisplayThreshold 
              * empireMapperSettings.ChunkWidthMegaHex
              / worldSize
        );

        foreach (var empireId in _dirtyEmpireChunks)
        {
            if (!_ownedByEmpire.TryGetValue(empireId, out var ownedSet)) continue;

            //empire was deleted
            if (!Global.EmpireState.TryGet(empireId, out _))
            {
                _ownedByEmpire.TryRemove(empireId, out _);
                continue;
            }
            
            var areas = new List<EmpireArea.EmpireArea>();
            var visited = new HashSet<(int, int)>();

            // every starting center this empire owns
            foreach (var center in ownedSet)
            {
                if (!_indexByCenter.TryGetValue(center, out var idx)) continue;
                if (visited.Contains(idx))
                    continue;

                // begin a new blob
                var area = new EmpireArea.EmpireArea(empireId);
                var q = new Queue<(int, int)>();
                visited.Add(idx);
                q.Enqueue(idx);

                while (q.Count > 0)
                {
                    var (ci, cj) = q.Dequeue();
                    if (!_centerByIndex.TryGetValue((ci, cj), out var tile)) continue;
                    area.AddAreaPosition(tile);

                    var isPerim = false;
                    // step to the six neighbors
                    foreach (var (di, dj) in dirs)
                    {
                        var ni = ci + di;
                        var nj = cj + dj;

                        // off-grid => perimeter
                        if (!_centerByIndex.ContainsKey((ni, nj)))
                        {
                            isPerim = true;
                            continue;
                        }

                        var nbr = _centerByIndex[(ni, nj)];
                        if (!ownedSet.Contains(nbr))
                        {
                            // owned-set miss => perimeter
                            isPerim = true;
                        }
                        else if (visited.Add((ni, nj)))
                        {
                            q.Enqueue((ni, nj));
                        }
                    }

                    if (isPerim)
                        area.AddPerimeterPosition(tile);
                }

                if (area.InnerAreaCount >= threshold)
                {
                    area.ComputeBounds();
                    areas.Add(area);
                }
            }

            if (areas.Count > 0)
            {
                _empireAreaGroups[empireId] = areas;
            }
        }

        //combine areas close to one another
        foreach (var empireEntityId in _dirtyEmpireChunks)
        {
            if(!_empireAreaGroups.TryGetValue(empireEntityId, out var empireAreas)) continue;
            
            Logger.Info($"Combining {empireAreas.Count} areas into clusters . . .");

            var clusters = GroupEmpireAreas(empireAreas);

            if (empireAreas.Count > 1)
            {
                MergeClusters(clusters);
            }

            _empireClusters[empireEntityId] = clusters;
        }
    }

    private void OutlineAreaPolygons(SKSurface svg,
        Dictionary<(ulong, int, int), List<SKPath>> clusterAreaPolygons)
    {
        var canvas = svg.Canvas;
        foreach (var clusterAreaPolygonData in clusterAreaPolygons)
        {
            var area = clusterAreaPolygonData.Value;
            var empireId = clusterAreaPolygonData.Key.Item1;

            // Get empire data
            var empire = empireMapperSettings.SimulateData
                ? EmpireDataSamples.GetEmpire(empireId)
                : Global.EmpireState.Get(empireId);

            if (empire == null) continue;

            // Convert System.Drawing.Color to SKColor
            var color1 = empireMapperSettings.SimulateData
                ? EmpireDataSamples.GetEmpireColor(empire.Emblem.Color1Id)
                : empire.Color1;
            var skColor1 = new SKColor(color1.Red, color1.Green, color1.Blue, (byte)(255 * empireMapperSettings.LabelFillAlpha));

            var color2 = empireMapperSettings.SimulateData
                ? EmpireDataSamples.GetEmpireColor(empire.Emblem.Color2Id)
                : empire.Color2;
            var skColor2 = new SKColor(color2.Red, color2.Green, color2.Blue, (byte)(255 * empireMapperSettings.LabelOutlineAlpha));

            // Generate outlined hexagon group
            var outlinePath = SvgHexOutliner.OutlineHexagonGroups(area, out _);

            // Draw outline
            using var outlinePaint = new SKPaint();
            outlinePaint.Style = SKPaintStyle.Stroke;
            outlinePaint.Color = skColor2;
            outlinePaint.StrokeWidth = empireMapperSettings.AreaOutlineStrokeWidth;
            outlinePaint.IsAntialias = true;
            canvas.DrawPath(outlinePath, outlinePaint);

            // Draw filled area
            using var fillPaint = new SKPaint();
            fillPaint.Style = SKPaintStyle.Fill;
            fillPaint.Color = skColor1;
            fillPaint.IsAntialias = true;
            canvas.DrawPath(outlinePath, fillPaint);
        }
    }

    private Dictionary<(ulong, int, int), List<SKPath>> CreateAreaPolygons()
    {
        //draw hex grid
        var megaHexPixelRadius = (float)empireMapperSettings.ImageSize / AppSettings.WorldSize /
                                 empireMapperSettings.ChunkWidthMegaHex / 2f;

        var megaHexPixelRadiusWithBuffer = megaHexPixelRadius + empireMapperSettings.MegaHexTilePixelRadiusBuffer;

        var clusterAreaPolygons = new Dictionary<(ulong, int, int), List<SKPath>>();
        var hexOrientation = empireMapperSettings.HexOrientation;
        WorldMapperUtilities.IterateOverWorldAndDo(empireMapperSettings.ImageSize, Width, Height, empireMapperSettings.ChunkWidthMegaHex,
            hexOrientation, PlaceEmpireHex);

        return clusterAreaPolygons;

        void PlaceEmpireHex(int x, int y, float cx, float cy)
        {
            var flippedY = Height - cy;
            var pixelX = (int)Math.Round(cx);
            var pixelY = (int)Math.Round(flippedY);
            if (!CoordinateUtilities.GetChunk(pixelX, pixelY, empireMapperSettings.ImageSize,
                    AppSettings.WorldSize, out var chunk, out var largeHexTile,
                    MathUtilities.OneDivSqrt3Div2))
            {
                return;
            }

            // Logger.Error($"Coordinate {pixelX}, {pixelY} is out of range.");
            var inEmpire = false;
            ulong empireId = 0;
            var clusterIndex = -1;
            var areaIndex = -1;
            foreach (var cluster in _empireClusters)
            {
                for (var i = 0; i < cluster.Value.Count; i++)
                {
                    var empireAreaCluster = cluster.Value[i];
                    var areaIndexFind = empireAreaCluster.Areas.FindIndex(a => a.Area.Contains(largeHexTile));
                    if (areaIndexFind < 0) continue;

                    areaIndex = areaIndexFind;
                    clusterIndex = i;

                    inEmpire = true;
                    empireId = cluster.Key;
                    break;
                }

                if (inEmpire) break;
            }

            if (!inEmpire) return;
            // Logger.Info($"Creating mega hex at {x},{y} -> {cx},{cy}");

            var empire = empireMapperSettings.SimulateData
                ? EmpireDataSamples.GetEmpire(empireId)
                : Global.EmpireState.Get(empireId);

            if (empire == null) return;

            var hexPath =
                SVGUtilities.DrawHexagon(cx, cy, megaHexPixelRadiusWithBuffer, hexOrientation);

            var clusterAreaKey = (empireId, clusterIndex, areaIndex);
            if (!clusterAreaPolygons.TryGetValue(clusterAreaKey, out var polygonsList))
            {
                polygonsList = [];
                clusterAreaPolygons.Add(clusterAreaKey, polygonsList);
            }

            polygonsList.Add(hexPath);
        }
    }

    private void MapEmpireLabels()
    {
        Logger.Info("Mapping empire labels . . .");
        var svg = Surface_Bitmap;

        //convex hull the clusters for text path
        //draw text path on each conglomerate
        var count = 0;

        var canvas = svg.Canvas;
        var empireCount = 0;
        var empiresCount = _dirtyEmpires.Count;
        var saveImage = AppSettings.Instance.SaveImage;
        
        foreach (var empireId in _dirtyEmpires)
        {
            empireCount++;

            if (!_empireClusters.TryGetValue(empireId, out var clusters))
            {
                Logger.Error($"Empire {empireId} has no clusters.");
                continue;
            }
            
            var clusterCount = clusters.Count;

            var empire = empireMapperSettings.SimulateData
                ? EmpireDataSamples.GetEmpire(empireId)
                : Global.EmpireState.Get(empireId);
            if (empire == null) continue;

            var color2 = empireMapperSettings.SimulateData
                ? EmpireDataSamples.GetEmpireColor(empire.Emblem.Color2Id)
                : empire.Color2;
            color2 = ColorUtilities.FromArgb((byte)(255 * empireMapperSettings.AreaLabelTextFillAlpha), color2.Red, color2.Green,
                color2.Blue);

            var (widthPerFontUnit, aspectRatio) =
                FontUtilities.GetFontMetrics(empire.Name, FontManager.FontFamily);

            var textContent = empire.Name;
            var textContentLength = textContent.Length;

            Logger.Info($"Labeling {clusterCount} cluster{(clusterCount > 1?"s":"")} for empire {empire.Name} ({empireCount}/{empiresCount}) ");
            for (var i = 0; i < clusterCount; i++)
            {
                var cluster = clusters[i];
                
                //only label if has areas
                if (cluster.AreaCount == 0)
                {
                    Logger.Info($"Skipping cluster {i+1}/{clusterCount} because it has no areas.");
                    continue;
                }
                
                // Logger.Info($"Updating convex hull for empire cluster {i+1}/{clusterCount}");
                cluster.UpdateAreaOutline();

                //don't label if no outline
                if (!cluster.AreaOutline.Any())
                {
                    Logger.Info($"Skipping cluster {i+1}/{clusterCount} because it has no outline.");
                    continue;
                }
                
                if (saveImage && empireMapperSettings.DebugMapLabels)
                {
                    SVGUtilities.DrawPolygon(canvas, cluster.AreaOutline, SKColors.Transparent, SKColors.Aquamarine, 1,
                        empireMapperSettings.ImageSize);
                }

                // Logger.Info($"Creating empire label for cluster {i+1}/{clusterCount}");
                cluster.UpdateAreaLabelProperties();
                if (cluster.AreaLabelPath.Count < 2)
                {
                    Logger.Info($"Skipping cluster {i+1}/{clusterCount} because it has no label path.");
                    continue;
                }
                
                if (saveImage && empireMapperSettings.DebugMapLabels)
                {
                    SVGUtilities.DrawPoints(canvas, cluster.AreaPolygonPoints, SKColors.Red, 2);
                }

                count++;
                var pathId = $"{empire.EntityId}_{count}";

                var svgPath = SVGUtilities.CreatePathFromPoints(pathId, cluster.AreaLabelPath);
  
                if (saveImage)
                {
                    SVGUtilities.DrawPathOnCanvas(svg.Canvas, svgPath,
                        empireMapperSettings.DebugMapLabels ? SKColors.Magenta : SKColors.Transparent);

                    if (empireMapperSettings.DebugMapLabels)
                    {
                        // Logger.Info($"Path count {cluster.AreaLabelPath.Count}");
                        SVGUtilities.DrawPoints(canvas, cluster.AreaLabelPath, SKColors.Green, 2);

                        var graphColor = ColorUtilities.FromArgb(128, SKColors.Orange.Red, SKColors.Orange.Green, SKColors.Orange.Blue);
                        SVGUtilities.DrawGraph(canvas, cluster.VoronoiGraph, graphColor, 1);
                    }
                }

                var labelStrokeColor = SKColor.Parse(empireMapperSettings.AreaLabelTextStrokeColor);
                var labelStrokeOpacity = empireMapperSettings.AreaLabelTextStrokeOpacity;
                var labelDropShadowColor = SKColor.Parse(empireMapperSettings.AreaLabelDropShadowColor);

                // Logger.Info($"Cluster has {cluster.AreaCount} mega hex tiles");
                if (cluster.AreaCount < empireMapperSettings.AreaLabelAreaCountThreshold) continue;

                // Generate measurements along centerline
                var measurements = FontUtilities.GetMeasurements(svgPath, cluster.AreaPolygonPoints,
                    measurementStep: empireMapperSettings.AreaLabelMeasurementStep,
                    offset: empireMapperSettings.AreaLabelPathOffset);

                //Compute max font size
                var maxFontSize = FontUtilities.GetMaxFontSize(measurements,
                    measurementStep: empireMapperSettings.AreaLabelMeasurementStep, aspectRatio, widthPerFontUnit);

                maxFontSize *= empireMapperSettings.AreaLabelFontSizeMultiplier;
                maxFontSize = Math.Max(maxFontSize, empireMapperSettings.AreaLabelMinFontSize);
                maxFontSize = Math.Min(maxFontSize, empireMapperSettings.AreaLabelMaxFontSize);

                var pathLength = SVGUtilities.GetPathLength(svgPath);

                var letterSpacing =
                    FontUtilities.CalculateLetterSpacing(empire.Name, pathLength, widthPerFontUnit, maxFontSize);
                letterSpacing *= empireMapperSettings.AreaLabelLetterSpacingMultiplier;
                letterSpacing = Math.Max(letterSpacing, 1);

                // Console.WriteLine($"Max Font Size: {maxFontSize}; Letter spacing {letterSpacing}");

                //set spacing + font size to be used in data file
                cluster.LetterSpacing = (float)letterSpacing;
                cluster.FontSize = (float)maxFontSize;

                // Logger.Info($"widthPerFontUnit: {widthPerFontUnit}; Offset {startOffsetPercentage}% = {startOffset}; text width {textWidth}; path length {pathLength}");
                
                //only draw text if saving image
                if (AppSettings.Instance.SaveImage)
                {
                    //Compute text width
                    var textWidth = textContentLength * widthPerFontUnit * maxFontSize
                                    + (textContentLength - 1) * letterSpacing;
                    textWidth /= 10f; // note: not sure why we need to /4 here. Seems like a problem with path length and text width
                    // Logger.Info($"Text Width {textWidth} - Path Length {pathLength}");

                    //Compute offset as a percentage
                    var startOffsetPercentage = ((pathLength - textWidth) / 4f) / pathLength; //start at 25%
                    if (textWidth > pathLength)
                    {
                        startOffsetPercentage = 0f;
                    }
                    
                    var startOffset = (startOffsetPercentage) * pathLength; // note: not 100% sure why start offset needs /2f

                    SVGUtilities.DrawTextAlongPath(canvas, svgPath, textContent, (float)maxFontSize,
                        (float)startOffset, color2, labelStrokeColor,
                        empireMapperSettings.AreaLabelTextStrokeWidth,
                        (float)letterSpacing, labelStrokeOpacity,
                        Math.Max((float)maxFontSize * empireMapperSettings.AreaLabelTextDropShadowOffsetMultiplierX, 1),
                        Math.Max((float)maxFontSize * empireMapperSettings.AreaLabelTextDropShadowOffsetMultiplierY, 1),
                        empireMapperSettings.AreaLabelTextDropShadowOpacity, labelDropShadowColor);
                }
            }
        }
    }

    private List<EmpireAreaCluster> GroupEmpireAreas(List<EmpireArea.EmpireArea> empireAreas)
    {
        var clusters = new List<EmpireAreaCluster>();
        var combineDistance = empireMapperSettings.AreaCombineDistanceInLargeHexTiles;

        // 1) Greedy first pass: assign each area to the first close cluster (or new one)
        foreach (var area in empireAreas)
        {
            EmpireAreaCluster match = null;
            foreach (var c in clusters)
            {
                if (c.IsCloseTo(area, combineDistance))
                {
                    match = c;
                    break;
                }
            }

            if (match != null)
                match.AddArea(area);
            else
            {
                var nc = new EmpireAreaCluster(area.EmpireEntityId);
                nc.AddArea(area);
                clusters.Add(nc);
            }
        }

        // 2) Merge any clusters that overlap/are within combineDistance
        MergeClusters(clusters);

        return clusters;
    }

    private void MergeClusters(List<EmpireAreaCluster> clusters)
    {
        // Logger.Info($"Running merging check on {clusters.Count} clusters . . .");
        var d = empireMapperSettings.AreaCombineDistanceInLargeHexTiles;
        // We'll use a grid whose cell size = combineDistance
        var cellSize = Math.Max(1, d);

        // 1) Prepare ClusterInfo with bounding boxes and a home‐cell
        var infos = new List<ClusterInfo>(clusters.Count);
        for (var ci = 0; ci < clusters.Count; ci++)
        {
            var c = clusters[ci];
            int minX = int.MaxValue, maxX = int.MinValue;
            int minZ = int.MaxValue, maxZ = int.MinValue;

            // single pass over every tile
            foreach (var area in c.Areas)
            foreach (var tile in area.Area)
            {
                int x = tile.Coordinates.X, z = tile.Coordinates.Z;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (z < minZ) minZ = z;
                if (z > maxZ) maxZ = z;
            }

            // expand by d
            minX -= d;
            maxX += d;
            minZ -= d;
            maxZ += d;

            // pick the “home” cell (we’ll also bucket into all cells the AABB touches)
            var homeCX = minX / cellSize;
            var homeCZ = minZ / cellSize;

            infos.Add(new ClusterInfo
            {
                Cluster = c,
                MinX = minX,
                MaxX = maxX,
                MinZ = minZ,
                MaxZ = maxZ,
                HomeCellX = homeCX,
                HomeCellZ = homeCZ,
                Index = ci
            });
        }

        // 2) Build the spatial‐hash map
        var buckets = new Dictionary<(int cx, int cz), List<ClusterInfo>>();
        foreach (var info in infos)
        {
            var minCX = info.MinX / cellSize;
            var maxCX = info.MaxX / cellSize;
            var minCZ = info.MinZ / cellSize;
            var maxCZ = info.MaxZ / cellSize;

            for (var cx = minCX; cx <= maxCX; cx++)
            for (var cz = minCZ; cz <= maxCZ; cz++)
            {
                var key = (cx, cz);
                if (!buckets.TryGetValue(key, out var list))
                {
                    list = new List<ClusterInfo>();
                    buckets[key] = list;
                }

                list.Add(info);
            }
        }

        // 3) Union-Find init
        var parent = clusters.ToDictionary(c => c, c => c);

        EmpireAreaCluster Find(EmpireAreaCluster c)
        {
            if (!parent[c].Equals(c))
                parent[c] = Find(parent[c]);
            return parent[c];
        }

        void Union(EmpireAreaCluster a, EmpireAreaCluster b)
            => parent[Find(a)] = Find(b);

        // 4) For each cluster, only compare to buckets in its 3x3 neighborhood
        foreach (var info in infos)
        {
            var cA = info.Cluster;
            var rootA = Find(cA);
            int cx0 = info.HomeCellX, cz0 = info.HomeCellZ;

            for (var dx = -1; dx <= 1; dx++)
            for (var dz = -1; dz <= 1; dz++)
            {
                var key = (cx0 + dx, cz0 + dz);
                if (!buckets.TryGetValue(key, out var list))
                    continue;

                foreach (var other in list)
                {
                    // avoid self‐check and duplicate pairs
                    if (other.Index <= info.Index)
                        continue;

                    var cB = other.Cluster;
                    if (Find(cB) == rootA)
                        continue;

                    // quick AABB reject
                    if (info.MaxX < other.MinX || other.MaxX < info.MinX ||
                        info.MaxZ < other.MinZ || other.MaxZ < info.MinZ)
                        continue;

                    // only now do the expensive per-tile check
                    if (info.Cluster.Areas.Any(area => other.Cluster.IsCloseTo(area, d)))
                        Union(info.Cluster, other.Cluster);
                }
            }
        }

        // 5) Rebuild merged clusters
        var merged = new Dictionary<EmpireAreaCluster, EmpireAreaCluster>();
        foreach (var c in clusters)
        {
            var root = Find(c);
            if (!merged.TryGetValue(root, out var acc))
            {
                acc = new EmpireAreaCluster(root.EmpireEntityId);
                merged[root] = acc;
            }

            acc.MergeWith(c);
        }

        clusters.Clear();
        clusters.AddRange(merged.Values);
    }

    // helper type
    private class ClusterInfo
    {
        public EmpireAreaCluster Cluster;
        public int MinX, MaxX, MinZ, MaxZ;
        public int HomeCellX, HomeCellZ;
        public int Index;
    }


    #region Data

    private void SaveData()
    {
        var worldSize = AppSettings.WorldSize;
        var megaHexesPerChunk = empireMapperSettings.ChunkWidthMegaHex;
        var megaHexWidth = worldSize * megaHexesPerChunk;

        for (var x = 0; x < megaHexWidth; x++)
        {
            for (var z = 0; z < megaHexWidth; z++)
            {
                var newX = z;
                var newZ = x;

                // Logger.Error($"Coordinate {pixelX}, {pixelY} is out of range.");
                byte landType = 0;
                ulong empireId = 0;
                if (CoordinateUtilities.GetChunk(newX, newZ, megaHexWidth,
                        worldSize, out var chunk, out var largeHexTile, MathUtilities.OneDivSqrt3Div2))
                {
                    var surfaceType = chunk.GetWaterBodyType(chunk.GetIndex(largeHexTile));
                    landType = WorldMapperUtilities.GetLandTypeFromSurfaceType(surfaceType);
                    empireId = Global.EmpireChunkState.GetEmpireForChunk(chunk.ChunkIndex);
                }

                _empireMapData.AddHex(new GWM_EmpireHex(empireId, landType));
            }
        }

        var settings = AppSettings.Instance.EmpireMapperSettings;

        foreach (var clusterInfo in _empireClusters)
        {
            var empireId = clusterInfo.Key;
            var clusters = clusterInfo.Value;
            var largeHexTileSize = AppSettings.GetLargeHexTileSize(settings.ImageSize);

            foreach (var cluster in clusters)
            {
                var areaLabelPath = cluster.AreaLabelPath;
                if (areaLabelPath.Count < 2) continue;

                var firstInPath = areaLabelPath.First();
                var lastInPath = areaLabelPath.Last();

                var firstInPathOffset = CoordinateUtilities.GetOffsetCoordinatesForPixelPosition(firstInPath,
                    largeHexTileSize, settings.ImageSize);

                var lastInPathOffset = CoordinateUtilities.GetOffsetCoordinatesForPixelPosition(lastInPath,
                    largeHexTileSize, settings.ImageSize);
                
                // if (cluster.FlippedText)
                // {
                //     (firstInPathOffset, lastInPathOffset) = (lastInPathOffset, firstInPathOffset);
                // }

                var pathPoints = new List<GWM_Vector2>();
                foreach (var point in areaLabelPath)
                {
                    var posOffset = CoordinateUtilities.GetOffsetCoordinatesForPixelPosition(point,
                        largeHexTileSize, settings.ImageSize);
                
                    pathPoints.Add(new GWM_Vector2(posOffset.X, posOffset.Z));
                }

                var gwmEmpireCluster = new GWM_EmpireCluster(empireId, firstInPathOffset, lastInPathOffset,
                    cluster.FontSize, cluster.LetterSpacing, pathPoints);

                // Logger.Info($"Area label path count {gwmEmpireCluster.PathPoints.Count}");
                _empireMapData.AddCluster(gwmEmpireCluster);
            }
        }
    }

    protected override async Task SaveAndUploadMapData()
    {
        Logger.Info("Saving empire map data . . .");

        for (int v = 0; v <= empireMapperSettings.Version; v++)
        {
            var filePath = GetMapDataFilePath(v);

            await using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            await using (var gzipStream = new GZipStream(fileStream, CompressionLevel.Optimal))
            {
                _empireMapData.Serialize(v, gzipStream);
            }

            await SaveAndUploadMapData(filePath);
        }
    }

    #endregion

    public void OnDirtySettings()
    {
        DirtyAllEmpireData();
        ClearMegaHexGrid();
    }

    private void ClearMegaHexGrid()
    {
        _megaHexTiles.Clear();
        _centerByIndex.Clear();
        _indexByCenter.Clear();
    }
}