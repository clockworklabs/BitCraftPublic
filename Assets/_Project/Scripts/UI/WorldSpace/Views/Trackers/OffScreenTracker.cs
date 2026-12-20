using RishUI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Tracker
    {
        public partial class OffScreenTracker : RishElement<OffScreenTrackerProps, OffScreenTrackerState>, IMountingListener
        {
            private WorldSpaceContext Viewport { get; set; }
            private WorldSpaceContext.Holder Holder { get; set; }

            public OffScreenTracker()
            {
                RegisterCallback<GeometryChangedEvent>(OnGeometry);
            }

            void IMountingListener.ElementDidMount()
            {
                Viewport = GetFirstAncestorOfType<WorldSpaceContext>();
                Holder = GetFirstAncestorOfType<WorldSpaceContext.Holder>();

                Holder?.RegisterCallback<GeometryChangedEvent>(OnGeometry);
                Viewport?.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            }

            void IMountingListener.ElementWillUnmount()
            {
                Holder?.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
                Viewport?.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            }

            protected override Element Render()
            {
                var icon = Props.questTracking
                    ? BasicIcons.Scroll
                    : Props.icon.IsEmpty
                        ? BasicIcons.Placeholder
                        : Props.icon.value;
                return Roots.Div.Create(
                    children: new Children
                    {
                        Props.showArrow && State.rotation is float rotation
                            ? Roots.Image.Create(
                                className: new ClassName
                                {
                                    "tracker-direction-arrow",
                                    "position-absolute",
                                    "top-50",
                                    "left-50",
                                    "translate-middle",
                                    "pointer-none",
                                    Props.questTracking ? "tint-mud" : "tint-indigo"
                                },
                                style: new Style { rotate = rotation },
                                spriteAddress: "UI/map-marker-tracking-arrow-container-stroke-outer",
                                children: Roots.Image.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "tint-white"
                                    },
                                    spriteAddress: "UI/map-marker-tracking-arrow-container-stroke-inner",
                                    children: Roots.Image.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            Props.questTracking ? "tint-yellow" : "tint-azure"
                                        },
                                        spriteAddress: "UI/map-marker-tracking-arrow-fill")))
                            : Element.Null,
                        Props.questTracking
                            ? Roots.Div.Create(
                                className: new ClassName
                                {
                                    "circular-tracker-quest",
                                    "position-absolute"
                                },
                                children: new Children
                                {
                                    Icon.Create(
                                        className: "text-yellow",
                                        size: 5,
                                        symbol: SimplifiedIcons.Pattern5,
                                        showOutline: true,
                                        outlineClassName: "text-mud")
                                })
                            : Element.Null,
                        CircularTracker.Content.Create(
                            icon: icon,
                            normalColor: Props.questTracking ? "yellow" : "azure",
                            pressedColor: Props.questTracking ? "mud" : "indigo")
                    });
            }

            private void OnGeometry(GeometryChangedEvent evt)
            {
                if (Viewport == null) return;

                var markerPosition = Viewport.WorldToLocal(LocalToWorld(ContentRect.center));
                var direction = markerPosition - Viewport.ContentRect.center;
                // The sprite points down, which is positive Y in the viewport.
                SetRotation(Vector2.SignedAngle(Vector2.up, direction));
            }
        }

        [RishValueType]
        public struct OffScreenTrackerProps
        {
            public RishString icon;
            public bool questTracking;
            public bool showArrow;
        }

        [RishValueType]
        public struct OffScreenTrackerState
        {
            public float? rotation;
        }
    }
}