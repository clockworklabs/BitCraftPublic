#if !BITCRAFT_PRODUCTION
using BitCraft.Cheats;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserModerationModal
    {
        private partial class TeleportSupport : RishElement<UserModerationModalState, TeleportSupportState>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 1,
                    children: new Children
                    {
                        HStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "align-items-center"
                                    },
                                    children: new Children
                                    {
                                        H6.Create(text: "N: "),
                                        NumericInput.Create(
                                            className: "flex-grow-1",
                                            value: State.coordinates.y,
                                            alignment: TextAnchor.MiddleLeft,
                                            onChange: SetYCoordinate)
                                    }),
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "align-items-center"
                                    },
                                    children: new Children
                                    {
                                        H6.Create(text: "E: "),
                                        NumericInput.Create(
                                            className: "flex-grow-1",
                                            value: State.coordinates.x,
                                            alignment: TextAnchor.MiddleLeft,
                                            onChange: SetXCoordinate)
                                    })
                            }),
                        SmallButton.Create(
                            label: "Teleport",
                            disabled: Props.invalid || State.coordinates.x == 0 || State.coordinates.y == 0,
                            irreversible: true,
                            action: Teleport)
                    });
            }

            private void Teleport() => CheatCommands.Warp(Props.userEntityId, State.coordinates.x, State.coordinates.y);

            private void SetXCoordinate(int v)
            {
                var coordinates = State.coordinates;
                coordinates.x = v;
                SetCoordinates(coordinates);
            }

            private void SetYCoordinate(int v)
            {
                var coordinates = State.coordinates;
                coordinates.y = v;
                SetCoordinates(coordinates);
            }
        }

        [RishValueType]
        public struct TeleportSupportState
        {
            public Vector2Int coordinates;
        }
    }
}
#endif