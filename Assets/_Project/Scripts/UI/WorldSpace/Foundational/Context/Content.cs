using Motion;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WorldSpaceContext
    {
        public partial class Content : RishElement<NoProps, HolderContentState>, IMountingListener
        {
            private Holder Holder { get; set; }

            void IMountingListener.ElementDidMount()
            {
                Holder = GetFirstAncestorOfType<Holder>();
                Holder?.SetContent(this);
            }

            void IMountingListener.ElementWillUnmount()
            {
                Holder?.SetContent(null);
            }

            protected override Element Render()
            {
                var elementProps = State.elementProps;
                if (!elementProps.IsValid || (!elementProps.showInMap && (State.showingMap || State.transitioning)) || (elementProps is { id: > 0, secondary: true } && State.reservationsCount > 1)) return Element.Null;

                var anchoredElement = State.isOffScreen ? elementProps.offScreen : elementProps.inScreen;

                if (!anchoredElement.IsValid) return Element.Null;

                var zeroScale = new Vector3(0, 0, 1);
                var transition = new Transition
                {
                    opacity = new Tween
                    {
                        duration = 0.15f,
                        ease = Ease.Quad
                    }
                };

                var content = elementProps.noAnimation
                    ? anchoredElement.element
                    : MotionDiv.Create(
                        initial: new Initial { opacity = 0, scale = zeroScale },
                        animate: new Target { opacity = 1, scale = Vector3.one, transition = transition },
                        exit: new Target { opacity = 0, scale = zeroScale, transition = transition },
                        children: anchoredElement.element);

                return Div.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        anchoredElement.anchor switch
                        {
                            Anchor.Centered => "translate-middle",
                            Anchor.Bottom => new ClassName { "translate-x", "bottom-0" },
                            Anchor.Top => new ClassName { "translate-x", "top-0" }
                        }
                    },
                    children: content);
            }

            internal void SetIsOffScreen(bool v) => RishSetIsOffScreen(v);
            internal void SetElementProps(WorldSpaceElementProps v) => RishSetElementProps(v);
            internal void SetReservationsCount(int v) => RishSetReservationsCount(v);
            internal void SetShowingMap(bool v) => RishSetShowingMap(v);
            internal void SetTransitioning(bool v) => RishSetTransitioning(v);
        }

        [RishValueType]
        public struct HolderContentState
        {
            public bool isOffScreen;
            public WorldSpaceElementProps elementProps;
            public int reservationsCount;
            public bool showingMap;
            public bool transitioning;
        }
    }
}