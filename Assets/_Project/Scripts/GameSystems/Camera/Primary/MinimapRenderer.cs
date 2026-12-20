using System;
using System.Collections;
using BitCraft.UI.Randy;
using Roots.Utils;
using Sappy;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BitCraft
{
    public struct MinimapTextureData
    {
        public Vector2 center;
        public RenderTexture texture;
    }

    public partial class MinimapRenderer : MonoBehaviour
    {
        public const float Size = MinimapRadius.MaxRadius * 4;
        private const float CameraOrthographicSize = Size * 0.5f;
        private const float RefreshDistance = CameraOrthographicSize - MinimapRadius.MaxRadius;
        private const float RefreshDistanceSquared = RefreshDistance * RefreshDistance;

        private static SapStem<MinimapTextureData> OnSnapshotStem { get; } = new();
        public static SapTargets<MinimapTextureData> OnSnapshot => OnSnapshotStem.Targets;

        [SerializeField] private Camera _camera;
        private Camera Camera => _camera;

        private static MinimapRenderer Instance { get; set; }

        private static RenderTexture Output { get; set; }

        public static MinimapTextureData Snapshot => new()
        {
            center = Center,
            texture = Output,
        };

        private GlobalWorldMapRenderer _mapRenderer;
        private GlobalWorldMapRenderer MapRenderer
        {
            set
            {
                if (_mapRenderer == value) return;

                if (_mapRenderer != null)
                {
                    _mapRenderer.OnTerrainTextureUpdate -= TakeSnapshot;
                }

                _mapRenderer = value;

                if (value != null)
                {
                    value.OnTerrainTextureUpdate += TakeSnapshot;
                }
            }
        }

        private Player _localPlayer;
        private Player LocalPlayer
        {
            get => _localPlayer;
            set
            {
                if (ReferenceEquals(_localPlayer, value)) return;

                if (_localPlayer != null)
                {
                    _localPlayer.PlayerMoved.Remove(Sappy.OnPlayerMovement);
                }

                _localPlayer = value;

                if (value != null)
                {
                    value.PlayerMoved.Add(Sappy.OnPlayerMovement);
                }
            }
        }

        private static Vector2 Center { get; set; }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(this);
                return;
            }

            const float MinimapSizeInUI = 475;
            const float MaxImageSizeInUI = (Size / (MinimapRadius.MinRadius * 2)) * MinimapSizeInUI;
            const float UIResolution = 2160;

            // Capped: at 1440p and above the formula asks for 3800-5700 px, and every snapshot renders
            // the whole camera stack at that size.
            const int MaxTextureSize = 2048;
            var textureSize = Mathf.Min(Mathf.CeilToInt(MaxImageSizeInUI * (Screen.height / UIResolution)), MaxTextureSize);

            Output = new RenderTexture(textureSize, textureSize, 0);

            if (Camera == null)
            {
                var value = GetComponent<Camera>();
                if (value == null)
                {
                    value = gameObject.AddComponent<Camera>();
                }

                _camera = value;
            }

            Camera.orthographic = true;
            Camera.aspect = 1;
            Camera.nearClipPlane = 25;
            Camera.farClipPlane = 125;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.cullingMask = CameraController.Instance.MapMask;
            Camera.targetTexture = Output;
            Camera.orthographicSize = CameraOrthographicSize;
            Camera.backgroundColor = CameraController.Instance.Camera.backgroundColor;
            // The snapshot needs only the opaque map layer. Skipping post-processing (no volumes apply
            // anyway), HDR and the depth and opaque copies stops each snapshot from allocating a full
            // set of extra render targets at minimap size.
            var uac = Camera.GetUniversalAdditionalCameraData();
            uac.renderPostProcessing = false;
            uac.volumeLayerMask = 0;
            uac.requiresDepthOption = CameraOverrideOption.Off;
            uac.requiresColorOption = CameraOverrideOption.Off;
            uac.antialiasing = AntialiasingMode.None;
            Camera.allowHDR = false;
            Camera.allowMSAA = false;
            Camera.enabled = false;

            transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);

            GameInitializer.OnLoadingScreenEnd += Init;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;

            if (Output != null)
            {
                Output.Release();
                Destroy(Output);
            }

            MapRenderer = null;
            LocalPlayer = null;

            Instance = null;
        }

        private void Init()
        {
            MapRenderer = GlobalWorldMapRenderer.Instance;
            LocalPlayer = Player.Local;
            OnPlayerMovement(true);
            TakeSnapshot();
        }

        private void TakeSnapshot()
        {
            gameObject.SetActive(true);

            StartCoroutine(TakeSnapshotCoroutine());
        }
        private IEnumerator TakeSnapshotCoroutine()
        {
            yield return new WaitForEndOfFrame();

            transform.position = Center.sX0Y() + Vector3.up * 100;
            Camera.Render();

            OnSnapshotStem.Send(Snapshot);

            gameObject.SetActive(false);
        }

        [SapTarget]
        private void OnPlayerMovement() => OnPlayerMovement(false);
        private void OnPlayerMovement(bool initialization)
        {
            // Is null after re-logging
            if (LocalPlayer == null)
            {
                return;
            }

            var value = LocalPlayer.transform.position.sXZ();

            if (initialization)
            {
                Center = value;
                return;
            }

            var deltaSquared = (value - Center).sqrMagnitude;

            if (deltaSquared < RefreshDistanceSquared) return;

            Center = value;
            TakeSnapshot();
        }




        // // TODO: We should probably do something else
        // #region MinimapRenderTexture
        // private GameObject _minimapCameraGO;
        // private GameObject MinimapCameraGO {
        //     get
        //     {
        //         if (_minimapCameraGO == null)
        //         {
        //             _minimapCameraGO = new GameObject("MinimapCamera");
        //             _minimapCameraGO.SetActive(false);
        //         }
        //         return _minimapCameraGO;
        //     }
        // }
        // private Transform _minimapCameraTransform;
        // private Transform MinimapCameraTransform {
        //     get
        //     {
        //         if (_minimapCameraTransform == null)
        //         {
        //             _minimapCameraTransform = MinimapCameraGO.transform;
        //             _minimapCameraTransform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        //         }
        //         return _minimapCameraTransform;
        //     }
        // }
        // private Camera _minimapCamera;
        // private Camera MinimapCamera {
        //     get
        //     {
        //         if (_minimapCamera == null)
        //         {
        //             var value = MinimapCameraGO.GetComponent<Camera>();
        //             if (value == null)
        //             {
        //                 value = MinimapCameraGO.AddComponent<Camera>();
        //             }
        //             value.orthographic = true;
        //             value.aspect = 1;
        //             value.nearClipPlane = 25;
        //             value.farClipPlane = 150;
        //             value.clearFlags = CameraClearFlags.SolidColor;
        //             value.cullingMask = CameraController.Instance.MapMask;
        //             value.targetTexture = Output;
        //             value.enabled = false;
        //             var uac = value.GetUniversalAdditionalCameraData();
        //             uac.renderPostProcessing = true;
        //             uac.volumeLayerMask = 0;
        //             _minimapCamera = value;
        //         }
        //         return _minimapCamera;
        //     }
        // }
        // private RenderTexture _output;
        // public RenderTexture Output {
        //     get
        //     {
        //         if (_output == null)
        //         {
        //             _output = new RenderTexture(4320, 4320, 24, RenderTextureFormat.ARGB32);
        //         }
        //         return _output;
        //     }
        // }
        //
        // public void UpdateOutput() => StartCoroutine(RenderMapToTexture());
        //
        // private IEnumerator RenderMapToTexture()
        // {
        //     yield return new WaitForEndOfFrame();
        //     
        //     MinimapCameraTransform.localPosition = transform.position + Vector3.up * 100;
        //     MinimapCamera.orthographicSize = transform.localScale.x * 0.5f;
        //     MinimapCamera.targetTexture = Output;
        //     MinimapCamera.Render();
        // }
        // #endregion
    }
}