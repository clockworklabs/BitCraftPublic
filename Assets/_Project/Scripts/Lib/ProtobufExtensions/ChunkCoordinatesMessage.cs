using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ChunkCoordinatesMessage
    {
        public ChunkCoordinates Coordinates => new ChunkCoordinates((short)X, (short)Z, Dimension);

        public ulong ChunkIndex => Coordinates.ChunkIndex;
    }
}