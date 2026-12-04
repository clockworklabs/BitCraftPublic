using UnityEngine;
using BitCraft.Spacetime;

public static class HexMetrics
{
    public const float RadiusRatio = 0.866025404f;
    public const float TerrainOuterRadius = 10f;
    public const float TerrainInnerRadius = TerrainOuterRadius * RadiusRatio;

    public const float OuterRadius = TerrainOuterRadius / 3;
    public const float InnerRadius = OuterRadius * RadiusRatio;

    public const float ChunkWidth = HexMetrics.TerrainInnerRadius * 2f * TerrainChunkState.Width;
    public const float ChunkHeight = HexMetrics.TerrainOuterRadius * 1.5f * TerrainChunkState.Height;

    public const float SolidFactor = 0.95f;
    public const float SeparatorDepthFactor = 0.5f;
    public const float BlendFactor = 1f - SolidFactor;
    public const float CellPerturbStrength = 4f;
    public const int NumNeighbors = 6;
    public const float ElevationStep = 1f;
    public const float WaterElevationOffset = -0.5f * ElevationStep;
    public const float WaterFactor = 0.6f;
    public const float WaterBlendFactor = 1f - WaterFactor;
    public const float BridgeWidth = (1 - SolidFactor) * TerrainOuterRadius;

    public const int HashGridSize = 256;
    public const float HashGridScale = 0.25f;

    private static float[] _hashGrid;

    public static readonly Vector3[] LargeHexTileCorners =
    {
        new(0f, 0f, TerrainOuterRadius),
        new(TerrainInnerRadius, 0f, 0.5f * TerrainOuterRadius),
        new(TerrainInnerRadius, 0f, -0.5f * TerrainOuterRadius),
        new(0f, 0f, -TerrainOuterRadius),
        new(-TerrainInnerRadius, 0f, -0.5f * TerrainOuterRadius),
        new(-TerrainInnerRadius, 0f, 0.5f * TerrainOuterRadius),
        new(0f, 0f, TerrainOuterRadius)
    };
    public static readonly Vector2[] LargeHexTileCorners2D =
    {
        new(0f, TerrainOuterRadius),
        new(TerrainInnerRadius, 0.5f * TerrainOuterRadius),
        new(TerrainInnerRadius, -0.5f * TerrainOuterRadius),
        new(0f, -TerrainOuterRadius),
        new(-TerrainInnerRadius, -0.5f * TerrainOuterRadius),
        new(-TerrainInnerRadius, 0.5f * TerrainOuterRadius),
        new(0f, TerrainOuterRadius)
    };

    public static readonly Vector3[] SmallHexTileCorners =
    {
        new(0f, 0f, OuterRadius),
        new(InnerRadius, 0f, 0.5f * OuterRadius),
        new(InnerRadius, 0f, -0.5f * OuterRadius),
        new(0f, 0f, -OuterRadius),
        new(-InnerRadius, 0f, -0.5f * OuterRadius),
        new(-InnerRadius, 0f, 0.5f * OuterRadius),
        new(0f, 0f, OuterRadius)
    };

    public static readonly Vector3[] SmallHexTileMidpoints =
    {
        (SmallHexTileCorners[0] + SmallHexTileCorners[1]) / 2,
        (SmallHexTileCorners[1] + SmallHexTileCorners[2]) / 2,
        (SmallHexTileCorners[2] + SmallHexTileCorners[3]) / 2,
        (SmallHexTileCorners[3] + SmallHexTileCorners[4]) / 2,
        (SmallHexTileCorners[4] + SmallHexTileCorners[5]) / 2,
        (SmallHexTileCorners[5] + SmallHexTileCorners[0]) / 2,
    };

    public static readonly Vector3[] InnerTerrainCorners =
    {
        new Vector3(0f, 0f, TerrainOuterRadius) * SolidFactor,
        new Vector3(TerrainInnerRadius, 0f, 0.5f * TerrainOuterRadius) * SolidFactor,
        new Vector3(TerrainInnerRadius, 0f, -0.5f * TerrainOuterRadius) * SolidFactor,
        new Vector3(0f, 0f, -TerrainOuterRadius) * SolidFactor,
        new Vector3(-TerrainInnerRadius, 0f, -0.5f * TerrainOuterRadius) * SolidFactor,
        new Vector3(-TerrainInnerRadius, 0f, 0.5f * TerrainOuterRadius) * SolidFactor,
        new Vector3(0f, 0f, TerrainOuterRadius) * SolidFactor
    };

    public static readonly Vector3[] TerrainInnerMidpoints =
    {
        (InnerTerrainCorners[0] + InnerTerrainCorners[1]) / 2,
        (InnerTerrainCorners[1] + InnerTerrainCorners[2]) / 2,
        (InnerTerrainCorners[2] + InnerTerrainCorners[3]) / 2,
        (InnerTerrainCorners[3] + InnerTerrainCorners[4]) / 2,
        (InnerTerrainCorners[4] + InnerTerrainCorners[5]) / 2,
        (InnerTerrainCorners[5] + InnerTerrainCorners[0]) / 2,
    };

    public static readonly Vector3[] Corners =
    {
        new(0f, 0f, OuterRadius),
        new(InnerRadius, 0f, 0.5f * OuterRadius),
        new(InnerRadius, 0f, -0.5f * OuterRadius),
        new(0f, 0f, -OuterRadius),
        new(-InnerRadius, 0f, -0.5f * OuterRadius),
        new(-InnerRadius, 0f, 0.5f * OuterRadius),
        new(0f, 0f, OuterRadius)
    };

    public static readonly Vector3[] VertDirectionMultipliers = new Vector3[] //Index == HexDirection value
    {
        default, //NE
        new(1, 0, 0.5f), //ENE
        default, //E
        new(1, 0, -0.5f), //ESE
        default, //SE
        new(0, 0, -1f), //S
        default, //SW
        new(-1, 0, -0.5f), //WSW
        default, //W
        new(-1, 0, 0.5f), //WNW
        default, //NW
        new(0, 0, 1) //N
    };

    public static readonly Vector2[] VertDirectionMultipliers2D = new Vector2[] //Index == HexDirection value
    {
        TerrainInnerMidpoints[0].xz().normalized, //NE
        new Vector2(1, 0.5f).normalized, //ENE
        TerrainInnerMidpoints[1].xz().normalized, //E
        new Vector2(1, -0.5f).normalized, //ESE
        TerrainInnerMidpoints[2].xz().normalized, //SE
        new Vector2(0, -1f).normalized, //S
        TerrainInnerMidpoints[3].xz().normalized, //SW
        new Vector2(-1, -0.5f).normalized, //WSW
        TerrainInnerMidpoints[4].xz().normalized, //W
        new Vector2(-1, 0.5f).normalized, //WNW
        TerrainInnerMidpoints[5].xz().normalized, //NW
        new Vector2(0, 1).normalized //N
    };

    public static readonly Vector2[] VertPointyDirectionMultipliers2D = new Vector2[]
    {
        new(1, 0.5f), //ENE
        new(1, -0.5f), //ESE
        new(0, -1f), //S
        new(-1, -0.5f), //WSW
        new(-1, 0.5f), //WNW
        new(0, 1) //N
    };

    public static void InitializeHashGrid(int seed)
    {
        _hashGrid = new float[HashGridSize * HashGridSize];
        var currentState = Random.state;
        Random.InitState(seed);
        for (var i = 0; i < _hashGrid.Length; i++)
        {
            _hashGrid[i] = Random.value;
        }

        Random.state = currentState;
    }

    public static float SampleHashGrid(Vector3 position)
    {
        var x = (int)(position.x * HashGridScale) % HashGridSize;
        if (x < 0)
        {
            x += HashGridSize;
        }

        var z = (int)(position.z * HashGridScale) % HashGridSize;
        if (z < 0)
        {
            z += HashGridSize;
        }

        return _hashGrid[x + z * HashGridSize];
    }

    public static Vector3 GetFirstCorner(HexDirection direction, bool terrain = true)
    {
        if (terrain)
        {
            return LargeHexTileCorners[(int)direction >> 1];
        }

        return Corners[(int)direction >> 1];
    }

    public static Vector3 GetSecondCorner(HexDirection direction, bool terrain = true)
    {
        if (terrain)
        {
            return LargeHexTileCorners[((int)direction >> 1) + 1];
        }

        return Corners[((int)direction >> 1) + 1];
    }

    public static Vector3 GetFirstSolidCorner(HexDirection direction)
    {
        return GetFirstCorner(direction) * SolidFactor;
    }

    public static Vector3 GetSecondSolidCorner(HexDirection direction)
    {
        return GetSecondCorner(direction) * SolidFactor;
    }

    public static Vector3 GetBridge(HexDirection direction, int scale)
    {
        var midpoint = 0.5f * (GetFirstCorner(direction) * scale + GetSecondCorner(direction) * scale);
        return BlendFactor * midpoint;
    }
}