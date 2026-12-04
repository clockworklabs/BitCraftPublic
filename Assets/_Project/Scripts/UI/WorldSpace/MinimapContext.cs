using System;
using UnityEngine;
using RishUI;
using BitCraft.UI.Randy.WorldSpace;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MinimapContext : RishElement<NoProps, MinimapContextState>, IWorldSpaceCameraDataProvider, IMountingListener
    {
        private bool Initialized { get; set; }

        private float _radius;
        private float Radius
        {
            get => _radius;
            set
            {
                _radius = value;
                Setup();
            }
        }
        private float _rotation;
        private float Rotation
        {
            get => _rotation;
            set
            {
                if (Mathf.Approximately(_rotation, value)) return;
                _rotation = value;
                Setup();
            }
        }
        private Vector3 _playerPosition;
        private Vector3 PlayerPosition
        {
            get => _playerPosition;
            set
            {
                if (RishUtils.MemCmp(_playerPosition, value) || (Mathf.Approximately(_playerPosition.x, value.x) && Mathf.Approximately(_playerPosition.y, value.y) && Mathf.Approximately(_playerPosition.z, value.z))) return;
                _playerPosition = value;
                Setup();
            }
        }

        private SapStem<CameraData> OnCameraDataStem { get; } = new();
        SapTargets<CameraData> IWorldSpaceCameraDataProvider.OnData => OnCameraDataStem.Targets;
        CameraData IWorldSpaceCameraDataProvider.GetCurrentData() => State.cameraData;

        void IMountingListener.ElementDidMount()
        {
            Radius = MinimapRadius.Value;
            PlayerPosition = Player.Local.transform.position;
            Rotation = MinimapRotation.Rotation;
            MinimapRadius.OnValueChanged.Add(Sappy.MinimapRadius_OnValueChanged);
            Player.Local.PlayerMoved.Add(Sappy.OnPlayerMovement);
            MinimapRotation.OnRotate.Add(Sappy.SetRotation);

            Initialized = true;

            Setup();
        }
        void IMountingListener.ElementWillUnmount()
        {
            MinimapRadius.OnValueChanged.Remove(Sappy.MinimapRadius_OnValueChanged);
            Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMovement);
            MinimapRotation.OnRotate.Remove(Sappy.SetRotation);

            Initialized = false;
        }

        protected override Element Render() => WorldSpaceContext.Create(
            className: "absolute-fill",
            circular: true,
            content: MinimapContextContent.Create());

        private void Setup()
        {
            if (!Initialized) return;

            var projection = Matrix4x4.Ortho(-Radius, Radius, -Radius, Radius, -100, 1000);
            var view = Matrix4x4.Inverse(Matrix4x4.TRS(
                PlayerPosition + Vector3.up * 100,
                Quaternion.Euler(90f, Rotation, 0f),
                new Vector3(1, 1, -1)
            ));

            SetCameraData(new CameraData
            {
                matrixVP = projection * view
            });
        }

        [SapTarget]
        private void MinimapRadius_OnValueChanged(float value) => Radius = value;

        [SapTarget]
        private void OnPlayerMovement() => PlayerPosition = Player.Local.transform.position;

        [SapTarget]
        private void SetRotation(float value) => Rotation = value;

        private void SetCameraData(CameraData value)
        {
            RishSetCameraData(value);
            OnCameraDataStem.Send(value);
        }
    }

    [RishValueType]
    public struct MinimapContextState
    {
        [IgnoreComparison]
        public CameraData cameraData;
    }
}