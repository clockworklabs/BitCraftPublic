using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class DeconstructOverlay : RishElement<DeconstructOverlayProps>
        {
            protected override Element Render() => SimpleConfirmationOverlay.Create(
                title: "Prepare for Deconstruction",
                text: "Before deconstructing this building, you will need to evict all tenants. By preparing, you will start the eviction process for all tenants and no new tenants can move in. This action cannot be undone.",
                irreversable: true,
                confirmButtonText: "Prepare",
                confirmAction: Deconstruct,
                cancelAction: CloseOverlay);

            private void Deconstruct()
            {
                CloseOverlay();
                UnityEngine.Debug.LogError("Deconstruct Not Implemented Yet");
            }

            private void CloseOverlay() => Props.closeOverlay?.Invoke();
        }

        [RishValueType]
        public struct DeconstructOverlayProps
        {
            public ulong entityId;
            public RishString username;

            [IgnoreComparison]
            public Action closeOverlay;
        }
    }
}