using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Tracker
    {
        public partial class OffScreenTracker : RishElement<OffScreenTrackerProps, OffScreenTrackerState>, IMountingListener
        {
            private App.Root App { get; set; }
            private WorldSpaceContext.Holder Holder { get; set; }

            public OffScreenTracker()
            {
                RegisterCallback<GeometryChangedEvent>(OnGeometry);
            }

            void IMountingListener.ElementDidMount()
            {
                App = GetFirstAncestorOfType<App.Root>();
                Holder = GetFirstAncestorOfType<WorldSpaceContext.Holder>();

                Holder?.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            }
            void IMountingListener.ElementWillUnmount()
            {
                Holder?.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            }

            protected override Element Render()
            {
                const string normalColor = "yellow";
                const string hoveredColor = "mustard";
                const string pressedColor = "mud";

                var icon = Props.icon.IsEmpty ? BasicIcons.Placeholder : Props.icon.value;

                var tracker = CircularTracker.Content.Create(
                    state: MapTrackerState.Normal,
                    icon: icon,
                    normalColor: normalColor,
                    hoveredColor: hoveredColor,
                    pressedColor: pressedColor);

                if (Props.interactable)
                {
                    tracker = AbstractButton.Create(
                        action: Action,
                        normal: Div.Create(
                            className: "pointer-detection",
                            children: tracker),
                        hovered: Div.Create(
                            className: "pointer-detection",
                            children: CircularTracker.Content.Create(
                                state: MapTrackerState.Hovered,
                                icon: icon,
                                normalColor: normalColor,
                                hoveredColor: hoveredColor,
                                pressedColor: pressedColor)),
                        pressed: Div.Create(
                            className: "pointer-detection",
                            children: CircularTracker.Content.Create(
                                state: MapTrackerState.Pressed,
                                icon: icon,
                                normalColor: normalColor,
                                hoveredColor: hoveredColor,
                                pressedColor: pressedColor)));
                }

                return Div.Create(
                    children: new Children
                    {
                        State.rotation.HasValue
                            ? Image.Create(
                                className: new ClassName
                                {
                                    "off-screen-tracker-arrow",
                                    "position-absolute",
                                    "translate-y",
                                    "tint-mud"
                                },
                                style: new Style
                                {
                                    rotate = State.rotation.Value
                                },
                                spriteAddress: "UI/map-marker-tracking-arrow-container-stroke-outer",
                                children: Image.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "tint-white"
                                    },
                                    spriteAddress: "UI/map-marker-tracking-arrow-container-stroke-inner",
                                    children: Image.Create(
                                        className: new ClassName
                                        {
                                            "absolute-fill",
                                            "tint-yellow"
                                        },
                                        spriteAddress: "UI/map-marker-tracking-arrow-fill")))
                            : Element.Null,
                        tracker
                    });
            }

            private void Action() => CameraController.Instance.GoToMap(Props.hexTile, Props.offset);

            private void OnGeometry(GeometryChangedEvent evt) => SetupRotation();

            private void SetupRotation()
            {
                var worldPosition = LocalToWorld(ContentRect.center);
                var toCenter = worldPosition - App.WorldLayout.center;
                var angle = Vector2.SignedAngle(Vector2.up, toCenter);

                SetRotation(angle);
            }
        }

        [RishValueType]
        public struct OffScreenTrackerProps
        {
            public RishString icon;
            public bool interactable;
            public SmallHexTile hexTile;
            public Vector3 offset;
        }

        [RishValueType]
        public struct OffScreenTrackerState
        {
            public float? rotation;
        }
    }
}