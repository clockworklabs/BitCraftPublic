using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlayerTrackers
    {
        public partial class LocalPlayerMiniContent : RishElement<LocalPlayerMiniContentProps, LocalPlayerMiniContentState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                CameraController.Instance.OnRotated += OnCameraRotation;
            }
            void IMountingListener.ElementWillUnmount()
            {
                CameraController.Instance.OnRotated -= OnCameraRotation;
            }

            protected override Element Render() => Div.Create(
                children: new Children
                {
                    Props.mapRotation.HasValue
                        ? Image.Create(
                            className: new ClassName
                            {
                                "local-player-mini-fov",
                                "position-absolute",
                                "bottom-100",
                                "translate-x"
                            },
                            style: new Style
                            {
                                rotate = Mathf.Approximately(Props.mapRotation.Value, 0) ? State.cameraRotation - 180 : 0
                            },
                            spriteAddress: "UI/map-marker-mini-player-fov")
                        : Element.Null,
                    Image.Create(
                        className: new ClassName
                        {
                            "local-player-mini",
                            "position-absolute",
                            "tint-indigo"
                        },
                        style: new Style
                        {
                            rotate = -(Props.mapRotation ?? 0) - Props.playerRotation
                        },
                        spriteAddress: "UI/map-marker-mini-player-container-stroke-outer",
                        children: Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "tint-white"
                            },
                            spriteAddress: "UI/map-marker-mini-player-container-stroke-inner",
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "tint-azure"
                                },
                                spriteAddress: "UI/map-marker-mini-player-container-fill")))
                });

            private void OnCameraRotation() => SetCameraRotation(CameraController.Instance.WorldCameraAngle);
        }

        [RishValueType]
        public struct LocalPlayerMiniContentProps
        {
            public float? mapRotation;
            public float playerRotation;
        }

        [RishValueType]
        public struct LocalPlayerMiniContentState
        {
            public float cameraRotation;

            [Default]
            private static LocalPlayerMiniContentState Default =>
                new() { cameraRotation = CameraController.Instance.WorldCameraAngle };
        }
    }
}