using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Tracker
    {
        public partial class Menu : RishElement<MenuProps, MenuState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                TrackingState.OnTracking.Add(Sappy.OnTrackingUpdate);
            }

            void IMountingListener.ElementWillUnmount()
            {
                TrackingState.OnTracking.Remove(Sappy.OnTrackingUpdate);
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.hexTile.HasValue)
                {
                    SetOffsetCoordinates(Props.hexTile.Value.ToOffsetCoordinates() / 3);
                }
                OnTrackingUpdate(TrackingState.EntityId);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "text-center",
                    "tracker-menu-content"
                },
                gap: 3,
                children: new Children
                {
                    Div.Create(
                        className: "align-self-center",
                        children: new Children
                        {
                            Props.hexTile.HasValue
                                ? H6.Create(text: $"{{0}}N {{1}}E|~{State.offsetCoordinates.Z}|~{State.offsetCoordinates.X}")
                                : Element.Null,
                            SmallButton.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "ml-1",
                                    "top-50",
                                    "translate-y",
                                    "left-100"
                                },
                                action: Sappy.CopyCoordinatesHyperlink,
                                icon: BasicIcons.Link,
                                type: SmallButton.Type.Secondary)
                        }),
                    Props.extraSubtitle.IsEmpty ? Element.Null : H5.Create(text: Props.extraSubtitle),
                    Props.title.IsEmpty ? Element.Null : H4.Create(text: Props.title),
                    Props.subtitle.IsEmpty ? Element.Null : P.Create(
                        className: "text-wrap",
                        text: Props.subtitle),
                    Props.content.IsValid
                        ? new Children
                        {
                            RTL.Create(
                                className: new ClassName
                                {
                                    "themed",
                                    "tint-wine--2"
                                },
                                size: RTL.Size.S400),
                            Props.content
                        }
                        : Element.Null,
                    Props.actions.Count > 0 || (Props.entityId > 0 && !Props.customTracking)
                        ? VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                Props.entityId > 0 && !Props.customTracking
                                    ? SmallButton.Create(action: Sappy.ToggleTracking, label: State.tracking ? "Stop Tracking" : "Track")
                                    : Element.Null,
                                Props.actions
                            })
                        : Element.Null
                });

            [SapTarget]
            private void ToggleTracking() => TrackingState.Toggle(Props.entityId);

            [SapTarget]
            private void CopyCoordinatesHyperlink() => Hyperlinks.CopyCoordHyperlink(State.offsetCoordinates.X, State.offsetCoordinates.Z);

            [SapTarget]
            private void OnTrackingUpdate(ulong entityId) => SetTracking(Props.entityId == entityId);
        }

        [RishValueType]
        public struct MenuProps
        {
            public ulong entityId;
            public SmallHexTile? hexTile;

            public bool customTracking;

            public RishString title;
            public RishString subtitle;
            public RishString extraSubtitle;

            public Element content;

            public Children actions;
        }

        [RishValueType]
        public struct MenuState
        {
            public bool tracking;
            public OffsetCoordinates offsetCoordinates;
        }
    }
}