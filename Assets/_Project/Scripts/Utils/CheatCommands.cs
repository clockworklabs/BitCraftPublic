#if !BITCRAFT_PRODUCTION || UNITY_EDITOR
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using System.Collections.Generic;

namespace BitCraft.Cheats
{
    public static class CheatCommands
    {
        public static void GrantItem(ulong playerId, int itemId, int quantity)
        {
            SpacetimeService.conn.Reducers.CheatItemStackGrant(playerId, itemId, quantity, false);
        }

        public static void GrantShards(ulong playerId, int quantity)
        {
            // SpacetimeService.conn.Reducers.CheatShardsGrant(new CheatShardsGrantRequest { OwnerEntityId = playerId, Shards = quantity });
            var user = SpacetimeService.conn.Db.UserState.EntityId.Find(playerId);
            if (user != null)
            {
                SpacetimeService.global.Reducers.AdminGrantShards(user.Identity.ToString(), (int)quantity);
            }
        }

        public static void GrantClockworkTitle(ulong playerId)
        {
            var user = SpacetimeService.conn.Db.UserState.EntityId.Find(playerId);
            if (user != null)
            {
                SpacetimeService.conn.Reducers.AdminGrantCollectibles(user.Identity.ToString(), new List<int>() { 1 });
            }
        }

        public static void GrantAndEquipItem(ulong playerId, int itemId, int quantity)
        {
            SpacetimeService.conn.Reducers.CheatItemStackGrantAndEquip(playerId, itemId, quantity, false);
        }

        public static void GrantExperience(ulong playerId, int skillId, int amount)
        {
            SpacetimeService.conn.Reducers.CheatExperienceGrant(new CheatExperienceGrantRequest() { OwnerEntityId = playerId, SkillId = skillId, Amount = amount });
        }

        public static void GrantCargo(ulong playerId, int cargoId)
        {
            SpacetimeService.conn.Reducers.CheatItemStackGrant(playerId, cargoId, 1, true);
        }

        public static void GrantKnowledge(ulong playerId, bool alsoLearn)
        {
            SpacetimeService.conn.Reducers.CheatGrantKnowledge(new CheatGrantKnowledgeRequest() { TargetEntityId = playerId, AlsoLearn = alsoLearn });
        }

        public static void Warp(ulong playerId, int playerX, int playerZ)
        {
            SpacetimeService.conn.Reducers.CheatWarp(new CheatWarpRequest() { OwnerEntityId = playerId, Location = new OffsetCoordinatesLargeMessage() { X = playerX, Z = playerZ, Dimension = 1 } });
        }

        public static void DiscoverMap(ulong playerId)
        {
            SpacetimeService.conn.Reducers.CheatDiscoverMap(new CheatDiscoverMapRequest() { TargetEntityId = playerId });
        }

        public static void ToggleCollectible(ulong playerId, int itemDeedId)
        {
            SpacetimeService.conn.Reducers.CheatToggleActiveCollectible(new CheatToggleActiveCollectibleRequest() { OwnerEntityId = playerId, ItemDeedId = itemDeedId });
        }

        public static void TeleportFloat(ulong playerId, int x, int z)
        {
            SpacetimeService.conn.Reducers.CheatTeleportFloat(new CheatTeleportFloatRequest() { PlayerEntityId = playerId, Destination = new OffsetCoordinatesFloat() { X = x, Z = z, Dimension = 1 } });
        }

        public static void CheatSkipOnboarding()
        {
            QuestChainManager.Instance.SkipOnboarding();
        }

        public static void RestorePlayerState(string username, bool restorePosition, bool forceSignout, bool restoreAllDeployablesPositions, bool storeDeployables, bool clearCargo, bool clearItems, bool clearAllInventories)
        {
            SpacetimeService.conn.Reducers.AdminRestorePlayerState(username, restorePosition, forceSignout, restoreAllDeployablesPositions, storeDeployables, clearCargo, clearItems, clearAllInventories);
        }

        public static void ClearBuffsAndDebuffs(ulong playerId)
        {
            SpacetimeService.conn.Reducers.CheatClearBuffsAndDebuffs(playerId);
        }

        public static void PlaceBuilding(SmallHexTile coord, int recipeId)
        {
            SpacetimeService.conn.Reducers.CheatBuildingPlace(new PlayerProjectSitePlaceRequest(coord, recipeId, 0, 0));
        }

        public static void KillEntity(ulong entityId)
        {
            SpacetimeService.conn.Reducers.CheatKill(entityId);
        }
    }
}
#endif