using BitCraft;

namespace WorldMapClientCommon.Source.WorldMap.EmpireArea;

/// <summary>
/// Contiguous area of large hex tiles
/// </summary>
public class EmpireArea(ulong empireEntityId)
{
    public ulong EmpireEntityId = empireEntityId;

    public HashSet<LargeHexTile> Area = new();
    public HashSet<LargeHexTile> Perimeter = new();
    public int InnerAreaCount => Area.Count(a => !Perimeter.Contains(a));

    public HashSet<ulong> ChunkIndexes = new();
    
    public bool AddAreaPosition(LargeHexTile pos)
    {
        ChunkIndexes.Add(pos.ChunkCoordinates.ChunkIndex);
        return Area.Add(pos);
    }

    public bool AddPerimeterPosition(LargeHexTile pos)
    {
        return Perimeter.Add(pos);
    }
    
    public int MinX, MaxX, MinZ, MaxZ;
    public void ComputeBounds()
    {
        MinX = Perimeter.Min(t => t.Coordinates.X);
        MaxX = Perimeter.Max(t => t.Coordinates.X);
        MinZ = Perimeter.Min(t => t.Coordinates.Z);
        MaxZ = Perimeter.Max(t => t.Coordinates.Z);
    }

    public bool IsCloseTo(EmpireArea otherArea, int distance)
    {
        // 1) AABB test in O(1):
        if (MinX - distance > otherArea.MaxX || MaxX + distance < otherArea.MinX ||
            MinZ - distance > otherArea.MaxZ || MaxZ + distance < otherArea.MinZ)
            return false;
        
        // 2) Fall back to the more expensive check
        foreach (var pos in Perimeter)
        {
            foreach (var otherPos in otherArea.Perimeter)
            {
                if (pos.DistanceTo(otherPos) <= distance) return true;
            }
        }

        return false;
    }
}