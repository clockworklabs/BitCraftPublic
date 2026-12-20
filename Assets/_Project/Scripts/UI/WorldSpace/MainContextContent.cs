using BitCraft.UI.Randy.WorldSpace.Views.WorldMap;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class MainContext
    {
        public partial class MainContextContent : RishElement<NoProps, MainContextContentState>, IMountingListener
        {
            private MainContext Parent { get; set; }

            void IMountingListener.ElementDidMount()
            {
                Parent = GetFirstAncestorOfType<MainContext>();
                if (Parent != null)
                {
                    Parent.OnCameraState.Add(Sappy.SetCameraState);
                    SetCameraState(Parent.CurrentCameraState);
                }
            }
            void IMountingListener.ElementWillUnmount()
            {
                Parent?.OnCameraState.Remove(Sappy.SetCameraState);
            }

            protected override Element Render() => Div.Create(
                className: "absolute-fill",
                children: new Children
                {
                    CallToActions.Create(),
                    Trackers.Create(showTrackers: true, isWorldMap: State.cameraState == CameraState.Map),
                    WorldLabels.Create(),
                    QuickClimbHint.Create(),
                    NameTags.Create(),
                    ChatBubbles.Create(),
                    State.cameraState == CameraState.World ? DamageDrops.Create() : Element.Null,
                    State.cameraState == CameraState.Map ? WorldMapLabels.Create() : Element.Null
                });

            [SapTarget]
            private void SetCameraState(CameraState v) => RishSetCameraState(v);
        }

        [RishValueType]
        public struct MainContextContentState
        {
            public CameraState cameraState;
        }
    }
}