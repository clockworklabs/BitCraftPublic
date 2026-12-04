using System;
using lisandroct.Core.Utils;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class MainContext : RishElement<NoProps, MainContextState>, IWorldSpaceCameraDataProvider, IMountingListener, IPropsListener
    {
        public enum CameraState { World, Map, Transitioning }

        private SapStem<int?> OnMapZoomStem { get; } = new();
        public SapTargets<int?> OnMapZoom => OnMapZoomStem.Targets;
        private SapStem<CameraState> OnCameraStateStem { get; } = new();
        private SapTargets<CameraState> OnCameraState => OnCameraStateStem.Targets;

        private SapStem<CameraData> OnCameraDataStem { get; } = new();
        SapTargets<CameraData> IWorldSpaceCameraDataProvider.OnData => OnCameraDataStem.Targets;
        CameraData IWorldSpaceCameraDataProvider.GetCurrentData() => State.cameraData;

        private Camera Camera { get; set; }
        private CameraController CameraController { get; set; }
        private Transform CameraTransform { get; set; }

        private float PlayerElevation { get; set; }

        public int? CurrentMapZoom => State.cameraState == CameraState.Map ? State.mapZoom : null;
        public CameraState CurrentCameraState => State.cameraState;

        void IMountingListener.ElementDidMount()
        {
            Camera = Camera.main;
            if (Camera != null)
            {
                CameraTransform = Camera.transform;
                CameraController = CameraController.Instance;
                if (CameraController != null)
                {
                    Player.Local.PlayerMoved.Add(Sappy.OnPlayerMoved);
                    CameraController.OnShowMapChanged += SetInMapWithTransition;
                    CameraController.OnMoved += OnCameraMoved;
                    CameraController.OnZoomed += OnCameraMoved;
                }
            }
        }
        void IMountingListener.ElementWillUnmount()
        {
            if (CameraController != null)
            {
                Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMoved);
                CameraController.OnShowMapChanged -= SetInMapWithTransition;
                CameraController.OnMoved -= OnCameraMoved;
                CameraController.OnZoomed -= OnCameraMoved;
            }
        }

        void IPropsListener.PropsDidChange()
        {
            OnPlayerMoved();
            OnMapZoomStem.Send(CurrentMapZoom);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => WorldSpaceContext.Create(
            name: "world-space",
            className: "absolute-fill",
            margin: 100,
            content: MainContextContent.Create());

        private void OnCameraMoved()
        {
            if (RishUtils.MemCmp(State.worldToCameraMatrix, Camera.worldToCameraMatrix) &&
                RishUtils.MemCmp(State.projectionMatrix, Camera.projectionMatrix))
            {
                return;
            }

            SetupCameraState();
        }

        [SapTarget]
        private void OnPlayerMoved()
        {
            PlayerElevation = Player.Local.transform.position.y;

            SetupCameraState();
        }

        private void SetupCameraState()
        {
            var projectionMatrix = Camera.projectionMatrix;
            var worldToCameraMatrix = Camera.worldToCameraMatrix;
            SetProjectionMatrix(projectionMatrix);
            SetWorldToCameraMatrix(worldToCameraMatrix);
            SetMapZoom(MapZoom.Get(CameraController.MapZoom));

            Vector3? cameraForward, cameraPosition;
            Trapezoid? trapezoid;

            if (State.cameraState == CameraState.Map)
            {
                cameraForward = null;
                cameraPosition = null;
                trapezoid = null;
            }
            else
            {
                cameraForward = CameraTransform.forward;
                cameraPosition = CameraTransform.position;

                var tlRay = Camera.ViewportPointToRay(new Vector2(0, 1));
                var trRay = Camera.ViewportPointToRay(new Vector2(1, 1));
                var brRay = Camera.ViewportPointToRay(new Vector2(1, 0));
                var blRay = Camera.ViewportPointToRay(new Vector2(0, 0));

                const float MaxRenderDistance = 2500f;
                var plane = new Plane(Vector3.up, new Vector3(0, PlayerElevation, 0));
                var nearDistance = Camera.nearClipPlane;
                var farDistance = Mathf.Min(MaxRenderDistance, Camera.farClipPlane);
                var tl = tlRay.direction.y < 0 && plane.Raycast(tlRay, out var tlDistance) &&
                         tlDistance < farDistance
                    ? tlRay.GetPoint(tlDistance)
                    : tlRay.GetPoint(farDistance);
                var tr = trRay.direction.y < 0 && plane.Raycast(trRay, out var trDistance) &&
                         trDistance < farDistance
                    ? trRay.GetPoint(trDistance)
                    : trRay.GetPoint(farDistance);
                var br = plane.Raycast(brRay, out var brDistance)
                    ? brRay.GetPoint(brDistance)
                    : brRay.GetPoint(nearDistance);
                var bl = plane.Raycast(blRay, out var blDistance)
                    ? blRay.GetPoint(blDistance)
                    : blRay.GetPoint(nearDistance);

                trapezoid = new Trapezoid(tl.sXZ(), tr.sXZ(), br.sXZ(), bl.sXZ());
            }

            SetCameraData(new CameraData
            {
                forward = cameraForward,
                position = cameraPosition,
                trapezoid = trapezoid,
                matrixVP = projectionMatrix * worldToCameraMatrix
            });
        }

        private void SetMapZoom(int value)
        {
            if (value == State.mapZoom) return;

            RishSetMapZoom(value);

            OnMapZoomStem.Send(CurrentMapZoom);
        }

        private void SetInMapWithTransition(bool inMap, bool transitioning) =>
            SetCameraState(transitioning ? CameraState.Transitioning : inMap ? CameraState.Map : CameraState.World);

        private void SetCameraState(CameraState value)
        {
            if (value == State.cameraState) return;

            RishSetCameraState(value);

            OnCameraStateStem.Send(value);
            OnMapZoomStem.Send(CurrentMapZoom);
        }

        private void SetCameraData(CameraData value)
        {
            RishSetCameraData(value);

            OnCameraDataStem.Send(value);
        }
    }

    [RishValueType]
    public struct MainContextState
    {
        [IgnoreComparison]
        public MainContext.CameraState cameraState;
        [IgnoreComparison]
        public int mapZoom;

        [IgnoreComparison]
        public Matrix4x4 worldToCameraMatrix;
        [IgnoreComparison]
        public Matrix4x4 projectionMatrix;
        [IgnoreComparison]
        public CameraData cameraData;

        [Default]
        private static MainContextState Default
        {
            get
            {
                var controller = CameraController.Instance;
                MainContext.CameraState cameraState;
                if (controller == null)
                {
                    cameraState = MainContext.CameraState.World;
                }
                else
                {
                    cameraState = controller.Transitioning ? MainContext.CameraState.Transitioning : controller.ShowingMap ? MainContext.CameraState.Map : MainContext.CameraState.World;
                }

                return new MainContextState { cameraState = cameraState };
            }
        }
    }
}