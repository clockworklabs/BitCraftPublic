using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        private partial class WindArrow : RishElement<WindArrowProps, WindArrowState>, IMountingListener
        {
            private CountdownId Countdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                Player.Local.PlayerMoved.Add(Sappy.OnPlayerMovement);
                MinimapRotation.OnRotate.Add(Sappy.SetMinimapRotation);

                UpdateWindDirection();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMovement);
                MinimapRotation.OnRotate.Remove(Sappy.SetMinimapRotation);

                Countdown.Stop();
            }

            protected override Element Render() => SimpleTooltip.Create(
                text: "Wind Direction",
                anchor: TooltipAnchor.RightMiddle,
                content: Div.Create(
                    className: new ClassName
                    {
                        "minimap-complication",
                        "rounded-circle",
                        "border-h1",
                        "border-white--30",
                        "bg-wine--30",
                        "justify-content-center",
                        "align-items-center",
                        "pointer-detection"
                    },
                    style: Props.hidden
                        ? new Style { visibility = Visibility.Hidden }
                        : default,
                    children: Icon.Create(
                        className: "text-white",
                        style: new Style
                        {
                            rotate = Angle.Degrees(State.minimapRotation - State.windDirection)
                        },
                        size: 4,
                        symbol: BasicIcons.WindArrow)));

            [SapTarget]
            private void OnPlayerMovement()
            {
                SetPlayerLocation(Player.Local.LocalFloatCoordinates);
            }

            [SapTarget]
            private void SetMinimapRotation(float value) => RishSetMinimapRotation(-value);

            [SapTarget]
            private void UpdateWindDirection()
            {
                SetWindDirection(WindSystem.Sample(State.playerLocation) * Mathf.Rad2Deg - 90);
                Countdown.Stop();
                Countdown = DoMotion.Countdown(0.25f, Sappy.UpdateWindDirection);
            }
        }

        [RishValueType]
        public struct WindArrowProps
        {
            public bool hidden;
        }

        [RishValueType]
        public struct WindArrowState
        {
            public float minimapRotation;
            public FloatHexTile playerLocation;
            public float windDirection;

            [Default]
            private static WindArrowState Default => new()
            {
                // minimapRotation = -MiniMapCameraController.Instance.Rotation,
                playerLocation = Player.Local.LocalFloatCoordinates
            };
        }
    }
}