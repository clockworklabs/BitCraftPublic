using BitCraft;
using QuikGraph;
using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class SVGUtilities
{
    public static void CreateBackground(SKCanvas canvas, float width, float height, SKColor backgroundColor, SKColor strokeColor, float strokeWidth)
    {
        // Create the background rectangle as an SKRect
        var backgroundRect = new SKRect(0, 0, width, height);

        // Create a paint object for the background
        using var paint = new SKPaint();
        paint.Color = backgroundColor;
        paint.Style = SKPaintStyle.Fill;
        paint.IsAntialias = true;

        // Draw the rectangle on the canvas
        canvas.DrawRect(backgroundRect, paint);

        if (strokeWidth > 0)
        {
            // Optionally, add a stroke (border) around the rectangle
            using var strokePaint = new SKPaint();
            strokePaint.Color = strokeColor; // You can change this to any color for the stroke
            strokePaint.Style = SKPaintStyle.Stroke;
            strokePaint.StrokeWidth = strokeWidth;
            strokePaint.IsAntialias = true;
            
            // Draw the stroke (border) around the rectangle
            canvas.DrawRect(backgroundRect, strokePaint);
        }
    }

    public static void DrawHexagonToCanvas(SKCanvas svg, float cx, float cy, float size, SKColor fillColor,
        HexOrientation orientation)
    {
        if (orientation == HexOrientation.FlatTop) 
        {
            DrawFlatHexagonToCanvas(svg, cx, cy, size, fillColor);
        }
        else
        {
            DrawPointyHexagonToCanvas(svg, cx, cy, size, fillColor);
        }
    }
    public static SKPath DrawHexagon(float cx, float cy, float radius, HexOrientation orientation)
    {
        return orientation == HexOrientation.FlatTop ? DrawFlatHexagon(cx, cy, radius) : DrawPointyHexagon(cx, cy, radius);
    }
    
    public static SKPath DrawFlatHexagon(float cx, float cy, float size)
    {
        var path = new SKPath();
        for (var i = 0; i < 6; i++)
        {
            var angle = Math.PI / 180 * (i * 60); // Flat-top hexagon angles
            var x = cx + size * (float)Math.Cos(angle);
            var y = cy + size * (float)Math.Sin(angle);

            if (i == 0)
                path.MoveTo(x, y);
            else
                path.LineTo(x, y);
        }

        path.Close(); // Close the hexagon

        return path;
    }
    
    public static void DrawFlatHexagonToCanvas(SKCanvas svg, float cx, float cy, float size, SKColor fillColor)
    {
        var hexPath = DrawFlatHexagon(cx, cy, size);
        DrawHexagonPathToCanvas(svg, hexPath, fillColor);
    }

    public static void DrawHexagonPathToCanvas(SKCanvas svg, SKPath hexPath, SKColor fillColor)
    {
        using var paint = new SKPaint();
        paint.Style = SKPaintStyle.Fill;
        paint.Color = fillColor;
        paint.IsAntialias = true;
        svg.DrawPath(hexPath, paint);
    }

    public static void DrawPointyHexagonToCanvas(SKCanvas svg, float cx, float cy, float size, SKColor fillColor)
    {
        // Draw filled hexagon
        var path = DrawPointyHexagon(cx, cy, size);
        DrawHexagonPathToCanvas(svg, path, fillColor);
    }

    public static SKPath DrawPointyHexagon(float cx, float cy, float size)
    {
        var path = new SKPath();
        // start = 30°, corner straight up
        for (var i = 0; i < 6; i++)
        {
            var angle = Math.PI / 180.0 * (30 + i * 60);
            var x = cx + size * (float)Math.Cos(angle);
            var y = cy + size * (float)Math.Sin(angle);

            if (i == 0) path.MoveTo(x, y);
            else        path.LineTo(x, y);
        }
        path.Close();
        return path;
    }

    public static SKPath CreatePathFromPoints(string id, List<Vector2> points)
    {
        var path = new SKPath();

        if (points.Count < 2) 
            return path; // No valid path if fewer than 2 points

        // Move to the first point
        path.MoveTo((float)points[0].x, (float)points[0].y);

        // Add line segments
        for (var i = 1; i < points.Count; i++)
        {
            path.LineTo((float)points[i].x, (float)points[i].y);
        }

        return path;
    }

    public static void DrawPathOnCanvas(SKCanvas canvas, SKPath path, SKColor strokeColor, float strokeWidth = 1f)
    {
        using var paint = new SKPaint();
        paint.Style = SKPaintStyle.Stroke;
        paint.Color = strokeColor;
        paint.StrokeWidth = strokeWidth;
        paint.IsAntialias = true;

        canvas.DrawPath(path, paint);
    }
    
    public static void DrawTextAlongPath(SKCanvas canvas, SKPath path, string text, float fontSize, float offset,
       SKColor colorFill, SKColor colorStroke, float strokeWidth, float letterSpacing, float strokeOpacity,
        float dropShadowOffsetX, float dropShadowOffsetY, float dropShadowOpacity, SKColor dropShadowColor)
    {
        // Load custom font (or default if null)
        var typeface = FontManager.GetCustomFont(FontManager.FontFamily);
        using var font = new SKFont(typeface, fontSize);

        using var textPaint = new SKPaint();
        textPaint.IsAntialias = true;
        textPaint.Style = SKPaintStyle.Fill;
        textPaint.Color = colorFill;

        using var outlinePaint = new SKPaint();
        outlinePaint.IsAntialias = true;
        outlinePaint.Style = SKPaintStyle.Stroke;
        outlinePaint.StrokeWidth = strokeWidth;
        outlinePaint.Color = colorStroke.WithAlpha((byte)(strokeOpacity * 255));

        using var shadowPaint = new SKPaint();
        shadowPaint.IsAntialias = true;
        shadowPaint.Style = SKPaintStyle.Fill;
        shadowPaint.Color = dropShadowColor.WithAlpha((byte)(dropShadowOpacity * 255));
        // shadowPaint.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, dropShadowBlurRadius);

        // Apply drop shadow by offsetting the path
        using var shadowPath = new SKPath(path);
        shadowPath.Offset(dropShadowOffsetX, dropShadowOffsetY);
        DrawTextWithSpacingOnPath(canvas, shadowPath, text, font, shadowPaint, letterSpacing, offset);

        // Draw stroke outline
        DrawTextWithSpacingOnPath(canvas, path, text, font, outlinePaint, letterSpacing, offset);

        // Draw fill text
        DrawTextWithSpacingOnPath(canvas, path, text, font, textPaint, letterSpacing, offset);
    }
    
    private static void DrawTextWithSpacingOnPath(SKCanvas canvas, SKPath path, string text, SKFont font, SKPaint paint, float letterSpacing, float startOffset)
    {
        using var pathMeasure = new SKPathMeasure(path, false);
        if (pathMeasure.Length == 0) return;

        var distanceAlongPath = startOffset;

        foreach (var c in text)
        {
            var charString = c.ToString();
            var charWidth = (font.MeasureText(charString, paint) + letterSpacing)/2f;

            canvas.DrawTextOnPath(charString, path,  new SKPoint (distanceAlongPath, 0), false, font, paint);

            distanceAlongPath += charWidth;
        }
    }
    
    public static void DrawPolygon(SKCanvas canvas, List<LargeHexTile> points, SKColor colorFill, SKColor colorOutline,
        float strokeWidth, int imageSize)
    {
        if (points.Count < 2) return;
        var hexSize = AppSettings.GetLargeHexTileSize(imageSize);

        using var fillPaint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            Color = colorFill,
            IsAntialias = true
        };

        using var outlinePaint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = colorOutline,
            StrokeWidth = strokeWidth,
            IsAntialias = true
        };

        using var path = new SKPath();

        // Convert the first point
        var firstPoint = CoordinateUtilities.GetPixelPositionForLargeHexTile(points[0], hexSize, imageSize);
        path.MoveTo((float)firstPoint.x, (float)firstPoint.y);

        // Add each point to the path
        for (var i = 1; i < points.Count; i++)
        {
            var pixelPoint = CoordinateUtilities.GetPixelPositionForLargeHexTile(points[i], hexSize, imageSize);
            path.LineTo((float)pixelPoint.x, (float)pixelPoint.y);
        }

        // Close the polygon
        path.Close();

        // Draw fill
        canvas.DrawPath(path, fillPaint);

        // Draw outline
        canvas.DrawPath(path, outlinePaint);
    }

    public static void DrawPoints(SKCanvas canvas, List<Vector2> points, SKColor colorFill, float size)
    {
        using var paint = new SKPaint();
        paint.Style = SKPaintStyle.Fill;
        paint.Color = colorFill;
        paint.IsAntialias = true;

        foreach (var point in points)
        {
            canvas.DrawCircle((float)point.x, (float)point.y, size, paint);
        }
    }
    
    public static void DrawGraph(SKCanvas canvas, UndirectedGraph<VoronoiNode, Edge<VoronoiNode>> voronoi, SKColor color, float strokeWidth)
    {
        if (voronoi.EdgeCount == 0) return; // No edges to draw

        using var paint = new SKPaint();
        paint.Style = SKPaintStyle.Stroke;
        paint.Color = color;
        paint.StrokeWidth = strokeWidth;
        paint.IsAntialias = true;

        foreach (var edge in voronoi.Edges)
        {
            var start = new SKPoint((float)edge.Source.Position.x, (float)edge.Source.Position.y);
            var end = new SKPoint((float)edge.Target.Position.x, (float)edge.Target.Position.y);

            canvas.DrawLine(start, end, paint);
        }
    }

    public static float GetPathLength(SKPath path)
    {
        using var pathMeasure = new SKPathMeasure(path, false);
        return pathMeasure.Length;
    }
    
    public static ulong ToULong(this SKColor color)
    {
        return (uint)color;
    }


}