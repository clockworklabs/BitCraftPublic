using UnityEngine;

namespace BitCraft.UI.Randy
{
    public abstract class Preview : MonoBehaviour
    {
        [SerializeField]
        private Camera _camera;
        private Camera Camera => _camera;

        private bool HasRenderTexture { get; set; }
        public RenderTexture RenderTexture { get; set; }
        
        private Vector3 CameraDefaultPosition { get; set; }
        private Vector3 CameraLookAt { get; set; }
        
        private Vector2Int TextureSize { get; set; }
        
        private bool RenderEveryFrame { get; set; }
        
        private float DegreesPerSecond { get; set; }

        protected void Init(Vector3 cameraPosition, Vector3 cameraLookAt, Vector2Int textureSize, bool renderEveryFrame)
        {
            gameObject.SetActive(true);
            
            Camera.forceIntoRenderTexture = true;
            Camera.gameObject.SetActive(false);
            CameraDefaultPosition = cameraPosition;
            CameraLookAt = cameraLookAt;
            ResetCameraToDefaultPosition();

            TextureSize = textureSize;
            
            RenderEveryFrame = renderEveryFrame;

            DegreesPerSecond = 0;
        }
        
        public void StartOrbitingLeft(float degreesPerSecond) => StartOrbiting(-degreesPerSecond);
        public void StartOrbitingRight(float degreesPerSecond) => StartOrbiting(degreesPerSecond);
        public void StartOrbiting(float degreesPerSecond) => DegreesPerSecond = degreesPerSecond;
        public void StopOrbiting() => DegreesPerSecond = 0;

        public void OrbitLeft(float degrees) => Orbit(-degrees);
        public void OrbitRight(float degrees) => Orbit(degrees);

        public void Orbit(float degrees)
        {
            var cameraTransform = Camera.transform;
            cameraTransform.RotateAround(CameraLookAt, Vector3.up, degrees);
        }

        public void ResetCameraToDefaultPosition()
        {
            var cameraTransform = Camera.transform;
            cameraTransform.localPosition = CameraDefaultPosition;
            cameraTransform.LookAt(transform.position + CameraLookAt, Vector3.up);
        }

        private void Update()
        {
            if (!Mathf.Approximately(DegreesPerSecond, 0))
            {
                Orbit(DegreesPerSecond * Time.deltaTime);
                Render();
            } else if (RenderEveryFrame)
            {
                Render();
            }
        }

        protected void Render()
        {
            GuaranteeRenderTexture();
            Camera.Render();
        }
        
        private void GuaranteeRenderTexture()
        {
            if (!HasRenderTexture || RenderTexture.width != TextureSize.x || RenderTexture.height != TextureSize.y)
            {
                if (HasRenderTexture)
                {
                    Destroy(RenderTexture);
                }

                if (TextureSize.x > 0 && TextureSize.y > 0)
                {
                    HasRenderTexture = true;
                    RenderTexture = new RenderTexture(TextureSize.x, TextureSize.y, 0);
                }
                else
                {
                    HasRenderTexture = false;
                    RenderTexture = null;
                }
                Camera.targetTexture = RenderTexture;
            }
        }
    }
}