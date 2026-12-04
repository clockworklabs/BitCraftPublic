using Motion;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class QuickClimbHint : RishElement<NoProps, QuickClimbHintState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            UserPrefs.ShowQuickClimbHint.ValueChanged += ShowQuickClimbHint_OnValueChanged;

            ShowQuickClimbHint_OnValueChanged(UserPrefs.ShowQuickClimbHint);
        }

        void IMountingListener.ElementWillUnmount()
        {
            QuickClimbController.NearestCliffChanged -= QuickClimbController_OnNearestCliffChanged;
            UserPrefs.ShowQuickClimbHint.ValueChanged -= ShowQuickClimbHint_OnValueChanged;
        }

        protected override Element Render()
        {
            if (State.isHidden || !State.location.HasValue) return Element.Null;

            var text = State.isUp ? "Climb Up" : "Climb Down";

            return WorldSpaceElement.Create(
                hexTile: State.location.Value,
                offset: State.offset,
                noAnimation: true,
                inScreen: new AnchoredElement
                {
                    anchor = Anchor.Centered,
                    element = FadeDiv.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "translate-x",
                            "text-white"
                        },
                        visible: true,
                        fadeOnUnmount: true,
                        children: HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                InputActionUtils.CreateHotkeyUI(HotkeysActions.BasicControls.QuickClimb, 3),
                                H4.Create(text: text, enableRichText: true)
                            }))
                });
        }

        private void ShowQuickClimbHint_OnValueChanged(bool newValue)
        {
            if (newValue)
            {
                QuickClimbController.NearestCliffChanged += QuickClimbController_OnNearestCliffChanged;
            }
            else
            {
                QuickClimbController.NearestCliffChanged -= QuickClimbController_OnNearestCliffChanged;
            }

            SetIsHidden(!newValue);
        }

        private void QuickClimbController_OnNearestCliffChanged(LargeHexTile? location, int elevationDelta)
        {
            if (!location.HasValue)
            {
                SetLocation(null);
                return;
            }

            var direction = Player.Local.LargeHexTileCoordinates.DirectionOfImmediateNeighbor(location.Value);
            if (direction == null)
            {
                Debug.LogError("Direction is null, this should never happen.");
                return;
            }

            var smallHexTile = Player.Local.LargeHexTileCoordinates.CenterTile.Neighbor(direction.Value);
            var offset = HexMetrics.SmallHexTileMidpoints[(int)direction / 2];

            SetLocation(smallHexTile);
            SetOffset(offset);
            SetIsUp(elevationDelta > 0);
        }
    }

    [RishValueType]
    public struct QuickClimbHintState
    {
        public bool isHidden;
        public SmallHexTile? location;
        public Vector3 offset;
        public bool isUp;
    }
}