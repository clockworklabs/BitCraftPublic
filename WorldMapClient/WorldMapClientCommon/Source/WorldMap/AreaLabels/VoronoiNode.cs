
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels;
public class VoronoiNode : IComparable<VoronoiNode>
{
    private static int _idCounter = 0; // Auto-incrementing ID counter

    public int Id { get; }
    public Vector2 Position { get; }

    public VoronoiNode(Vector2 position)
    {
        Id = _idCounter++;  // Assign unique ID
        Position = position;
    }

    public override bool Equals(object obj)
    {
        return obj is VoronoiNode other && Id == other.Id;
    }
    
    public bool Equals(Vector2 position)
    {
        return Position.Equals(position);
    }

    public override int GetHashCode()
    {
        return Id;
    }

    public override string ToString()
    {
        return $"Node {Id} @ {Position}";
    }

    public int CompareTo(VoronoiNode other)
    {
        if (ReferenceEquals(this, other)) return 0;
        if (other is null) return 1;
        var idComparison = Id.CompareTo(other.Id);
        if (idComparison != 0) return idComparison;
        return Position.CompareTo(other.Position);
    }
    
}