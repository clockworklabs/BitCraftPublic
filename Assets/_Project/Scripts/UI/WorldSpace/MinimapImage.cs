using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.Events;
using Roots;
using Roots.Utils;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Minimap
    {
        public partial class MinimapImage : RishElement<NoProps, MinimapImageState>, IMountingListener
        {
            private static SapStem<MinimapImage> OnInstanceStem { get; } = new();
            public static SapTargets<MinimapImage> OnInstance => OnInstanceStem.Targets;

            private static MinimapImage _instance;
            public static MinimapImage Instance
            {
                get => _instance;
                private set
                {
                    if (_instance == value) return;
                    _instance = value;
                    OnInstanceStem.Send(value);
                }
            }

            private VisualElement _parent;
            private VisualElement Parent
            {
                get => _parent;
                set
                {
                    if (_parent == value) return;

                    _parent?.UnregisterCallback<VisualChangeEvent>(OnParentVisualChange);

                    _parent = value;

                    if (value != null)
                    {
                        value.RegisterCallback<VisualChangeEvent>(OnParentVisualChange);
                        OnParentVisualChange(null);
                    }
                }
            }

            void IMountingListener.ElementDidMount()
            {
                Parent = GetFirstAncestorOfType<VisualElement>();

                Player.Local.PlayerMoved.Add(Sappy.UpdatePlayerPosition);
                FloatingOriginManager.OriginShifted += Sappy.OnOriginOffset;
                MinimapRadius.OnValueChanged.Add(Sappy.SetMinimapRadius);

                UpdatePlayerPosition();
                OnOriginOffset(FloatingOriginManager.Offset.Data);

                Instance ??= this;
            }

            void IMountingListener.ElementWillUnmount()
            {
                if (Instance == this)
                {
                    Instance = null;
                }

                Player.Local.PlayerMoved.Remove(Sappy.UpdatePlayerPosition);
                FloatingOriginManager.OriginShifted -= Sappy.OnOriginOffset;
                MinimapRadius.OnValueChanged.Remove(Sappy.SetMinimapRadius);

                Parent = null;
            }

            private static float _worldSize;
            public static float WorldSize
            {
                get
                {
                    if (_worldSize <= 0)
                    {
                        var worldChunkWidth = TerrainChunkState.MaxNumChunkWidth;
                        _worldSize = 2f * HexMetrics.TerrainInnerRadius * worldChunkWidth * TerrainChunkState.Width;
                    }

                    return _worldSize;
                }
            }

            protected override Element Render()
            {
                var size = (WorldSize / (State.minimapRadius * 2)) * State.parentSize;
                var hParentSize = State.parentSize * 0.5f;
                var realPosition = State.originOffset - State.playerPosition;
                var relativePosition = realPosition / WorldSize;
                var position = relativePosition * size;

                return Div.Create(
                    className: "position-absolute",
                    style: new Style
                    {
                        width = size,
                        minWidth = size,
                        maxWidth = size,
                        height = size,
                        minHeight = size,
                        maxHeight = size,
                        left = position.x + hParentSize,
                        bottom = position.y + hParentSize,
                    },
                    children: MinimapTexture.Create(parentSize: size, offset: -State.originOffset));
            }

            [SapTarget]
            private void UpdatePlayerPosition() => SetPlayerPosition(Player.Local.transform.position.sXZ());

            [SapTarget(typeof(OriginShiftedHandler))]
            private void OnOriginOffset(Vector3 delta) => SetOriginOffset(State.originOffset + delta.sXZ());

            [SapTarget]
            private void SetMinimapRadius(float value) => RishSetMinimapRadius(value);

            private void OnParentVisualChange(VisualChangeEvent evt)
            {
                var parentSize = Parent.contentRect.size;
                SetParentSize(Mathf.Max(parentSize.x, parentSize.y));
            }

            public FloatHexTile GetHexTileAt(Vector2 screenPosition)
            {
                var localPosition = WorldToLocal(screenPosition) / ContentRect.size;
                localPosition.y = 1 - localPosition.y;
                var worldPosition = localPosition * WorldSize;
                var offset = new Vector2(FloatingOriginManager.Offset.Data.x, FloatingOriginManager.Offset.Data.z);
                return FloatHexTile.FromPosition(worldPosition + offset, Dimensions.OVERWORLD);
            }
        }

        [RishValueType]
        public struct MinimapImageState
        {
            public float parentSize;
            public Vector2 playerPosition;
            public Vector2 originOffset;
            public float minimapRadius;

            [Default]
            private static MinimapImageState Default => new()
            {
                minimapRadius = MinimapRadius.Value
            };
        }
    }
}