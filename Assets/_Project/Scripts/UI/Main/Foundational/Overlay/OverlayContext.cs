using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class OverlayContext : RishElement<OverlayContextProps, OverlayContextState>
    {
        private const float ShadowOpacity = 0.8f;
        
        protected override Element Render()
        {
            var overlays = new Children();
            var shadowOpacity = ShadowOpacity / State.overlays.Count;
            foreach (var holder in State.overlays)
            {
                overlays.Add(OverlayHolder.Create(
                    key: holder.overlayKey,
                    shadowOpacity: shadowOpacity,
                    shadowSpriteAddress: Props.overlayShadowSpriteAddress,
                    overlay: holder.overlay));
            }
            
            return Div.Create(
                attributes: Props.attributes,
                children: new Children
                {
                    Props.children,
                    overlays
                });
        }

        public ulong PushOverlay(Overlay overlay)
        {
            if (!overlay.IsValid) return 0;
            
            var key = State.overlays.Count > 0 ? State.overlays[^1].overlayKey + 1 : 1;
            using (ManagedContext.New())
            {
                SetOverlays(new RishList<OverlayHolderProps>
                {
                    State.overlays,
                    new()
                    {
                        overlayKey = key,
                        overlay = overlay
                    }
                });
            }

            return key;
        }

        public void PopOverlay() => RemoveOverlay(State.overlays.Count > 0 ? State.overlays[^1].overlayKey : 0);

        public void RemoveOverlay(ulong key)
        {
            if (State.overlays.Count <= 0) return;

            using (ManagedContext.New())
            {
                var overlays = new RishList<OverlayHolderProps>();
                foreach (var holder in State.overlays)
                {
                    if (holder.overlayKey == key) continue;
                    overlays.Add(overlays);
                }
                if (overlays.Count == State.overlays.Count) return;
                SetOverlays(overlays);
            }
        }
    }

    [RishValueType]
    public struct OverlayContextProps
    {
        [Expand]
        public VisualAttributes attributes;
        public RishString overlayShadowSpriteAddress;
        public Children children;
    }

    [RishValueType]
    public struct OverlayContextState
    {
        public RishList<OverlayContext.OverlayHolderProps> overlays;
    }
}