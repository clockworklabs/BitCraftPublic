using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class FootprintTile
    {
        public static bool IsCompatible(FootprintType previousFootprint, FootprintType newFootprint)
        {
            //Platforms only conflict with other platforms. Whether a building may stand on a platform is checked separately
            //(FloatingPlatformDesc.SupportsBuildings). Mirrors footprint_delta.rs on the server.
            if (previousFootprint == FootprintType.Platform)
            {
                return newFootprint != FootprintType.Platform;
            }
            if (newFootprint == FootprintType.Platform)
            {
                return previousFootprint != FootprintType.Hitbox && previousFootprint != FootprintType.Walkable;
            }

            switch (previousFootprint)
            {
                case FootprintType.Hitbox:
                case FootprintType.Walkable:
                    return false;
                case FootprintType.WalkableResource:
                    return true;
                case FootprintType.Perimeter:
                    return newFootprint == FootprintType.Perimeter || newFootprint == FootprintType.WalkableResource;
            }
            return false;
        }
    }
}