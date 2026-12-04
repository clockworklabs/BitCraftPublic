using System.Collections.Generic;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal : RishElement<TradeFinderModalProps>
    {
        protected override Element Render() => UniqueModal.Create(
            type: ModalType.TradeFinder,
            size: Modal.Size.XXL,
            content: Content.Create(Props));

        // Temporary workaround until we have incremental subscriptions
        // public static BuildingState GetBuildingState(ulong entityId) => SharedState.GetBuyOrder(entityId);
        // public static TradeOrderState GetTradeOrderState(ulong entityId) => SharedState.GetTradeOrderState(entityId);
        // public static async Task<List<InventoryState>> GetInventoryStatesByOwner(ulong entityId)
        // {
        //     if (!SharedState.Initialized) return null;
        //
        //     return await SharedState.GetInventoryStatesByOwner(entityId);
        // }
    }

    [RishValueType]
    public struct TradeFinderModalProps
    {
        public ShopFilterData inputFilter;
    }
}