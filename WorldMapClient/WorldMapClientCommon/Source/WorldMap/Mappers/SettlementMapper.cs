using Prometheus;
using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;
using WorldMapClientCommon.Source.WorldMap.Samples;
using WorldMapClientCommon.Source.WorldMap.Utilities;
using Global = BitCraft.Global;

namespace WorldMapClientCommon.Source.WorldMap.Mappers;

public class SettlementMapper(AppSettings.MapperSettings_Settlement settlementMapperSettings) : WorldMapper(settlementMapperSettings)
{
    public override string MetricsLabel => "Settlements";

    protected override Task<SKSurface> GenerateMapLayer()
    {
        using var _ = Metrics.MapGenerationTime.WithLabels([MetricsLabel]).NewTimer();

        var svg = CreateSVGSurface();

        //SETTLEMENTS
        if (settlementMapperSettings.DisplaySettlements)
        {
            MapSettlements(svg);
        }

        return Task.FromResult(svg);
    }

    private void MapSettlements(SKSurface svg)
    {
        Logger.Info("Mapping settlements . . .");
        var indexedClaims = settlementMapperSettings.SimulateData
            ? SettlementDataSamples.ClaimDescriptionStates
            : BitCraft.Spacetime.ClaimState.Enumerator;
        
        var iconSize = settlementMapperSettings.IconSize;
        var iconSizeHalf = iconSize / 2f;

        var labelColorFill = SKColor.Parse(settlementMapperSettings.LabelColorFill);
        var labelColorStroke = SKColor.Parse(settlementMapperSettings.LabelColorStroke);

        var labelFontSize = settlementMapperSettings.LabelFontSize;
        var labelStrokeWidth = settlementMapperSettings.LabelStrokeWidth;
        var labelStrokeOpacity = settlementMapperSettings.LabelStrokeOpacity;
        var yOffset = settlementMapperSettings.IconLabelVerticalOffset;
        var xOffset = settlementMapperSettings.IconLabelHorizontalOffset;
        var hexSize = AppSettings.GetSmallHexTileSize(settlementMapperSettings.ImageSize);
        var imageSize = settlementMapperSettings.ImageSize;

        var canvas = svg.Canvas;
        foreach (var (_, (claim, claimLocal)) in indexedClaims)
        {
            var claimSize = claimLocal.NumTiles;

            // Check for capital
            var isCapital = false;
            if (Global.EmpireSettlementState.TryGet(claim.OwnerBuildingEntityId, out var empireSettlementState) &&
                Global.EmpireState.TryGet(empireSettlementState.EmpireEntityId, out var empireState))
            {
                isCapital = empireState!.CapitalBuildingEntityId == claim.OwnerBuildingEntityId;
            }

            // Ignore if claim is NOT capital & smaller than threshold
            if (!isCapital && claimSize < settlementMapperSettings.SettlementNumTilesDisplayThreshold) continue;

            // Logger.Info($"Claim {claim.Name}");

            // Get icon path
            var iconPath = MapIcons.GetBuildingIcon(claimLocal.BuildingDescriptionId);
            var location = claimLocal.Location.Coordinates;
            if (location == null) continue;

            var pixelPosition = CoordinateUtilities.GetPixelPositionForOffsetCoordinates(location.ToOffsetCoordinates(),
                hexSize, imageSize);
            
            // Load the icon image (assuming it's a valid path to an image file)
            using var iconBitmap = SKBitmap.Decode(iconPath);
            if (iconBitmap == null)
            {
                Logger.Error($"Failed to load icon: {iconPath}");
                continue;
            }
            
            // Calculate the aspect ratio of the icon
            var aspectRatio = (float)iconBitmap.Height / iconBitmap.Width;

            // Scale the icon's width and height while maintaining the aspect ratio
            var iconSizeX = iconSize;
            var iconSizeY = iconSize * aspectRatio;

            var iconSizeXHalf = iconSizeX / 2f;
            var iconSizeYHalf = iconSizeY / 2f;

            var pixelPositionX = (float)(pixelPosition.x - iconSizeXHalf);
            var pixelPositionZ = (float)(pixelPosition.y - iconSizeYHalf);

            // Calculate the rectangle where the icon will be drawn
            var iconRect = new SKRect(
                pixelPositionX,
                pixelPositionZ,
                pixelPositionX + iconSizeX,
                pixelPositionZ + iconSizeY
            );

            // Draw the icon image at the calculated position
            canvas.DrawBitmap(iconBitmap, iconRect);

            // Create SKFont instance
            var typeface = FontManager.GetCustomFont(FontManager.FontFamily);
            using var font = new SKFont(typeface, labelFontSize);
            const SKTextAlign textAlign = SKTextAlign.Left;
            
            // Create paint for text outline
            using var labelOutlinePaint = new SKPaint();
            labelOutlinePaint.Color = labelColorStroke;
            labelOutlinePaint.StrokeWidth = labelStrokeWidth;
            labelOutlinePaint.Style = SKPaintStyle.Stroke;
            labelOutlinePaint.StrokeJoin = SKStrokeJoin.Miter;
            labelOutlinePaint.StrokeCap = SKStrokeCap.Butt;
            labelOutlinePaint.IsAntialias = true;

            // Draw the text outline
            canvas.DrawText(claim.Name, pixelPositionX + iconSizeHalf + xOffset,
                pixelPositionZ + iconSizeHalf + yOffset, textAlign, font, labelOutlinePaint);

            // Create paint for text fill
            using var labelPaint = new SKPaint();
            labelPaint.Color = labelColorFill;
            labelPaint.IsAntialias = true;

            // Draw the filled text (claim name) near the icon
            canvas.DrawText(claim.Name, pixelPositionX + iconSizeHalf + xOffset,
                pixelPositionZ + iconSizeHalf + yOffset, textAlign, font, labelPaint);
        }
    }

}