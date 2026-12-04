using System;

namespace BitCraft.Global
{
    public partial class RegionControlInfo
    {
        public static bool CanTransferToRegion(byte regionIndex)
        {
            var region = SpacetimeService.global.Db.RegionControlInfo.RegionId.Find(regionIndex);
            if (region == null || !region.Initialized) return false; //Region doesn't have a world uploaded
            if (!region.AllowPlayers)
            {
#if !BITCRAFT_PRODUCTION
                if (!CheatModes.IsGameMaster)
#endif
                {
                    return false;
                }
            }

            return true;
        }
    }
}