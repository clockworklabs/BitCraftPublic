using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;
using static WorldPathFinder;

namespace BitCraft
{
    // This is a "fake" buff that is intended to communicate to players that they are standing
    // on a tile that illuminated by a light source, and that they are therefore safe from enemies.
    public static class NearbyFlameFakeBuff
    {
        public static event Action<bool> OnIsNearbyFlameChanged;

        public static bool IsNearbyFlame { get; private set; }

        private static ActiveBuff _nearbyFlameBuff = null;
        public static ActiveBuff NearbyFlameBuff
        {
            get
            {
                if (_nearbyFlameBuff == null)
                {
                    _nearbyFlameBuff = new ActiveBuff()
                    {
                        BuffId = ParametersDesc.Values.NearbyFlameBuffId,
                        BuffDuration = -1, // Infinite
                    };
                }
                return _nearbyFlameBuff;
            }
        }

        public static void Init()
        {
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;
            LightCache.OnLightCacheUpdated += LightCache_OnLightCacheUpdated;
        }

        private static void LightCache_OnLightCacheUpdated()
        {
            if (Player.Local?._mobileEntityBehavior == null)
            {
                return;
            }

            var newIsTileIlluminated = LightCache.IsTileIlluminated(Player.Local._mobileEntityBehavior.SmallHexTileCoordinates);

            if (newIsTileIlluminated != IsNearbyFlame)
            {
                IsNearbyFlame = newIsTileIlluminated;
                NearbyFlameFakeBuff.OnIsNearbyFlameChanged?.Invoke(newIsTileIlluminated);
            }
        }

        private static void MobileEntityState_OnUpdate(EventContext update, MobileEntityState oldValue, MobileEntityState newValue)
        {
            if (Player.LocalEntityId != newValue.EntityId)
            {
                return;
            }

            var newIsTileIlluminated = LightCache.IsTileIlluminated(newValue.Destination.ParentSmallTile);

            if (newIsTileIlluminated != IsNearbyFlame)
            {
                IsNearbyFlame = newIsTileIlluminated;
                NearbyFlameFakeBuff.OnIsNearbyFlameChanged?.Invoke(newIsTileIlluminated);
            }
        }
    }
}