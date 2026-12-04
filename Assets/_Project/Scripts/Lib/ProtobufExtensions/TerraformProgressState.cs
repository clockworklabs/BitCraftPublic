namespace BitCraft.Spacetime
{
    public partial class TerraformProgressState
    {
        public static TerraformProgressState Get(ulong entityId) => SpacetimeService.conn.Db.TerraformProgressState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out TerraformProgressState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public int GetDigDirection(LargeHexTile largeHexTile)
        {
            TerrainChunks.TryGetElevation(largeHexTile, out var elevation);

            return FinalHeightTarget == short.MaxValue ? 0 :

                NextHeightTarget == FinalHeightTarget
                ?
                FinalHeightTarget - elevation
                : FinalHeightTarget > NextHeightTarget
                    ? 1
                    : -1;
        }

        public bool Completed(LargeHexTile largeHexTile)
        {
            TerrainChunks.TryGetElevation(largeHexTile, out var elevation);

            // Continue crafting until recipe is finished
            return Progress < 0 ||
                   FinalHeightTarget == short.MaxValue ||

                   FinalHeightTarget == elevation;

        }

        public int GetProgress()
        {
            return Progress >= 0 ? Progress : 0;
        }
    }
}