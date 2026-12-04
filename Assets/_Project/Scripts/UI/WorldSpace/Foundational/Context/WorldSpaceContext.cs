using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public interface IWorldSpaceCameraDataProvider
    {
        SapTargets<CameraData> OnData { get; }
        CameraData GetCurrentData();
    }

    public partial class WorldSpaceContext : RishElement<WorldSpaceContextProps, WorldSpaceContextState>, IMountingListener, IAllPropsListener<WorldSpaceContextProps>
    {
        private static ulong NextId { get; set; }

        private List<uint> AllLayers { get; } = new();
        private Dictionary<uint, IndexedList<ulong, WorldSpaceElement>> Layers { get; } = new();
        private IndexedList<ulong, Holder> Holders { get; } = new();

        private Dictionary<ulong, int> Reservations { get; } = new();

        private IWorldSpaceCameraDataProvider _cameraDataProvider;
        private IWorldSpaceCameraDataProvider CameraDataProvider
        {
            set
            {
                if (_cameraDataProvider == value) return;
                _cameraDataProvider?.OnData.Remove(Sappy.SetCameraData);
                _cameraDataProvider = value;
                if (value != null)
                {
                    SetCameraData(value.GetCurrentData());
                    value.OnData.Add(Sappy.SetCameraData);
                }
            }
        }

        public WorldSpaceContext()
        {
            RegisterCallback<VisualChangeEvent>(OnVisualChange);
        }

        void IMountingListener.ElementDidMount()
        {
            CameraDataProvider = GetFirstAncestorOfType<IWorldSpaceCameraDataProvider>();

            SetShowingMap(CameraController.Instance.ShowingMap);
            SetTransitioning(CameraController.Instance.Transitioning);

            FloatingOriginManager.OriginShifted += Sappy.OnFloatingOriginShifted;
            SpacetimeService.conn.Db.TerrainChunkState.OnUpdate += Sappy.TerrainChunkState_OnUpdate;
            CameraController.Instance.OnShowMapChanged += Sappy.OnShowMapChanged;
        }
        void IMountingListener.ElementWillUnmount()
        {
            CameraDataProvider = null;
            FloatingOriginManager.OriginShifted -= Sappy.OnFloatingOriginShifted;
            SpacetimeService.conn.Db.TerrainChunkState.OnUpdate -= Sappy.TerrainChunkState_OnUpdate;
            CameraController.Instance.OnShowMapChanged -= Sappy.OnShowMapChanged;

            AllLayers.Clear();
            Layers.Clear();
            Holders.Clear();
            Reservations.Clear();
        }

        void IAllPropsListener<WorldSpaceContextProps>.PropsDidChange(WorldSpaceContextProps? prev)
        {
            if (prev.HasValue) return;

            SetupViewport();
        }
        void IAllPropsListener<WorldSpaceContextProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var children = new Children { Props.content };
            foreach (var layerIndex in AllLayers)
            {
                var layer = Layers[layerIndex];
                for (int i = 0, n = layer.Count; i < n; i++)
                {
                    var worldSpaceElement = layer[i];
                    children.Add(Holder.Create(
                        key: worldSpaceElement.Id,
                        elementId: worldSpaceElement.Id,
                        layerIndex: worldSpaceElement.LayerIndex));
                }
            }

            return Div.Create(attributes: Props.attributes, children: children);
        }

        private void OnVisualChange(VisualChangeEvent evt) => SetupViewport();

        private void SetupViewport()
        {
            var size = ContentRect.size;
            var margin = Props.margin;
            var viewportRect = new Rect(margin, margin, size.x - margin * 2, size.y - margin * 2);

            if (State.viewportData.HasValue)
            {
                var prevData = State.viewportData.Value;
                if (prevData.circular == Props.circular && RishUtils.MemCmp(prevData.rect, viewportRect)) return;
            }

            var viewportMargin = new Vector2(viewportRect.x, viewportRect.y);
            var viewportSize = viewportRect.size + viewportMargin * 2;
            SetViewportData(new ViewportData
            {
                rect = viewportRect,
                margin = viewportMargin,
                size = viewportSize,
                circular = Props.circular
            });
        }

        internal ulong RegisterElement(WorldSpaceElement element)
        {
            if (element == null) return 0;

            var layer = GetLayer(element.Props.layer);
            var id = ++NextId;
            layer.Add(id, element);
            Dirty();

            return id;
        }

        internal bool UnregisterElement(uint layerIndex, ulong id)
        {
            if (Holders.Remove(id))
            {
                Dirty();
            }
            var layer = GetLayer(layerIndex);
            return layer.Remove(id);
        }

        internal bool ChangeLayer(uint oldLayerIndex, uint newLayerIndex, ulong id)
        {
            var oldLayer = GetLayer(oldLayerIndex);
            if (oldLayer.Remove(id, out var element))
            {
                var newLayer = GetLayer(newLayerIndex);
                newLayer.Add(id, element);

                return true;
            }

            return false;
        }

        private IndexedList<ulong, WorldSpaceElement> GetLayer(uint layerIndex)
        {
            if (!Layers.TryGetValue(layerIndex, out var layer))
            {
                AllLayers.Add(layerIndex);
                AllLayers.Sort();

                layer = new IndexedList<ulong, WorldSpaceElement>();
                Layers[layerIndex] = layer;
            }

            return layer;
        }

        private bool RegisterHolder(uint layerIndex, ulong id, Holder holder, out WorldSpaceElementProps elementProps, out Rect viewportRect, out Vector2 viewportMargin, out Vector2 viewportSize, out bool circularViewport, out Vector3? cameraForward, out Vector3? cameraPosition, out Trapezoid? trapezoid, out Matrix4x4 matrixVP, out bool showingMap, out bool transitioning)
        {
            if (!State.viewportData.HasValue)
            {
                SetupViewport();
            }

            var viewportData = State.viewportData.Value;
            var cameraData = State.cameraData;

            viewportRect = viewportData.rect;
            viewportMargin = viewportData.margin;
            viewportSize = viewportData.size;
            circularViewport = viewportData.circular;
            cameraForward = cameraData.forward;
            cameraPosition = cameraData.position;
            trapezoid = cameraData.trapezoid;
            matrixVP = cameraData.matrixVP;

            showingMap = State.showingMap;
            transitioning = State.transitioning;

            if (!TryGetElementProps(layerIndex, id, out elementProps)) return false;

            Holders[id] = holder;
            return true;
        }

        private bool TryGetElementProps(uint layerIndex, ulong id, out WorldSpaceElementProps props)
        {
            props = default;
            var layer = GetLayer(layerIndex);
            if (!layer.TryGetValue(id, out var element)) return false;
            props = element.Props;
            return true;
        }

        internal bool Dirty(ulong id, WorldSpaceElementProps props)
        {
            if (Holders.TryGetValue(id, out var holder))
            {
                holder.ElementDirty(props);
                return true;
            }

            return false;
        }

        private void Reserve(ulong id)
        {
            if (id <= 0) return;

            var count = Reservations.GetValueOrDefault(id, 0) + 1;
            Reservations[id] = count;

            for (int i = 0, n = Holders.Count; i < n; i++)
            {
                var holder = Holders[i];
                if (holder.RegisteredId == id)
                {
                    holder.SetReservationsCount(count);
                }
            }
        }

        private void Free(ulong id)
        {
            if (id <= 0 || !Reservations.TryGetValue(id, out var count)) return;

            count -= 1;

            if (count > 0)
            {
                Reservations[id] = count;
            }
            else
            {
                Reservations.Remove(id);
            }

            for (int i = 0, n = Holders.Count; i < n; i++)
            {
                var holder = Holders[i];
                if (holder.RegisteredId == id)
                {
                    holder.SetReservationsCount(count);
                }
            }
        }

        private int GetReservationsCount(ulong id) => Reservations.GetValueOrDefault(id, 0);

        [SapTarget(typeof(OriginShiftedHandler))]
        private void OnFloatingOriginShifted(Vector3 offsetDelta)
        {
            for (int i = 0, n = Holders.Count; i < n; i++)
            {
                var holder = Holders[i];
                holder.OnFloatingOriginShifted(offsetDelta);
            }
        }
        [SapTarget(typeof(RemoteTableHandle<EventContext, TerrainChunkState>.UpdateEventHandler))]
        private void TerrainChunkState_OnUpdate(EventContext context, TerrainChunkState oldRow, TerrainChunkState newRow)
        {
            for (int i = 0, n = Holders.Count; i < n; i++)
            {
                var holder = Holders[i];
                holder.OnTerrainChunkState(newRow);
            }
        }
        [SapTarget]
        private void OnShowMapChanged(bool showingMap, bool transitioning)
        {
            SetShowingMap(showingMap);
            SetTransitioning(transitioning);
            for (int i = 0, n = Holders.Count; i < n; i++)
            {
                var holder = Holders[i];
                holder.OnShowMapChanged(showingMap, transitioning);
            }
        }

        private void SetViewportData(ViewportData data)
        {
            SetViewportData((ViewportData?)data);

            UpdateHolders(false);
        }

        [SapTarget]
        private void SetCameraData(CameraData data)
        {
            var prevValue = State.cameraData;

            bool worldDirty;
            if (!RishUtils.MemCmp(prevValue.position, data.position) ||
                !RishUtils.MemCmp(prevValue.forward, data.forward) ||
                !RishUtils.MemCmp(prevValue.trapezoid, data.trapezoid))
            {
                worldDirty = true;
            }
            else if (!RishUtils.MemCmp(prevValue.matrixVP, data.matrixVP))
            {
                worldDirty = false;
            }
            else
            {
                return;
            }

            RishSetCameraData(data);

            UpdateHolders(worldDirty);
        }

        private void UpdateHolders(bool worldDirty)
        {
            if (!State.viewportData.HasValue) return;
            var viewportData = State.viewportData.Value;
            var cameraData = State.cameraData;

            for (int i = 0, n = Holders.Count; i < n; i++)
            {
                var holder = Holders[i];
                holder.CameraDirty(
                    viewportRect: viewportData.rect,
                    viewportMargin: viewportData.margin,
                    viewportSize: viewportData.size,
                    circularViewport: viewportData.circular,
                    cameraForward: cameraData.forward,
                    cameraPosition: cameraData.position,
                    trapezoid: cameraData.trapezoid,
                    matrixVP: cameraData.matrixVP,
                    worldDirty: worldDirty);
            }
        }
    }

    [RishValueType]
    public struct WorldSpaceContextProps
    {
        [Expand]
        public VisualAttributes attributes;

        [IgnoreComparison]
        public float margin;
        [IgnoreComparison]
        public bool circular;

        public Element content;
    }

    [RishValueType]
    public struct WorldSpaceContextState
    {
        [IgnoreComparison]
        public bool showingMap;
        [IgnoreComparison]
        public bool transitioning;
        [IgnoreComparison]
        public ViewportData? viewportData;
        [IgnoreComparison]
        public CameraData cameraData;
    }

    public struct ViewportData
    {
        public Rect rect;
        public Vector2 margin;
        public Vector2 size;
        public bool circular;
    }

    public struct CameraData
    {
        public Vector3? forward;
        public Vector3? position;
        public Trapezoid? trapezoid;
        public Matrix4x4 matrixVP;
    }
}