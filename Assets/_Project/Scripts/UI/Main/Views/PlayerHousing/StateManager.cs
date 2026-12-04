using BitCraft.Spacetime;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public static partial class StateManager
        {
            private static ulong EntityId { get; set; }
            private static ulong ClaimEntityId { get; set; }
            private static SubscriptionHandle RegionSubscription { get; set; }
            private static Global.SubscriptionHandle GlobalSubscription { get; set; }

            public static void Subscribe(ulong entityId)
            {
                if (entityId == EntityId) return;
                if (RegionSubscription != null && RegionSubscription.IsActive)
                {
                    RegionSubscription.Unsubscribe();
                }
                if (GlobalSubscription != null && GlobalSubscription.IsActive)
                {
                    GlobalSubscription.Unsubscribe();
                }
                if (!BuildingState.TryGet(entityId, out var buildingState)) return;
                var claimEntityId = buildingState.ClaimEntityId;
                if (claimEntityId <= 0) return;
                ClaimEntityId = claimEntityId;
                if (EntityId <= 0)
                {
                    GameInitializer.onLoadingProgress += OnLoadingProgress;
                    Player.Local.PlayerMoved.Add(Sappy.UpdateCurrentLocation);
                }
                EntityId = entityId;

                RegionSubscription = SpacetimeService.conn.SubscriptionBuilder().Subscribe(new[]
                {
                    $"SELECT * FROM player_housing_state WHERE entrance_building_entity_id = {entityId}",
                    $"SELECT * FROM player_housing_evict_player_timer WHERE building_entity_id = {entityId}"
                });
                GlobalSubscription = SpacetimeService.global.SubscriptionBuilder().OnError((err, exception) => UnityEngine.Debug.LogError(exception.Message)).Subscribe(new[]
                {
                    $"SELECT * FROM player_housing_state WHERE entity_id = {Player.LocalEntityId}",
                    $"SELECT player_username_state.* FROM player_username_state JOIN player_housing_state ON player_username_state.entity_id = player_housing_state.entity_id WHERE player_housing_state.entrance_building_entity_id = {entityId}",
                });
            }

            private static void Unsubscribe()
            {
                GameInitializer.onLoadingProgress -= OnLoadingProgress;
                Player.Local.PlayerMoved.Remove(Sappy.UpdateCurrentLocation);
                EntityId = 0;
                ClaimEntityId = 0;
                if (RegionSubscription != null && RegionSubscription.IsActive)
                {
                    RegionSubscription.Unsubscribe();
                }
                RegionSubscription = null;
                if (GlobalSubscription != null && GlobalSubscription.IsActive)
                {
                    GlobalSubscription.Unsubscribe();
                }
                GlobalSubscription = null;
            }

            [SapTarget]
            private static void UpdateCurrentLocation()
            {
                var coordinates = Player.Local.SmallHexTileCoordinates;
                var currentClaimEntityId = ClaimTileState.TryGetClaimOnTile(coordinates);
                if (currentClaimEntityId != ClaimEntityId)
                {
                    Unsubscribe();
                }
            }

            private static void OnLoadingProgress(float value, string _)
            {
                if (Mathf.Approximately(value, 1)) return;

                Unsubscribe();
            }
        }
    }
}