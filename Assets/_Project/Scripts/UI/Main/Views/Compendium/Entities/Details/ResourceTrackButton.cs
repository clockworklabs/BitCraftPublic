using BitCraft.UI.Randy.WorldSpace;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ResourceTrackButton : RishElement<TrackButtonProps, TrackButtonState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                CompendiumTrackingState.OnChanged += OnTracking;
            }
            void IMountingListener.ElementWillUnmount()
            {
                CompendiumTrackingState.OnChanged -= OnTracking;
            }

            void IPropsListener.PropsDidChange()
            {
                SetIsTracking(CompendiumTrackingState.IsTracking(Spacetime.EntityType.Resource, Props.descriptionId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.isTracking
                ? SmallButton.Create(action: Clear, label: "Untrack", icon: BasicIcons.Track)
                : SmallButton.Create(action: Track, label: "Track", icon: BasicIcons.Track);

            private void Track() => CompendiumTrackingState.Track(Spacetime.EntityType.Resource, Props.descriptionId);

            private void Clear() => CompendiumTrackingState.Clear(Spacetime.EntityType.Resource, Props.descriptionId);
            private void OnTracking() => SetIsTracking(CompendiumTrackingState.IsTracking(Spacetime.EntityType.Resource, Props.descriptionId));
        }

        [RishValueType]
        public struct TrackButtonProps
        {
            public int descriptionId;
        }

        [RishValueType]
        public struct TrackButtonState
        {
            public bool isTracking;
        }
    }
}