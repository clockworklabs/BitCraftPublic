using BitCraft;
using BitCraft.Spacetime;
using WorldMapClientCommon.Config;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public class WorldMapperUtilities
{
    public static void IterateOverWorldAndDo(
        int imageSize,
        int width,
        int height,
        int chunkWidthMegaHex,
        HexOrientation orientation,
        Action<int, int, float, float> action
    )
    {
        var worldSize = AppSettings.WorldSize;
        // half the diameter in world units
        var r = (float)imageSize / worldSize / chunkWidthMegaHex / 2f;

        // spacing between hex centers
        var cxScale = orientation == HexOrientation.FlatTop
            ? 1.5f * r
            : (float)(Math.Sqrt(3) * r);

        var cyScale = orientation == HexOrientation.FlatTop
            ? (float)(Math.Sqrt(3) * r)
            : 1.5f * r;

        // the “stagger” offset
        var xOffset = orientation == HexOrientation.PointyTop
            ? (float)(Math.Sqrt(3) * r / 2f)
            : 0f;
        var yOffset = orientation == HexOrientation.FlatTop
            ? (float)(Math.Sqrt(3) * r / 2f)
            : 0f;

        var cols = (int)Math.Floor(width  / cxScale);
        var rows = (int)Math.Floor(height / cyScale);

        for (var x = 0; x < cols; x++)
        {
            for (var y = 0; y < rows; y++)
            {
                // base center
                var cx = x * cxScale;
                var cy = y * cyScale;

                switch (orientation)
                {
                    // apply the stagger for flat vs. pointy
                    case HexOrientation.FlatTop when (x & 1) == 1:
                        cy += yOffset;
                        break;
                    case HexOrientation.PointyTop when (y & 1) == 1:
                        cx += xOffset;
                        break;
                }

                action?.Invoke(x, y, cx, cy);
            }
        }
    }

    private static readonly Dictionary<byte, GlobalHexTypeCode> _surfaceTypeToGlobalEmpireHexTypeCodes =
        new()
        {
            { (byte)SurfaceType.Ground, GlobalHexTypeCode.Land },
            { (byte)SurfaceType.Ocean, GlobalHexTypeCode.Ocean },
            { (byte)SurfaceType.OceanBiome, GlobalHexTypeCode.Ocean },
            { (byte)SurfaceType.Lake, GlobalHexTypeCode.Lake },
            { (byte)SurfaceType.River, GlobalHexTypeCode.River },
            { (byte)SurfaceType.Swamp, GlobalHexTypeCode.Swamp },
        };

    public static byte GetLandTypeFromSurfaceType(SurfaceType surfaceType)
    {
        return (byte)_surfaceTypeToGlobalEmpireHexTypeCodes.GetValueOrDefault((byte)surfaceType,
            GlobalHexTypeCode.Ocean);
    }
}