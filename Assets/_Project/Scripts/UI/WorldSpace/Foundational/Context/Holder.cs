using System;
using BitCraft.Spacetime;
using lisandroct.Core.Utils;
using Motion;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WorldSpaceContext
    {
        public partial class Holder : RishElement<HolderProps, HolderState>, IMountingListener, IAllPropsListener<HolderProps>
        {
            [Flags]
            public enum ValidPlacements { None = 0, InScreen = 1, OffScreen = 2 }

            private WorldSpaceContext Context { get; set; }
            private SpringAnimationId<float> ElevationAnimation { get; set; }

            private LargeHexTile? _largeHexTile;
            private LargeHexTile? LargeHexTile
            {
                get => _largeHexTile;
                set
                {
                    var dirty = _largeHexTile.HasValue != value.HasValue || (value.HasValue && !RishUtils.MemCmp(_largeHexTile.Value, value.Value));
                    if (!dirty) return;

                    _largeHexTile = value;

                    if (value.HasValue)
                    {
                        var chunkCoordinates = ChunkCoordinates.FromLargeHexTile(value.Value);
                        var terrainChunkState = TerrainChunkState.Get(chunkCoordinates);
                        ChunkIndex = terrainChunkState?.ChunkIndex;
                        SetupElevation(terrainChunkState);
                    }
                    else
                    {
                        ChunkIndex = null;
                        SetupElevation(null);
                    }
                }
            }
            private ulong? ChunkIndex { get; set; }

            internal ulong RegisteredId => IsMounted && State.elementPropsSet ? State.elementProps.id : 0;

            private Content Content { get; set; }
            private VisualElement VisualElement { get; set; }

            void IMountingListener.ElementDidMount()
            {
                RegisterCallback<VisualChangeEvent>(Sappy.OnVisualChange.Callback, EventPhase.AtTargetOnly);
                Context = GetFirstAncestorOfType<WorldSpaceContext>();

                SetShowingMap(CameraController.Instance.ShowingMap);
            }
            void IMountingListener.ElementWillUnmount()
            {
                UnregisterCallback<VisualChangeEvent>(Sappy.OnVisualChange.Callback, EventPhase.AtTargetOnly);
                VisualElement = null;

                if (State.elementPropsSet)
                {
                    Context?.Free(State.elementProps.id);
                }

                ElevationAnimation.Stop();

                _largeHexTile = null;
                ChunkIndex = null;
            }

            void IAllPropsListener<HolderProps>.PropsDidChange(HolderProps? prev)
            {
                if (prev.HasValue && prev.Value.elementId == Props.elementId) return;
                Setup();
            }
            void IAllPropsListener<HolderProps>.PropsWillChange() { }

            protected override Element Render() => Context != null
                ? Div.Create(
                    className: "position-absolute",
                    style: new Style
                    {
                        left = State.initialScreenPosition.x,
                        bottom = State.initialScreenPosition.y,
                        scale = new Vector3(State.initialScale, State.initialScale, 1),
                        opacity = State.initialOpacity
                    },
                    children: Content.Create())
                : Element.Null;

            internal void OnTerrainChunkState(TerrainChunkState newValue)
            {
                if (newValue.ChunkIndex != ChunkIndex) return;
                SetupElevation(newValue);
            }

            internal void OnFloatingOriginShifted(Vector3 delta)
            {
                if (!State.hexTilePosition.HasValue) return;
                SetElementPosition(State.hexTilePosition.Value + delta, State.offsetPosition);
            }

            private void Setup()
            {
                if (Context?.RegisterHolder(Props.layerIndex, Props.elementId, this, out var props, out var viewportRect, out var viewportMargin, out var viewportSize, out var circularViewport, out var cameraForward, out var cameraPosition, out var trapezoid, out var matrixVP, out var showingMap, out var transitioning) ?? false)
                {
                    ElementDirty(props);
                    OnShowMapChanged(showingMap, transitioning);
                    if (ChunkIndex.HasValue)
                    {
                        SetupElevation(SpacetimeService.conn.Db.TerrainChunkState.ChunkIndex.Find(ChunkIndex.Value));
                    }
                    CameraDirty(viewportRect, viewportMargin, viewportSize, circularViewport, cameraForward, cameraPosition, trapezoid, matrixVP, true);
                }
                else
                {
                    ResetState();
                }
            }

            internal void ElementDirty(WorldSpaceElementProps props) => SetElementProps(props);

            internal void CameraDirty(Rect viewportRect, Vector2 viewportMargin, Vector2 viewportSize, bool circularViewport, Vector3? cameraForward, Vector3? cameraPosition, Trapezoid? trapezoid, Matrix4x4 matrixVP, bool worldDirty)
            {
                SetViewportRect(viewportRect);
                SetViewportMargin(viewportMargin);
                SetViewportSize(viewportSize);
                SetCircularViewport(circularViewport);
                SetCameraForward(cameraForward);
                SetCameraPosition(cameraPosition);
                SetTrapezoid(trapezoid);
                SetMatrixVP(matrixVP);

                UpdateScaleAndOpacity();

                if (worldDirty)
                {
                    UpdateScreenWorldPosition();
                }
                else
                {
                    UpdateScreenPosition();
                }
            }

            private void SetElementProps(WorldSpaceElementProps value)
            {
                RishSetElementProps(value);
                Content?.SetElementProps(value);

                var placements = ValidPlacements.None;
                if (value.inScreen.IsValid)
                {
                    placements |= ValidPlacements.InScreen;
                }
                if (value.offScreen.IsValid)
                {
                    placements |= ValidPlacements.OffScreen;
                }

                var dirtyPlacements = State.validPlacements != placements;
                if (dirtyPlacements)
                {
                    SetValidPlacements(placements);
                }

                var screenPositionUpdated = SetElementPosition(value.hexTile?.ToCenterPosition(), value.offset);

                if (dirtyPlacements && !screenPositionUpdated)
                {
                    UpdateScreenPosition();
                }

                bool mustReserve;
                if (State.elementPropsSet)
                {
                    var prevValue = State.elementProps;
                    mustReserve = prevValue.id != value.id;

                    if (mustReserve)
                    {
                        Context.Free(prevValue.id);
                    }
                }
                else
                {
                    mustReserve = true;
                }

                SetElementPropsSet(true);

                if (mustReserve)
                {
                    Context?.Reserve(value.id);
                }

                LargeHexTile = value.hexTile?.ParentLargeTile;
            }

            internal void OnShowMapChanged(bool showingMap, bool transitioning)
            {
                SetShowingMap(showingMap);
                SetTransitioning(transitioning);

                if (Content != null)
                {
                    Content.SetShowingMap(showingMap);
                    Content.SetTransitioning(transitioning);
                }
            }

            private void SetupElevation(TerrainChunkState state)
            {
                var (elevation, waterLevel) = state != null && LargeHexTile.HasValue ? state.GetElevationAndWaterLevel(LargeHexTile.Value) : (0, 0);
                var target = elevation >= waterLevel ? elevation : waterLevel;
                if (State.elevation > 0)
                {
                    if (Mathf.Approximately(target, State.elevation)) return;

                    ElevationAnimation.GetVelocity(out var velocity);
                    ElevationAnimation.Stop();
                    ElevationAnimation = DoMotion.Spring(GetElevation, SetElevation, target).SetInitialVelocity(velocity);
                }
                else
                {
                    SetElevation(target);
                }
            }

            internal void SetReservationsCount(int value)
            {
                if (Content != null)
                {
                    Content.SetReservationsCount(value);
                }
                else
                {
                    SetInitialReservationsCount(value);
                }
            }

            private float GetElevation() => State.elevation;

            private bool SetElementPosition(Vector3? hexTile, Vector3 offset)
            {
                SetHexTilePosition(hexTile);
                SetOffsetPosition(offset);
                return UpdateElementWorldPosition();
            }
            private void SetElevation(float value)
            {
                RishSetElevation(value);
                UpdateElementWorldPosition();
            }

            private bool UpdateElementWorldPosition() => SetElementWorldPosition(State.hexTilePosition.HasValue ? State.hexTilePosition.Value + Vector3.up * State.elevation + State.offsetPosition : State.offsetPosition);

            private bool SetElementWorldPosition(Vector3 value)
            {
                if (RishUtils.MemCmp(value, State.elementWorldPosition)) return false;
                RishSetElementWorldPosition(value);

                UpdateScaleAndOpacity();
                UpdateScreenWorldPosition();

                return true;
            }

            private void UpdateScaleAndOpacity()
            {
                if (!State.elementPropsSet) return;

                float scale, opacity;
                var cameraPosition = State.cameraPosition;
                var elementProps = State.elementProps;
                if (cameraPosition.HasValue && elementProps.depthDistance.HasValue)
                {
                    var distanceToCamera = (cameraPosition.Value - State.elementWorldPosition).magnitude;
                    var depthDistance = elementProps.depthDistance.Value;
                    if (distanceToCamera >= depthDistance)
                    {
                        scale = 0;
                        opacity = 0;
                    }
                    else if (elementProps.depthPower.HasValue)
                    {
                        var v = distanceToCamera / depthDistance;
                        var scalePower = elementProps.depthPower.Value;
                        scale = 1 - Mathf.Pow(v, scalePower);

                        var opacityPower = scalePower * 0.6f;
                        opacity = 1 - Mathf.Pow(v, opacityPower);
                    }
                    else
                    {
                        scale = 1;
                        opacity = 1;
                    }
                }
                else
                {
                    scale = 1;
                    opacity = 1;
                }

                if (VisualElement != null)
                {
                    var style = VisualElement.style;
                    style.scale = new Scale(new Vector3(scale, scale, 1));
                    style.opacity = opacity;
                }
                else
                {
                    SetInitialScale(scale);
                    SetInitialOpacity(opacity);
                }
            }

            private void UpdateScreenWorldPosition()
            {
                if (!State.elementPropsSet) return;

                SetScreenWorldPosition(State.elementWorldPosition);
                SetWorldOffScreen(false);

                var shownOffScreen = State.validPlacements.HasFlag(ValidPlacements.OffScreen);
                if (State.trapezoid.HasValue && !State.trapezoid.Value.Contains(State.elementWorldPosition.sXZ()))
                {
                    SetWorldOffScreen(true);
                    if (!shownOffScreen) return;
                }

                if (!State.cameraForward.HasValue || !State.cameraPosition.HasValue)
                {
                    UpdateScreenPosition();
                    return;
                }

                var camPosition = State.cameraPosition.Value;
                var camNormal = State.cameraForward.Value;
                var vectorFromCam = State.elementWorldPosition - camPosition;
                var camNormDot = Vector3.Dot(camNormal, vectorFromCam.normalized);
                if (camNormDot <= 0f)
                {
                    SetWorldOffScreen(true);
                    if (!shownOffScreen) return;

                    var camDot = Vector3.Dot(camNormal, vectorFromCam);
                    var proj = camNormal * (camDot * 1.01f);
                    SetScreenWorldPosition(camPosition + (vectorFromCam - proj));
                }

                UpdateScreenPosition();
            }

            private void UpdateScreenPosition()
            {
                if (!State.elementPropsSet) return;

                var shownOffScreen = State.validPlacements.HasFlag(ValidPlacements.OffScreen);
                if (State.worldOffScreen)
                {
                    SetIsOffScreen(true);
                    if (!shownOffScreen) return;
                }

                var a = new Vector4(State.screenWorldPosition.x, State.screenWorldPosition.y, State.screenWorldPosition.z, 1);

                var pos = State.matrixVP * a;

                var viewportPosition = pos.sXY() / pos.w * 0.5f + new Vector2(0.5f, 0.5f);

                var position = viewportPosition * State.viewportSize;

                bool isOffScreen;
                var viewportRect = State.viewportRect;
                // TODO: We can improve these checks
                if (State.circularViewport)
                {
                    var c = viewportRect.center;
                    var d = viewportRect.size * 0.5f;

                    var fromCenter = position - c;

                    if (Mathf.Abs(fromCenter.x) > d.x || Mathf.Abs(fromCenter.y) > d.y || (fromCenter.x * fromCenter.x) / (c.x * c.x) + (fromCenter.y * fromCenter.y) / (c.y * c.y) > 1)
                    {
                        if (!shownOffScreen)
                        {
                            SetIsOffScreen(true);
                            return;
                        }

                        isOffScreen = true;

                        var b0 = fromCenter / d;
                        var b1 = b0.normalized;
                        position = c + b1 * d;
                    }
                    else
                    {
                        isOffScreen = false;
                    }
                }
                else
                {
                    var viewportCenter = State.viewportSize * 0.5f;

                    isOffScreen = false;

                    if (position.x <= viewportRect.xMin || position.x >= viewportRect.xMax)
                    {
                        if (!shownOffScreen)
                        {
                            SetIsOffScreen(true);
                            return;
                        }

                        isOffScreen = true;

                        var t = (position.y - viewportCenter.y) / (position.x - viewportCenter.x);
                        position.x = Mathf.Clamp(position.x, viewportRect.xMin, viewportRect.xMax);
                        position.y = t * (position.x - viewportCenter.x) + viewportCenter.y;
                    }
                    if (position.y <= viewportRect.yMin || position.y >= viewportRect.yMax)
                    {
                        if (!shownOffScreen)
                        {
                            SetIsOffScreen(true);
                            return;
                        }

                        isOffScreen = true;

                        var t = (position.x - viewportCenter.x) / (position.y - viewportCenter.y);
                        position.y = Mathf.Clamp(position.y, viewportRect.yMin, viewportRect.yMax);
                        position.x = t * (position.y - viewportCenter.y) + viewportCenter.x;
                    }
                }

                SetScreenPosition(position);
                SetIsOffScreen(isOffScreen);
            }

            private void SetScreenPosition(Vector2 value)
            {
                if (VisualElement != null)
                {
                    var style = VisualElement.style;
                    style.left = value.x;
                    style.bottom = value.y;
                }
                else
                {
                    SetInitialScreenPosition(value);
                }
            }

            private void SetWorldOffScreen(bool value)
            {
                RishSetWorldOffScreen(value);
                if (value)
                {
                    SetIsOffScreen(true);
                }
            }

            private void SetIsOffScreen(bool value)
            {
                RishSetIsOffScreen(value);

                Content?.SetIsOffScreen(value);
            }

            [SapTarget(typeof(EventCallback<VisualChangeEvent>))]
            private void OnVisualChange(VisualChangeEvent evt)
            {
                if (VisualElement != null) return;
                UnregisterCallback<VisualChangeEvent>(Sappy.OnVisualChange.Callback, EventPhase.AtTargetOnly);
                VisualElement = evt.target as VisualElement;
            }

            internal void SetContent(Content value)
            {
                Content = value;
                if (value != null)
                {
                    value.SetIsOffScreen(State.isOffScreen);
                    value.SetElementProps(State.elementProps);
                    value.SetReservationsCount(State.initialReservationsCount);
                    value.SetShowingMap(State.showingMap);
                    value.SetTransitioning(State.transitioning);
                }
            }
        }

        [RishValueType]
        public struct HolderProps
        {
            [IgnoreComparison]
            public ulong elementId;
            [IgnoreComparison]
            public uint layerIndex;
        }

        [RishValueType]
        public struct HolderState
        {
            // Element data set directly by WorldSpaceContext
            [IgnoreComparison]
            public bool elementPropsSet;
            [IgnoreComparison]
            public WorldSpaceElementProps elementProps;

            // Camera data set directly by WorldSpaceContext
            [IgnoreComparison]
            public Rect viewportRect;
            [IgnoreComparison]
            public bool circularViewport;
            [IgnoreComparison]
            public Vector3? cameraForward;
            [IgnoreComparison]
            public Vector3? cameraPosition;
            [IgnoreComparison]
            public Trapezoid? trapezoid;
            [IgnoreComparison]
            public Matrix4x4 matrixVP;

            // Camera state data set directly by WorldSpaceContext
            [IgnoreComparison]
            public bool showingMap;
            [IgnoreComparison]
            public bool transitioning;

            // From element props
            [IgnoreComparison]
            public Vector3? hexTilePosition;
            [IgnoreComparison]
            public Vector3 offsetPosition;
            [IgnoreComparison]
            public float elevation;
            [IgnoreComparison]
            public Vector3 elementWorldPosition;

            // From camera data
            [IgnoreComparison]
            public Vector2 viewportMargin;
            [IgnoreComparison]
            public Vector2 viewportSize;

            // Calculated from element props and camera data
            [IgnoreComparison]
            public float scale;
            [IgnoreComparison]
            public float opacity;

            // Calculated from element props and camera data
            [IgnoreComparison]
            public Vector3 screenWorldPosition;
            [IgnoreComparison]
            public bool worldOffScreen;
            [IgnoreComparison]
            public bool isOffScreen;
            [IgnoreComparison]
            public Holder.ValidPlacements validPlacements;

            // Initial values
            [IgnoreComparison]
            public Vector2 initialScreenPosition;
            [IgnoreComparison]
            public float initialScale;
            [IgnoreComparison]
            public float initialOpacity;
            [IgnoreComparison]
            public int initialReservationsCount;
        }
    }
}