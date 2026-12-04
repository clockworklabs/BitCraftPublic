using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class OffsetCoordinatesSmallMessage
    {
        [JsonIgnore]
        public SmallHexTile Coordinates => new SmallHexTile(ToOffsetCoordinates());
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator OffsetCoordinates(OffsetCoordinatesSmallMessage msg)
        {
            return msg.ToOffsetCoordinates();
        }

        public static implicit operator SmallHexTile(OffsetCoordinatesSmallMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator OffsetCoordinatesSmallMessage(OffsetCoordinates oc)
        {
            return new OffsetCoordinatesSmallMessage()
            {
                X = oc.X,
                Z = oc.Z,
                Dimension = oc.Dimension
            };
        }

        public static implicit operator OffsetCoordinatesSmallMessage(SmallHexTile coord)
        {
            return (OffsetCoordinatesSmallMessage)coord.ToOffsetCoordinates();
        }
    }

    public partial class OffsetCoordinatesLargeMessage
    {
        [JsonIgnore]
        public LargeHexTile Coordinates => new LargeHexTile(ToOffsetCoordinates());
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator OffsetCoordinates(OffsetCoordinatesLargeMessage msg)
        {
            return msg.ToOffsetCoordinates();
        }

        public static implicit operator LargeHexTile(OffsetCoordinatesLargeMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator OffsetCoordinatesLargeMessage(OffsetCoordinates oc)
        {
            return new OffsetCoordinatesLargeMessage()
            {
                X = oc.X,
                Z = oc.Z,
                Dimension = oc.Dimension
            };
        }

        public static implicit operator OffsetCoordinatesLargeMessage(LargeHexTile coord)
        {
            return (OffsetCoordinatesLargeMessage)coord.ToOffsetCoordinates();
        }
    }

    public partial class OffsetCoordinatesFloat
    {
        [JsonIgnore]
        public FloatHexTile Coordinates => new FloatHexTile(ToOffsetCoordinates());
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator OffsetCoordinates(OffsetCoordinatesFloat msg)
        {
            return msg.ToOffsetCoordinates();
        }

        public static implicit operator FloatHexTile(OffsetCoordinatesFloat msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator OffsetCoordinatesFloat(OffsetCoordinates oc)
        {
            return new OffsetCoordinatesFloat()
            {
                X = oc.X,
                Z = oc.Z,
                Dimension = oc.Dimension
            };
        }

        public static implicit operator OffsetCoordinatesFloat(FloatHexTile coord)
        {
            return (OffsetCoordinatesFloat)coord.ToOffsetCoordinates();
        }
    }

    public partial class SmallHexTileMessage
    {
        [JsonIgnore]
        public SmallHexTile Coordinates => new SmallHexTile(X, Z, Dimension);
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator SmallHexTile(SmallHexTileMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator SmallHexTileMessage(SmallHexTile coord)
        {
            var hc = coord.Coordinates;
            return new SmallHexTileMessage()
            {
                X = hc.X,
                Z = hc.Z,
                Dimension = hc.Dimension
            };
        }
    }

    public partial class LargeHexTileMessage
    {
        [JsonIgnore]
        public LargeHexTile Coordinates => new LargeHexTile(X, Z, Dimension);
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator LargeHexTile(LargeHexTileMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator LargeHexTileMessage(LargeHexTile coord)
        {
            var hc = coord.Coordinates;
            return new LargeHexTileMessage()
            {
                X = hc.X,
                Z = hc.Z,
                Dimension = hc.Dimension
            };
        }
    }

    public partial class FloatHexTileMessage
    {
        [JsonIgnore]
        public FloatHexTile Coordinates => new FloatHexTile(X, Z, Dimension);
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator FloatHexTile(FloatHexTileMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator FloatHexTileMessage(FloatHexTile coord)
        {
            var hc = coord.Coordinates;
            return new FloatHexTileMessage()
            {
                X = hc.X,
                Z = hc.Z,
                Dimension = hc.Dimension
            };
        }
    }
}

namespace BitCraft.Global
{
    public partial class OffsetCoordinatesSmallMessage
    {
        [JsonIgnore]
        public SmallHexTile Coordinates => new SmallHexTile(ToOffsetCoordinates());
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator OffsetCoordinates(OffsetCoordinatesSmallMessage msg)
        {
            return msg.ToOffsetCoordinates();
        }

        public static implicit operator SmallHexTile(OffsetCoordinatesSmallMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator OffsetCoordinatesSmallMessage(OffsetCoordinates oc)
        {
            return new OffsetCoordinatesSmallMessage()
            {
                X = oc.X,
                Z = oc.Z,
                Dimension = oc.Dimension
            };
        }

        public static implicit operator OffsetCoordinatesSmallMessage(SmallHexTile coord)
        {
            return (OffsetCoordinatesSmallMessage)coord.ToOffsetCoordinates();
        }
    }

    public partial class OffsetCoordinatesFloat
    {
        [JsonIgnore]
        public FloatHexTile Coordinates => new FloatHexTile(ToOffsetCoordinates());
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator OffsetCoordinates(OffsetCoordinatesFloat msg)
        {
            return msg.ToOffsetCoordinates();
        }

        public static implicit operator FloatHexTile(OffsetCoordinatesFloat msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator OffsetCoordinatesFloat(OffsetCoordinates oc)
        {
            return new OffsetCoordinatesFloat()
            {
                X = oc.X,
                Z = oc.Z,
                Dimension = oc.Dimension
            };
        }

        public static implicit operator OffsetCoordinatesFloat(FloatHexTile coord)
        {
            return (OffsetCoordinatesFloat)coord.ToOffsetCoordinates();
        }
    }

    public partial class LargeHexTileMessage
    {
        [JsonIgnore]
        public LargeHexTile Coordinates => new LargeHexTile(X, Z, Dimension);
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator LargeHexTile(LargeHexTileMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator LargeHexTileMessage(LargeHexTile coord)
        {
            var hc = coord.Coordinates;
            return new LargeHexTileMessage()
            {
                X = hc.X,
                Z = hc.Z,
                Dimension = hc.Dimension
            };
        }
    }

    public partial class FloatHexTileMessage
    {
        [JsonIgnore]
        public FloatHexTile Coordinates => new FloatHexTile(X, Z, Dimension);
        public OffsetCoordinates ToOffsetCoordinates() => new OffsetCoordinates(X, Z, Dimension);

        public static implicit operator FloatHexTile(FloatHexTileMessage msg)
        {
            return msg.Coordinates;
        }

        public static implicit operator FloatHexTileMessage(FloatHexTile coord)
        {
            var hc = coord.Coordinates;
            return new FloatHexTileMessage()
            {
                X = hc.X,
                Z = hc.Z,
                Dimension = hc.Dimension
            };
        }
    }
}