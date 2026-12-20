using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class EvictOverlay : RishElement<EvictOverlayProps>
        {
            protected override Element Render() => SimpleConfirmationOverlay.Create(
                title: "Evict",
                text: $"Are you sure you want to evict <b>{{0}}</b> from their home?|~{Props.username}",
                irreversable: true,
                confirmButtonText: "Evict",
                confirmAction: Evict,
                cancelAction: CloseOverlay);

            private void Evict()
            {
                CloseOverlay();
                SpacetimeService.conn.Reducers.PlayerHousingEvictPlayer(new PlayerHousingEvictPlayerRequest
                {
                    BuildingEntityId = Props.buildingEntityId,
                    OwnerEntityId = Props.entityId
                });
            }

            private void CloseOverlay() => Props.closeOverlay?.Invoke();
        }

        [RishValueType]
        public struct EvictOverlayProps
        {
            public ulong buildingEntityId;
            public ulong entityId;
            public RishString username;

            [IgnoreComparison]
            public Action closeOverlay;
        }
    }
}