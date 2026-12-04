using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;
using UnityEngine;
using Global = BitCraft.Global;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WatchtowerTrackers
    {
        public partial class ChunkCoverage : RishElement<WatchtowerChunkCoverageProps, WatchtowerChunkCoverageState>, IMountingListener, IPropsListener<WatchtowerChunkCoverageProps>
        {
            private const uint ChunkOverlayLayer = 3;
            private const float FallbackChunkPixelSize = 24f;
            private const float ChunkPixelWidthMultiplier = 1f;
            private const float ChunkPixelHeightMultiplier = 1f;

            private struct ChunkOverlaySlot
            {
                public bool enabled;
                public ulong chunkIndex;
                public SmallHexTile hexTile;
            }

            private List<ChunkOverlaySlot> OverlaySlots { get; } = new();
            private MainContext MainContext { get; set; }
            private WorldSpaceContext WorldSpaceContext { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireChunkState.OnInsert += Sappy.EmpireChunkState_OnInsert;
                SpacetimeService.global.Db.EmpireChunkState.OnUpdate += Sappy.EmpireChunkState_OnUpdate;
                SpacetimeService.global.Db.EmpireChunkState.OnDelete += Sappy.EmpireChunkState_OnDelete;

                MainContext = GetFirstAncestorOfType<MainContext>();
                WorldSpaceContext = GetFirstAncestorOfType<WorldSpaceContext>();

                var cameraController = CameraController.Instance;
                if (cameraController != null)
                {
                    cameraController.OnShowMapChanged += Sappy.OnShowMapChanged;
                    cameraController.OnZoomed += Sappy.OnCameraZoomed;
                    OnShowMapChanged(cameraController.ShowingMap, cameraController.Transitioning);
                }
                else
                {
                    SetShowingMap(false);
                }

                SetupChunkPixelSize();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireChunkState.OnInsert -= Sappy.EmpireChunkState_OnInsert;
                SpacetimeService.global.Db.EmpireChunkState.OnUpdate -= Sappy.EmpireChunkState_OnUpdate;
                SpacetimeService.global.Db.EmpireChunkState.OnDelete -= Sappy.EmpireChunkState_OnDelete;

                var cameraController = CameraController.Instance;
                if (cameraController != null)
                {
                    cameraController.OnShowMapChanged -= Sappy.OnShowMapChanged;
                    cameraController.OnZoomed -= Sappy.OnCameraZoomed;
                }

                DisableAllSlots();

                MainContext = null;
                WorldSpaceContext = null;
            }

            void IPropsListener<WatchtowerChunkCoverageProps>.PropsDidChange(WatchtowerChunkCoverageProps? prev)
            {
                var watchtowerEntityId = Props.watchtowerEntityId;
                if (prev.HasValue && prev.Value.watchtowerEntityId == watchtowerEntityId) return;

                SetWatchtowerEntityId(watchtowerEntityId);
                ReloadCoverage();
            }
            void IPropsListener<WatchtowerChunkCoverageProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (!State.showingMap || State.watchtowerEntityId == 0) return Element.Null;

                var chunkPixelWidth = State.chunkPixelWidth;
                var chunkPixelHeight = State.chunkPixelHeight;
                var fillColor = new Color(Props.primaryColor.r, Props.primaryColor.g, Props.primaryColor.b, 0.25f);
                var borderColor = new Color(Props.secondaryColor.r, Props.secondaryColor.g, Props.secondaryColor.b, 0.75f);

                var children = new Children();
                var hasChildren = false;
                for (int i = 0; i < OverlaySlots.Count; i++)
                {
                    var slot = OverlaySlots[i];
                    if (!slot.enabled) continue;

                    hasChildren = true;
                    children.Add(WorldSpaceElement.Create(
                        key: slot.chunkIndex,
                        layer: ChunkOverlayLayer,
                        noAnimation: true,
                        showInMap: true,
                        hexTile: slot.hexTile,
                        inScreen: new AnchoredElement
                        {
                            anchor = Anchor.Centered,
                            element = Div.Create(
                                className: "watchtower-chunk-coverage",
                                style: new Style
                                {
                                    width = chunkPixelWidth,
                                    minWidth = chunkPixelWidth,
                                    maxWidth = chunkPixelWidth,
                                    height = chunkPixelHeight,
                                    minHeight = chunkPixelHeight,
                                    maxHeight = chunkPixelHeight,
                                    backgroundColor = fillColor,
                                    borderTopColor = borderColor,
                                    borderWidth = 1f,
                                    borderRightColor = borderColor,
                                    borderBottomColor = borderColor,
                                    borderLeftColor = borderColor
                                })
                        }));
                }

                return hasChildren
                    ? Div.Create(className: "absolute-fill", children: children)
                    : Element.Null;
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireChunkState>.RowEventHandler))]
            private void EmpireChunkState_OnInsert(Global.EventContext context, Global.EmpireChunkState row)
            {
                if (row.WatchtowerEntityId != State.watchtowerEntityId) return;

                ReloadCoverage();
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireChunkState>.RowEventHandler))]
            private void EmpireChunkState_OnDelete(Global.EventContext context, Global.EmpireChunkState row)
            {
                if (row.WatchtowerEntityId != State.watchtowerEntityId) return;

                ReloadCoverage();
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireChunkState>.UpdateEventHandler))]
            private void EmpireChunkState_OnUpdate(Global.EventContext context, Global.EmpireChunkState oldRow, Global.EmpireChunkState newRow)
            {
                if (oldRow.WatchtowerEntityId != State.watchtowerEntityId && newRow.WatchtowerEntityId != State.watchtowerEntityId) return;

                ReloadCoverage();
            }

            [SapTarget]
            private void OnShowMapChanged(bool showingMap, bool transitioning)
            {
                SetShowingMap(showingMap && !transitioning);
                if (showingMap && !transitioning)
                {
                    SetupChunkPixelSize();
                }
            }

            [SapTarget]
            private void OnCameraZoomed() => SetupChunkPixelSize();

            private void ReloadCoverage()
            {
                if (State.watchtowerEntityId == 0)
                {
                    DisableAllSlots();
                    Dirty();
                    return;
                }

                int slotIndex = 0;
                foreach (var chunk in SpacetimeService.global.Db.EmpireChunkState.WatchtowerEntityId.Filter(State.watchtowerEntityId))
                {
                    var chunkCoordinates = TerrainChunkState.ChunkCoordinatesFromChunkIndex(chunk.ChunkIndex);
                    if (chunkCoordinates.Dimension != Dimensions.CurrentDimensionId) continue;

                    EnsurePoolSize(slotIndex + 1);
                    //Calculate top-left-most large tile
                    var coord = new LargeHexTile(new OffsetCoordinates(chunkCoordinates.X * TerrainChunkState.Width, (chunkCoordinates.Z + 1) * TerrainChunkState.Height, chunkCoordinates.Dimension));
                    OverlaySlots[slotIndex] = new ChunkOverlaySlot
                    {
                        enabled = true,
                        chunkIndex = chunk.ChunkIndex,
                        hexTile = coord.CenterTile
                    };

                    slotIndex++;
                }

                for (int i = slotIndex; i < OverlaySlots.Count; i++)
                {
                    OverlaySlots[i] = default;
                }

                SetupChunkPixelSize();
                Dirty();
            }

            private void DisableAllSlots()
            {
                for (int i = 0; i < OverlaySlots.Count; i++)
                {
                    OverlaySlots[i] = default;
                }
            }

            private void EnsurePoolSize(int targetSize)
            {
                while (OverlaySlots.Count < targetSize)
                {
                    OverlaySlots.Add(default);
                }
            }

            private void SetupChunkPixelSize()
            {
                var referenceChunk = GetReferenceChunkCoordinates();
                var center = referenceChunk.CenterLargeTile().CenterTile.ToCenterPosition();
                var xChunk = new ChunkCoordinates((short)(referenceChunk.X + 1), referenceChunk.Z, referenceChunk.Dimension).CenterLargeTile().CenterTile.ToCenterPosition();
                var zChunk = new ChunkCoordinates(referenceChunk.X, (short)(referenceChunk.Z + 1), referenceChunk.Dimension).CenterLargeTile().CenterTile.ToCenterPosition();

                var centerScreen = WorldToScreenPoint(center);
                var xScreen = WorldToScreenPoint(xChunk);
                var zScreen = WorldToScreenPoint(zChunk);
                if (!centerScreen.HasValue || !xScreen.HasValue || !zScreen.HasValue)
                {
                    SetChunkPixelWidth(FallbackChunkPixelSize);
                    SetChunkPixelHeight(FallbackChunkPixelSize);
                    return;
                }

                var pixelWidth = Vector2.Distance(centerScreen.Value, xScreen.Value);
                var pixelHeight = Vector2.Distance(centerScreen.Value, zScreen.Value);
                if (float.IsNaN(pixelWidth) || float.IsInfinity(pixelWidth) || pixelWidth <= 0f)
                {
                    pixelWidth = FallbackChunkPixelSize;
                }
                if (float.IsNaN(pixelHeight) || float.IsInfinity(pixelHeight) || pixelHeight <= 0f)
                {
                    pixelHeight = FallbackChunkPixelSize;
                }

                pixelWidth *= ChunkPixelWidthMultiplier;
                pixelHeight *= ChunkPixelHeightMultiplier;
                SetChunkPixelWidth(Mathf.Max(1f, pixelWidth));
                SetChunkPixelHeight(Mathf.Max(1f, pixelHeight));
            }

            private ChunkCoordinates GetReferenceChunkCoordinates()
            {
                for (int i = 0; i < OverlaySlots.Count; i++)
                {
                    if (OverlaySlots[i].enabled)
                    {
                        return ChunkCoordinates.FromChunkIndex(OverlaySlots[i].chunkIndex);
                    }
                }

                return new ChunkCoordinates(0, 0, Dimensions.CurrentDimensionId);
            }

            private Vector2? WorldToScreenPoint(Vector3 worldPosition)
            {
                if (MainContext is IWorldSpaceCameraDataProvider dataProvider && WorldSpaceContext != null)
                {
                    var viewportSize = WorldSpaceContext.ContentRect.size;
                    if (viewportSize.x > 0f && viewportSize.y > 0f)
                    {
                        var cameraData = dataProvider.GetCurrentData();
                        var clipPosition = cameraData.matrixVP * new Vector4(worldPosition.x, worldPosition.y, worldPosition.z, 1f);
                        if (!Mathf.Approximately(clipPosition.w, 0f))
                        {
                            var viewportPosition = new Vector2(clipPosition.x, clipPosition.y) / clipPosition.w * 0.5f + new Vector2(0.5f, 0.5f);
                            return new Vector2(viewportPosition.x * viewportSize.x, viewportPosition.y * viewportSize.y);
                        }
                    }
                }

                var camera = Camera.main;
                if (camera == null) return null;
                var screen = camera.WorldToScreenPoint(worldPosition);
                return new Vector2(screen.x, screen.y);
            }
        }

        [RishValueType]
        public struct WatchtowerChunkCoverageProps
        {
            public ulong watchtowerEntityId;
            public Color primaryColor;
            public Color secondaryColor;
        }

        [RishValueType]
        public struct WatchtowerChunkCoverageState
        {
            public ulong watchtowerEntityId;
            public bool showingMap;
            public float chunkPixelWidth;
            public float chunkPixelHeight;

            [Default]
            private static WatchtowerChunkCoverageState Default => new()
            {
                chunkPixelWidth = 24f,
                chunkPixelHeight = 24f
            };
        }
    }
}