using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BitCraft
{
    [RequireComponent(typeof(Camera))]
    public class T_CameraController : MonoBehaviour
    {
        public static T_CameraController Instance { get; private set; }

        [Header("Movement")]
        [Tooltip("Pan speed at MinHeight (world units/sec). Increases linearly with height.")]
        public float PanUnitsPerSecondAtMinHeight = 60f;

        [Tooltip("Multiplier when holding Shift.")]
        public float SprintMultiplier = 1.7f;

        [Tooltip("Middle-mouse drag sensitivity multiplier (1 = natural plane-anchored drag).")]
        public float DragSensitivity = 1.0f;

        [Header("Zoom Height")]
        [Tooltip("Minimum camera height above ground (Y).")]
        public float MinHeight = 30f;

        [Tooltip("Maximum camera height above ground (Y). Will be recomputed from map size.")]
        public float MaxHeight = 600f;

        private float _maxHeightOriginal = 600f;

        [Tooltip("Percentage zoom per wheel notch (e.g., 0.10 = 10%).")]
        [Range(0.01f, 0.5f)]
        public float ZoomPercentPerNotch = 0.10f;

        [Tooltip("How fast height lerps to target (higher = snappier).")]
        public float ZoomLerpSpeed = 12f;

        [Header("World Clamp")]
        [Tooltip("Extra world margin outside the map so clamping feels less harsh.")]
        public float BoundaryPadding = 10f;

        [Tooltip("When auto-sizing MaxHeight from map, multiply the fit height by this.")]
        public float MaxHeightFitMultiplier = 2.0f;

        [Header("Ground")]
        [Tooltip("Y level of your ground plane (0 for your map).")]
        public float GroundY = 0f;

        [Header("Drag")]
        [Tooltip("How snappy camera follows the drag target.")]
        public float DragLerpSpeed = 18f;

        // Drag state
        private bool _dragging;
        private Vector3 _dragAnchorWorld; // world point under cursor at mouse-down
        private Vector3 _dragStartCamPos; // camera position at mouse-down
        private Vector3 _dragTargetPos; // smoothed target while dragging

        [Header("State (readonly)")]
        [SerializeField]
        private float _currentHeight;

        [SerializeField] private float _targetHeight;

        private Camera _cam;
        private GlobalWorldMapRenderer _map;
        private Plane _groundPlane;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _cam.orthographic = false;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _groundPlane = new Plane(Vector3.up, new Vector3(0f, GroundY, 0f));

            _map = GlobalWorldMapRenderer.Instance != null
                ? GlobalWorldMapRenderer.Instance
                : FindObjectOfType<GlobalWorldMapRenderer>();

            _currentHeight = Mathf.Clamp(transform.position.y, MinHeight, MaxHeight);
            _targetHeight = _currentHeight;
            _maxHeightOriginal = MaxHeight;
        }

        public void OnEnable()
        {
            GlobalWorldMapRenderer.OnTransformUpdated += OnRendererTransformUpdated;
        }

        public void OnDisable()
        {
            GlobalWorldMapRenderer.OnTransformUpdated -= OnRendererTransformUpdated;
        }

        private void Update()
        {
            HandleZoom();
            HandlePanKeys();
            HandleMiddleMouseDrag();

            if (!_dragging && !Mathf.Approximately(_currentHeight, _targetHeight))
            {
                var prev = _currentHeight;
                _currentHeight = Mathf.Lerp(
                    _currentHeight,
                    _targetHeight,
                    1f - Mathf.Exp(-ZoomLerpSpeed * Time.unscaledDeltaTime)
                );
                if (Mathf.Abs(_currentHeight - _targetHeight) < 0.01f)
                    _currentHeight = _targetHeight;

                var p = transform.position;
                p.y = _currentHeight;
                transform.position = p;

                if (!Mathf.Approximately(prev, _currentHeight) && _map != null)
                    _map.HandleCameraZoom();
            }

            ClampToWorldImmediate();
        }

        private void OnRendererTransformUpdated()
        {
            RecomputeMaxHeightFromMap();
            CenterAndZoomToFit();
        }

        #region Input

        private void HandleZoom()
        {
            // Block zoom if Shift is held or mouse not over game window
            if (IsShiftHeld() || !IsMouseOverGameWindow()) return;

            var scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.0001f && !_dragging)
            {
                var factorPerNotch = 1f - ZoomPercentPerNotch;
                var factor = Mathf.Pow(factorPerNotch, scroll);
                _targetHeight = Mathf.Clamp(_targetHeight * factor, MinHeight, MaxHeight);
            }
        }

        private void HandlePanKeys()
        {
            // Only accept keyboard movement when window is focused
            if (!Application.isFocused) return;

            // Suppress camera movement while a UI input field has keyboard focus
            if (IsInputFieldFocused()) return;

            var x = Input.GetAxisRaw("Horizontal");
            var z = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(x) < 0.0001f && Mathf.Abs(z) < 0.0001f) return;

            var heightScale = Mathf.Max(1f, _currentHeight / Mathf.Max(0.001f, MinHeight));
            var speed = PanUnitsPerSecondAtMinHeight * heightScale;

            if (IsShiftHeld())
                speed *= SprintMultiplier;

            var delta = new Vector3(x, 0f, z).normalized * (Time.unscaledDeltaTime * speed);
            transform.position += delta;
        }

        private void HandleMiddleMouseDrag()
        {
            // Mouse-driven drag only when cursor is inside the game window
            if (!IsMouseOverGameWindow()) return;

            // Begin
            if (Input.GetMouseButtonDown(2))
            {
                if (RaycastGround(out var hit))
                {
                    _dragging = true;

                    // Freeze height so plane depth is constant during drag.
                    _currentHeight = transform.position.y;
                    _targetHeight = _currentHeight;

                    _dragAnchorWorld = hit;
                    _dragStartCamPos = transform.position;
                    _dragTargetPos = _dragStartCamPos;
                }
            }

            // Update
            if (_dragging && Input.GetMouseButton(2))
            {
                if (RaycastGround(out var hitNow))
                {
                    // Keep the original anchor under the cursor by offsetting camera
                    var delta = _dragAnchorWorld - hitNow;

                    // Desired camera position to maintain anchor; Y stays fixed.
                    var desired = new Vector3(
                        _dragStartCamPos.x + delta.x,
                        _currentHeight,
                        _dragStartCamPos.z + delta.z
                    );

                    // Clamp once on the desired *target*, not mid-calc.
                    _dragTargetPos = ClampPosition(desired);

                    // Smooth follow to kill micro jitter
                    var t = 1f - Mathf.Exp(-DragLerpSpeed * Time.unscaledDeltaTime);
                    transform.position = Vector3.Lerp(transform.position, _dragTargetPos, t);
                }
            }

            // End
            if (_dragging && Input.GetMouseButtonUp(2))
            {
                // Snap to final clamped target to avoid a last-frame micro drift
                transform.position = _dragTargetPos;
                _dragging = false;
            }
        }

        // Utility: is cursor inside the game view (in pixels)?
        private static bool IsMouseOverGameWindow()
        {
            var m = Input.mousePosition;
            return m.x >= 0f && m.x < Screen.width && m.y >= 0f && m.y < Screen.height;
        }

        private static bool IsShiftHeld()
        {
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }

        private static bool IsInputFieldFocused()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null) return false;
            return selected.GetComponent<TMP_InputField>() != null || selected.GetComponent<InputField>() != null;
        }

        // Clamp helper used by drag and general clamping
        private Vector3 ClampPosition(Vector3 p)
        {
            if (!_map) return p;

            var mapCenter = _map.transform.position;
            var half = _map.transform.localScale.x * 0.5f;

            var minX = mapCenter.x - half - BoundaryPadding;
            var maxX = mapCenter.x + half + BoundaryPadding;
            var minZ = mapCenter.z - half - BoundaryPadding;
            var maxZ = mapCenter.z + half + BoundaryPadding;

            p.x = Mathf.Clamp(p.x, minX, maxX);
            p.z = Mathf.Clamp(p.z, minZ, maxZ);
            p.y = Mathf.Clamp(p.y, MinHeight, MaxHeight);
            return p;
        }

        private bool RaycastGround(out Vector3 hitPoint)
        {
            var ray = _cam.ScreenPointToRay(Input.mousePosition);
            if (_groundPlane.Raycast(ray, out var dist))
            {
                hitPoint = ray.GetPoint(dist);
                return true;
            }

            hitPoint = default;
            return false;
        }

        #endregion

        #region Fit & Center APIs

        public void RecomputeMaxHeightFromMap()
        {
            if (_map == null) return;

            var fitHeight = ComputeFitHeight();
            MaxHeight = Mathf.Max(_maxHeightOriginal * 2f, fitHeight * Mathf.Max(1f, MaxHeightFitMultiplier));
            _currentHeight = Mathf.Clamp(_currentHeight, MinHeight, MaxHeight);
            _targetHeight = Mathf.Clamp(_targetHeight, MinHeight, MaxHeight);
        }

        public void CenterOnMap()
        {
            if (_map == null) return;
            var c = _map.transform.position;
            transform.position = new Vector3(c.x, _currentHeight, c.z);
            _targetHeight = _currentHeight;
        }

        public void CenterAndZoomToFit(float extraPadding = 0f, bool snap = true)
        {
            if (_map == null) return;

            RecomputeMaxHeightFromMap();

            var fitHeight = ComputeFitHeight(extraPadding);
            var c = _map.transform.position;
            var pos = transform.position;
            pos.x = c.x;
            pos.z = c.z;

            if (snap)
            {
                _currentHeight = Mathf.Clamp(fitHeight, MinHeight, MaxHeight);
                _targetHeight = _currentHeight;
                pos.y = _currentHeight;
                transform.position = pos;

                if (_map) _map.HandleCameraZoom();
            }
            else
            {
                _targetHeight = Mathf.Clamp(fitHeight, MinHeight, MaxHeight);
                pos.y = _currentHeight;
                transform.position = pos;
            }

            ClampToWorldImmediate();
        }

        private float ComputeFitHeight(float extraPadding = 0f)
        {
            var half = (_map != null ? _map.transform.localScale.x * 0.5f : 0f) + BoundaryPadding + extraPadding;
            var tan = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var needHVert = half / Mathf.Max(1e-4f, tan);
            var needHHorz = half / Mathf.Max(1e-4f, tan * Mathf.Max(1e-4f, _cam.aspect));
            var fit = Mathf.Max(needHVert, needHHorz);
            return fit;
        }

        #endregion

        #region Helpers

        private void ClampToWorldImmediate()
        {
            if (!_map) return;

            var mapCenter = _map.transform.position;
            var half = _map.transform.localScale.x * 0.5f;

            var minX = mapCenter.x - half - BoundaryPadding;
            var maxX = mapCenter.x + half + BoundaryPadding;
            var minZ = mapCenter.z - half - BoundaryPadding;
            var maxZ = mapCenter.z + half + BoundaryPadding;

            var p = transform.position;
            p.x = Mathf.Clamp(p.x, minX, maxX);
            p.z = Mathf.Clamp(p.z, minZ, maxZ);
            p.y = Mathf.Clamp(p.y, MinHeight, MaxHeight);
            transform.position = p;
        }

        #endregion
    }
}