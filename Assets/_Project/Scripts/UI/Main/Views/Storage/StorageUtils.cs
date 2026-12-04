using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class StorageUtils
    {
        public static Modal.Size GetModalSize(int pocketsCount, bool isCargo) => isCargo
            ? pocketsCount switch
            {
                <= 18 => Modal.Size.SM,
                <= 32 => Modal.Size.MD,
                <= 50 => Modal.Size.LG,
                <= 72 => Modal.Size.XL,
                _ => Modal.Size.XXL
            }
            : pocketsCount switch
            {
                <= 25 => Modal.Size.XS,
                <= 36 => Modal.Size.SM,
                <= 48 => Modal.Size.MD,
                _ => Modal.Size.LG
            };

        public static bool TryGetAllowedItemIdForBuildingAtIndex(ulong ownerId, int itemIndex,
            out int allowedItemId)
        {
            allowedItemId = -1;
            if (!BuildingState.TryGet(ownerId, out var buildingState) ||
                !BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var buildingDesc)) return false;
            return TryGetAllowedItemIdForBuildingAtIndex(buildingDesc, itemIndex, out allowedItemId);
        }
        
        public static bool TryGetAllowedItemIdForBuildingAtIndex(BuildingDesc otherBuildingDesc, int itemIndex, out int allowedItemId)
        {
            allowedItemId = -1;
            var allowedItemsFunction =
                otherBuildingDesc.Functions.FirstOrDefault(a => a.AllowedItemIdPerSlot.Any() &&
                                                                //this should never happen, right?
                                                                a.AllowedItemIdPerSlot.Count > itemIndex);
            if (allowedItemsFunction != null)
            {
                allowedItemId = allowedItemsFunction.AllowedItemIdPerSlot[itemIndex];
            }

            return allowedItemId >= 0;
        }
    }
}