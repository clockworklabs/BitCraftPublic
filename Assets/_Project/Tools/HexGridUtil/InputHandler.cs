using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft;
using UnityEngine;

namespace HexGridUtil
{
    static class InputHandler
    {
        static ClickRecognizer click;
        static RightClickRecognizer rightClick;
        static MouseMovementRecognizer mouseMovement;

        static Ray ray;
        static RaycastHit hit;
        public static event System.Action<HexCoordinates> OnMouseClickOnGrid;
        public static event System.Action<HexCoordinates> OnMouseRightClickOnGrid;
        public static event System.Action<FootprintMarker> OnMouseClickOnMarker;
        public static event System.Action<FootprintMarker> OnMouseRightClickOnMarker;
        public static event System.Action<HexCoordinates> OnMouseMovementOnGrid;

        private static Dictionary<KeyCode, System.Action> _keyUpCallbacks { get; set; } = new Dictionary<KeyCode, System.Action>();
        private static Dictionary<KeyCode, System.Action> _keyDownCallbacks { get; set; } = new Dictionary<KeyCode, System.Action>();

        public static void OnKeyUp(KeyCode code, System.Action callback)
        {
            _keyUpCallbacks[code] = callback;
        }

        public static void OnKeyDown(KeyCode code, System.Action callback)
        {
            _keyDownCallbacks[code] = callback;
        }

        static void OnClick(Vector3 mousePosition)
        {
            var position = mousePosition;
            ray = Camera.main.ScreenPointToRay(position);
            float enter;
            if (Grid.Shared.plane.Raycast(ray, out enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                var hexCoordinates = HexCoordinates.FromPosition(hitPoint, Dimensions.CurrentDimensionId);
                OnMouseClickOnGrid?.Invoke(hexCoordinates);
            }

            Ray ray2 = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray2, out hit, 100))
            {
                FootprintMarker marker = hit.transform.GetComponentInParent<FootprintMarker>();
                if (marker != null)
                {
                    OnMouseClickOnMarker?.Invoke(marker);
                }
            }
        }

        static void OnRightClick(Vector3 mousePosition)
        {
            var position = mousePosition;
            ray = Camera.main.ScreenPointToRay(position);
            float enter;
            if (Grid.Shared.plane.Raycast(ray, out enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                var hexCoordinates = HexCoordinates.FromPosition(hitPoint, Dimensions.CurrentDimensionId);
                OnMouseRightClickOnGrid?.Invoke(hexCoordinates);
            }

            LayerMask footprintLayer = LayerMask.GetMask("Footprint");

            Ray ray2 = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray2, out hit, 100, footprintLayer))
            {
                FootprintMarker marker = hit.transform.GetComponentInParent<FootprintMarker>();

                if (marker != null)
                {
                    OnMouseRightClickOnMarker?.Invoke(marker);
                }
            }
        }

        static void OnMouseMovement(Vector3 mousePosition)
        {
            var position = mousePosition;
            ray = Camera.main.ScreenPointToRay(position);
            float enter;
            if (Grid.Shared.plane.Raycast(ray, out enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                var hexCoordinates = HexCoordinates.FromPosition(hitPoint, Dimensions.CurrentDimensionId);
                OnMouseMovementOnGrid?.Invoke(hexCoordinates);
            }
        }

        public static void Init()
        {
            click = new ClickRecognizer();
            rightClick = new RightClickRecognizer();
            mouseMovement = new MouseMovementRecognizer();
            click.onRecognized = OnClick;
            rightClick.onRecognized = OnRightClick;
            mouseMovement.onRecognized = OnMouseMovement;
            GameInputManager.shared.Register(HandleInput);
        }

        public static void ResetEvents()
        {
            OnMouseClickOnGrid = null;
            OnMouseRightClickOnGrid = null;
            _keyUpCallbacks = new Dictionary<KeyCode, System.Action>();
            _keyDownCallbacks = new Dictionary<KeyCode, System.Action>();
        }

        static bool HandleInput()
        {
            HandleMouseInput();
            HandleKeyboardInput();
            return false;
        }

        static void HandleMouseInput()
        {
            click.Handle();
            rightClick.Handle();
            mouseMovement.Handle();
        }

        static void HandleKeyboardInput()
        {
            foreach (var kvp in _keyUpCallbacks)
            {
                if (Input.GetKeyUp(kvp.Key))
                {
                    kvp.Value?.Invoke();
                }
            }
            foreach (var kvp in _keyDownCallbacks)
            {
                if (Input.GetKeyDown(kvp.Key))
                {
                    kvp.Value?.Invoke();
                }
            }
        }

    }
}