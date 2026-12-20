using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class RelocateOverlay : RishElement<RelocateOverlayProps>
        {
            protected override Element Render() => SimpleConfirmationOverlay.Create(
                title: "Relocate",
                text: Props.relocationMinutes == 0 ? "Relocate your home to this new building?\nAny deployables inside the house will be moved outside and any dropped items will be deleted" : $"Relocate your home to this new building? Your home will be inaccessible for {{0}} while we move your home here and you won't be able to stop this once started.\nAny deployables inside the house will be moved outside and any dropped items will be deleted.\nIf your house is empty, it can be relocated instantly!|~{TimeFormat.Long(Props.relocationMinutes * 60)}",
                irreversable: true,
                confirmButtonText: "Relocate",
                confirmAction: Relocate,
                cancelAction: CloseOverlay);

            private void Relocate()
            {
                CloseOverlay();
                SpacetimeService.conn.Reducers.PlayerHousingChangeEntrance(Props.entityId, Props.relocationMinutes);
            }

            private void CloseOverlay() => Props.closeOverlay?.Invoke();
        }

        [RishValueType]
        public struct RelocateOverlayProps
        {
            public ulong entityId;
            public int relocationMinutes;

            [IgnoreComparison]
            public Action closeOverlay;
        }
    }
}