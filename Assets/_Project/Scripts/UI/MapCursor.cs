using System;
using Sappy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public static partial class MapCursor
    {
        public static event Action<Vector2> Move;
        public static event Action<Vector2> HoverStart;
        public static event Action HoverEnd;

        private const float TooltipDelay = 0.5f;
        private static bool _isHovering;
        private static float _lastMouseMoveTime;
        private static bool _isHoveringButton;

        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            if (CameraController.Instance != null)
            {
                CameraController.Instance.OnMap += CameraController_OnMap;
            }
        }

        private static void CameraController_OnMap(bool isVisible)
        {
            if (isVisible)
            {
                GameInputManager.Shared.Register(Sappy.ProcessInput);
                CameraController.Instance.OnMoved += Sappy.OnCameraMoved;
                CameraController.Instance.OnZoomed += Sappy.OnCameraMoved;
                AbstractButton.OnHovered += AbstractButton_OnHovered;
                AbstractButton.OnHoverEnded += AbstractButton_OnHoverEnded;
                return;
            }

            GameInputManager.Shared.Unregister(Sappy.ProcessInput);
            CameraController.Instance.OnMoved -= Sappy.OnCameraMoved;
            CameraController.Instance.OnZoomed -= Sappy.OnCameraMoved;
            AbstractButton.OnHovered -= AbstractButton_OnHovered;
            AbstractButton.OnHoverEnded -= AbstractButton_OnHoverEnded;
            StopHovering();
        }


        [SapTarget(typeof(InputDelegate))]
        private static bool ProcessInput()
        {
            if (Mouse.current == null)
            {
                return false;
            }

            if (Mouse.current.delta.ReadValue() != Vector2.zero)
            {
                OnMove();
            }
            else if (!_isHovering && !_isHoveringButton && Time.time >= _lastMouseMoveTime + TooltipDelay)
            {
                StartHovering();
            }

            return false;
        }

        private static Vector3 LastCameraPosition { get; set; }
        private static float LastZoom { get; set; }

        [SapTarget]
        private static void OnCameraMoved()
        {
            var newCameraPosition = CameraController.Instance.CameraPosition;
            var newZoom = CameraController.Instance.MapZoom;
            if (Mathf.Approximately(LastZoom, newZoom) &&
                Mathf.Approximately(LastCameraPosition.x, newCameraPosition.x) &&
                Mathf.Approximately(LastCameraPosition.y, newCameraPosition.y) &&
                Mathf.Approximately(LastCameraPosition.z, newCameraPosition.z)) return;

            LastCameraPosition = newCameraPosition;
            LastZoom = newZoom;

            OnMove();
        }

        private static void OnMove()
        {
            _lastMouseMoveTime = Time.time;
            Move?.Invoke(GetViewportPosition());

            if (_isHovering)
            {
                StopHovering();
            }
        }

        private static void AbstractButton_OnHovered(ButtonType type, Rect screenspace) => _isHoveringButton = true;

        private static void AbstractButton_OnHoverEnded(ButtonType type, Rect screenspace) => _isHoveringButton = false;

        private static Vector2 GetViewportPosition()
        {
            var position = Mouse.current.position.ReadValue();
            position.x /= Screen.width;
            position.y /= Screen.height;

            return position;
        }

        private static void StartHovering()
        {
            _isHovering = true;
            HoverStart?.Invoke(GetViewportPosition());
        }

        private static void StopHovering()
        {
            _isHovering = false;
            HoverEnd?.Invoke();
        }
    }
}