using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using Roots;
using Roots.Utils;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        public partial class MinimapMove : RishElement<NoProps, MinimapMoveState>, IMountingListener
        {
            private Minimap.MinimapImage MinimapImage { get; set; }

            public MinimapMove()
            {
                RegisterCallback<WheelEvent>(OnWheel);
            }

            void IMountingListener.ElementDidMount()
            {
                if (UserPrefs.ClickToMoveOnMinimap)
                {
                    RegisterPointerDownCallback();
                }
                UserPrefs.ClickToMoveOnMinimap.ValueChanged += ClickToMoveOnMinimap_OnValueChanged;

                Minimap.MinimapImage.OnInstance.Add(Sappy.SetMinimapImage);
                SetMinimapImage(Minimap.MinimapImage.Instance);
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.ClickToMoveOnMinimap.ValueChanged -= ClickToMoveOnMinimap_OnValueChanged;
                UnregisterPointerDownCallback();
                Minimap.MinimapImage.OnInstance.Remove(Sappy.SetMinimapImage);
            }

            protected override Element Render() => State.listening
                ? Div.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "m-5",
                        "pointer-detection"
                    })
                : Element.Null;

            private void ClickToMoveOnMinimap_OnValueChanged(bool newValue)
            {
                if (newValue)
                {
                    RegisterPointerDownCallback();
                    return;
                }

                UnregisterPointerDownCallback();
            }

            private void RegisterPointerDownCallback()
            {
                if (State.listening) return;

                RegisterCallback<PointerDownEvent>(OnPointerDown);
                SetListening(true);
            }

            private void UnregisterPointerDownCallback()
            {
                if (!State.listening) return;

                UnregisterCallback<PointerDownEvent>(OnPointerDown);
                SetListening(false);
            }

            private void OnWheel(WheelEvent evt)
            {
                if (!IsPointerWithinCircle(evt.localMousePosition)) return;

                var delta = evt.delta.y;

                if (Mathf.Approximately(delta, 0)) return;

                if (delta > 0)
                {
                    MinimapRadius.ZoomOut();
                }
                else
                {
                    MinimapRadius.ZoomIn();
                }
            }

            private void OnPointerDown(PointerDownEvent evt)
            {
                if (MinimapImage == null || !IsPointerWithinCircle(evt.localPosition)) return;

                var targetFloatHexTile = MinimapImage.GetHexTileAt(evt.position);

                PlayerActionController.Shared.OnSelectImmediate(PlayerActionController.ActionType.Move, targetFloatHexTile);
            }

            private bool IsPointerWithinCircle(Vector2 pointerPosition)
            {
                var radius = ContentRect.size.x / 2f;
                var delta = pointerPosition - ContentRect.center;

                return delta.sqrMagnitude <= radius * radius;
            }

            [SapTarget]
            private void SetMinimapImage(Minimap.MinimapImage value) => MinimapImage = value;
        }

        [RishValueType]
        public struct MinimapMoveState
        {
            public bool listening;
        }
    }
}