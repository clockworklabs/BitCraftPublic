## App Settings
- **FontFamily**: name of font to be used for labels.
- **FontFamilyFileName**: file name of font used for labels.
- **DebugEntityId**: used for debugging in Logger
- **Environment**: used to switch between dev and prod
- **GlobalServer**: global server to connect to.
- **GlobalModule**: global module to connect to.
- **LocalFilePath**: path that map files are saved to.
- **OnlySaveLocally**: toggle if map files should be uploaded or just saved locally.
- **SaveSVG**: Determines if SVG file should be saved or not. Deprecated since SkiaSharp doesn't have built in way to save SVG files. Might be useful in the future.

### Terrain Mapper Settings (inherits from Mapper Settings)
- **ChunksPerQuery_Locations**: # of chunks queried when finding all location states during icon placement.
- **BiomeColors**: colors for each biome.
- **WaterColor**: color of water.
- **MinElevation**: min elevation used for elevation coloring. Should probably be -MaxElevation for balanced shading.
- **MaxElevation**: max elevation used for elevation coloring. Should probably be -MinElevation for balanced shading.
- **UnderwaterColorPower**: darkening intensity of underwater elevation colors.
- **TerrainColorSoftener**: lightening intensity of positive elevation colors. 
- **UseGrayscale**: whether to apply grayscale to map colors.
- **UseTerrainColor**: whether to use provided terrain color, instead of biome colors.
- **LandAreaOutlineStrokeColor**: outline color of contiguous land areas.
- **LandAreaOutlineStrokeWidth**: outline width of contiguous land areas.
- **BlendTerrainColors**: whether to blend terrain colors (e.g. biome colors blend into each other).
- **TerrainColorBlendRadius**: radius used for blending terrain colors.
- **OutlineLandAreas**: whether to outline contiguous land areas.
- **ElevationColorLightenMultiplierMax**: max color multiplier for positive elevation.
- **DisplayTerrainIcons**: whether to place terrain icons on the terrain.
- **TreeIconDisplayPercentageThresholdPerBiome**: array of tree percentage coverage for each biome that should display a tree icon.
- **MountainIconElevationThreshold**: not yet implemented.
- **MountainIconElevationPercentageThreshold**: not yet implemented.
- **ForestIconSizeMultiplier**: icon size multiplier for forest icons.

### Empire Mapper Settings (inherits from Mapper Settings)
- **DebugMapLabels**: whether to draw lines for debugging map labels (voronoi, text path, convex hull, etc.).
- **LabelFillAlpha**: font fill alpha for label text.
- **LabelOutlineAlpha**: font outline alpha for label text.
- **MegaHexTilePixelRadiusBuffer**: buffer for mega hex tiles in empire areas (used for clipping).
- **ConvexHullTolerance**: hull tolerance used for calculated convex hull for label areas. 


- **AreaLargeHexTileCountDisplayThreshold**: number of large hex tiles that a given area needs to have for it to be displayed.
- **AreaCombineDistanceInLargeHexTiles**: distance in large hex tiles to combine areas into a cluster.
- **AreaOutlineStrokeWidth**: stroke width of areas.
- **AreaLabelTextStrokeWidth**: label stroke width of area names.
- **AreaLabelFontSizeMultiplier**: label font size multiplier (code estimates size first).
- **AreaLabelLetterSpacingMultiplier**: label font letter spacing multiplier (code estimates spacing first).
- **AreaLabelMinFontSize**: min font size of area labels.
- **AreaLabelAreaCountThreshold**: the number of large hex tiles needed in a cluster for a label to be displayed.
- **AreaLabelTextStrokeColor**: label stroke color for areas.
- **AreaLabelTextStrokeOpacity**: label stroke opacity for areas.
- **AreaLabelTextDropShadowOffsetMultiplierX**: x offset for label shadow, multiplied by determined font size.
- **AreaLabelTextDropShadowOffsetMultiplierY**: y offset for label shadow, multiplied by determined font size.
- **AreaLabelTextDropShadowOpacity**: label drop shadow opacity.
- **AreaLabelDropShadowColor**: label drop shadow color.
- **AreaLabelTextFillAlpha**: label text fill alpha.
- **AreaLabelMaxFontSize**: label max font size.
- **AreaLabelLineSimplificationTolerance**: simplification tolerance used for simply package.
- **AreaLabelLineSimplificationWindow**: path simplification window, used for smoothing the path.
- **AreaLabelPathFitnessFunctionStrategy**: fitness strategy for pathing (longest, medium, high), similar to https://observablehq.com/@veltman/centerline-labeling.
- **AreaLabelPathFitnessFunctionBorderPenalty**: pathing penalty for selecting positions on the border of an area (i.e. prioritize interior positions).
- **AreaLabelPathFitnessFunctionVerticalPenalty**: pathing penalty for selecting vertical positions (i.e. prioritize horizontal lines).
- **AreaLabelPerimeterPointCountMin**: min number of points along the perimeter of an area used for voronoi graph.
- **AreaLabelPerimeterPointCountMax**: max number of points along the perimeter of an area used for voronoi graph.
- **AreaLabelPerimeterPointCountMultiplier**: multiplier for number of points on perimeter of an area.
- **AreaLabelPathOffset**: starting point % on text path to start the text. Similar to https://observablehq.com/@veltman/centerline-labeling.
- **AreaLabelMeasurementStep**: the step for determining font metrics. Similar to https://observablehq.com/@veltman/centerline-labeling.


- **VoronoiInteriorPointCountMultiplier**: multiplier number of interior points of label area used to seed voronoi.
- **VoronoiInteriorPointCountMin**: min number of interior points of label area used to seed voronoi.
- **VoronoiInteriorPointCountMax**: max number~~~~ of interior points of label area used to seed voronoi.
- **VoronoiBoundaryPointCountMultiplier**: multiplier of boundary points of label area used to seed voronoi.
- **VoronoiBoundaryPointCountMin**: min number of boundary points of label area used to seed voronoi.
- **VoronoiBoundaryPointCountMax**: max number of boundary points of label area used to seed voronoi.
- **VoronoiInteriorPointPaddingPercentage**: multiplier for interior area to pad voronoi.
- **VoronoiPlaneDistanceTolerance**: voronoi plane distance tolerance.
- **VoronoiBoundaryPadding**: padding for boundary used to seed voronoi.

### Settlement Mapper Settings (inherits from Mapper Settings)
- **DisplaySettlements**: whether to show settlement icons & labels.
- **IconSize**: size of settlement icons.
- **LabelColorFill**: fill color of settlement label text.
- **LabelColorStroke**: stroke color of settlement label text.
- **LabelStrokeWidth**: stroke width of settlement label text.
- **IconLabelHorizontalOffset**: horizontal offset of settlement labels from settlement icons.
- **IconLabelVerticalOffset**: vertical offset of settlement labels from settlement icons.
- **LabelFontSize**: font size for settlement label text.
- **LabelStrokeOpacity**: font stroke opacity for settlement label text.
- **SettlementNumTilesDisplayThreshold**: how many claim tiles a settlement needs for it to be displayed on the map. Note that capitals are always displayed.

### AWS Settings
- **AccessKey**: S3 access key.
- **SecretKey**: S3 secret.
- **ServiceURL**: the url of service host (e.g. https://sfo3.digitaloceanspaces.com, https://us-east-2.amazonaws.com)
- **BucketName**: name of bucket on S3.
- **BucketDirectory**: folder within bucket for storing files.


### Mapper Settings
- **FileNamePrefix**: used to name files.
- **SimulateData**: whether to use simulated data or game data.
- **ImageSize**: size of exported png image.
- **ChunkWidthMegaHex**: similar to TerrainChunkState.Width, but for "mega" hexes. Essentially how the mapper divides up each chunk.
- **UpdateTimeSeconds**: how often the mapper updates its map file.