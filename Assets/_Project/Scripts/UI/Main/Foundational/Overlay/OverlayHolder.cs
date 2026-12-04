using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class OverlayContext
    {
        public partial class OverlayHolder : RishElement<OverlayHolderProps>, IPropsListener
        {
            public OverlayHolder()
            {
                RegisterCallback<KeyDownEvent>(OnKeyDown);
            }

            void IPropsListener.PropsDidChange()
            {
                if (!Props.overlay.canBeDismissed) return;
                Focusable();
                Focus();
            }
            void IPropsListener.PropsWillChange()
            {
                Blur();
                NotFocusable();
            }

            protected override Element Render() => Div.Create(
                attributes: new ClassName
                {
                    "absolute-fill",
                    "justify-content-center",
                    "align-items-center",
                    "pointer-detection"
                },
                children: new Children
                {
                    Props.shadowSpriteAddress.IsEmpty
                        ? Div.Create(
                            className:  new ClassName
                            {
                                "absolute-fill",
                                "bg-wine"
                            },
                            style: new Style { opacity = Props.shadowOpacity })
                        : Image.Create(
                            attributes: new ClassName
                            {
                                "absolute-fill",
                                "tint-wine"
                            },
                            style: new Style { opacity = Props.shadowOpacity },
                            spriteAddress: Props.shadowSpriteAddress),
                    ComplexContainer.Create(
                        className: new ClassName
                        {
                            "text-azure",
                            Props.overlay.padding.HasValue
                                ? $"p-{Props.overlay.padding.Value.v}"
                                : "p-4"
                        },
                        context: UIContext.HUD,
                        borderDetails: Props.overlay.borderDetails ?? RTLDetails.Balanced(),
                        content: Props.overlay.content)
                });

            private void OnKeyDown(KeyDownEvent evt)
            {
                if (evt.keyCode != KeyCode.Escape || !Props.overlay.canBeDismissed) return;
                
                GetFirstAncestorOfType<OverlayContext>().RemoveOverlay(Props.overlayKey);
            }
        }
        
        [RishValueType]
        public struct OverlayHolderProps
        {
            public ulong overlayKey;
            public Overlay overlay;
            public float shadowOpacity;
            public RishString shadowSpriteAddress;
        }
    }
}