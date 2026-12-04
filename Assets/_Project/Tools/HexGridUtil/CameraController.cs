using UnityEngine;
using UnityEngine.EventSystems;

namespace HexGridUtil
{
    public class CameraController : MonoBehaviour
    {
        float rotationalVelocity;
        Vector3 translationalVelocity;
        float zoomVelocity;

        float translationGain = 100f;
        float rotationalGain = 100f;
        float zoomGain = 1f;

        float translationDamping = 0.50f;
        float rotationDamping = 0.85f;
        float zoomDamping = 0.85f;

        float minAngle = 45f;
        float maxAngle = 85f;

        float minCameraHeight = 10f;
        float maxCameraHeight = 1600f;
        private float defaultPositionY;
        private Vector3 defaultForward;
        private Vector3 defaultPositionOffset;

        float Angle(float height)
        {
            return Mathf.Lerp(minAngle, maxAngle, (height - minCameraHeight) / maxCameraHeight);
        }

        private void Awake()
        {
            var screenCenter = new Vector3(0.5f, 0.5f, 0f);
            Ray ray = Camera.main.ViewportPointToRay(screenCenter);
            float enter = 0.0f;
            if (Grid.Shared.plane.Raycast(ray, out enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                this.defaultPositionOffset = this.transform.position - hitPoint;
            }

            this.defaultPositionY = this.transform.position.y;
            this.defaultForward = this.transform.forward;
        }

        protected void OnEnable()
        {
            GameInputManager.shared.Register(HandleInput);
        }

        protected void OnDisable()
        {
            if (GameInputManager.shared != null)
            {
                GameInputManager.shared.Unregister(HandleInput);
            }
        }

        bool HandleInput()
        {
            HandleMouseInput();
            return false;
        }

        Vector3 inputToCameraTranslation(Vector2 translationInput)
        {
            var translation = new Vector3(translationInput.x, 0, translationInput.y) * translationGain;
            var rotation = transform.localRotation.eulerAngles;
            return Quaternion.AngleAxis(rotation.y, Vector3.up) * translation;
        }

        bool HandleMouseInput()
        {
            if (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.C))
            {
                float inputValue = 0;

                if (Input.GetKey(KeyCode.Z))
                {
                    inputValue = -1;
                }

                if (Input.GetKey(KeyCode.C))
                {
                    inputValue = 1;
                }

                rotationalVelocity = inputValue * rotationalGain;
            }

            if (Input.GetKeyDown(KeyCode.X))
            {
                rotationalVelocity = 0;

                var screenCenter = new Vector3(0.5f, 0.5f, 0f);
                Ray ray = Camera.main.ViewportPointToRay(screenCenter);
                float enter = 0.0f;
                if (Grid.Shared.plane.Raycast(ray, out enter))
                {
                    Vector3 hitPoint = ray.GetPoint(enter);
                    transform.RotateAround(hitPoint, Vector3.up, -this.transform.localEulerAngles.y);
                }
            }

            if (Input.GetAxis("Horizontal") != 0 || Input.GetAxis("Vertical") != 0)
            {
                translationalVelocity = inputToCameraTranslation(new Vector2(Input.GetAxis("Horizontal") * 2f * Time.deltaTime, Input.GetAxis("Vertical") * 2f * Time.deltaTime)) / Time.deltaTime;
            }

            if (Input.mouseScrollDelta.y != 0 &&
                !Input.GetKey(KeyCode.LeftAlt) &&
                !Input.GetKey(KeyCode.RightAlt) &&
                !EventSystem.current.IsPointerOverGameObject())
            {
                zoomVelocity = Input.mouseScrollDelta.y * zoomGain * transform.position.y;
            }

            return false;
        }

        void UpdateCameraTransform()
        {

            //Update rotation
            var screenCenter = new Vector3(0.5f, 0.5f, 0f);
            Ray ray = Camera.main.ViewportPointToRay(screenCenter);
            float enter = 0.0f;
            if (Grid.Shared.plane.Raycast(ray, out enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                transform.RotateAround(hitPoint, Vector3.up, rotationalVelocity * Time.deltaTime);
            }

            //Update translation
            transform.position += translationalVelocity * Time.deltaTime;

            //Update zoom
            var newZoomPosition = transform.position + transform.forward * zoomVelocity * Time.deltaTime;
            if (newZoomPosition.y > minCameraHeight && newZoomPosition.y < maxCameraHeight)
            {
                transform.position = newZoomPosition;
                var p = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                var c = Vector3.Cross(p, transform.forward);
                transform.forward = Quaternion.AngleAxis(Angle(newZoomPosition.y), c) * p;
            }

            // Update Velocities
            if (Mathf.Abs(rotationalVelocity) < 20f)
            {
                rotationalVelocity = 0;
            }
            rotationalVelocity *= rotationDamping;
            translationalVelocity *= translationDamping;
            zoomVelocity *= zoomDamping;
        }

        void LateUpdate()
        {
            // Always update camera irrespective of whether or not there was input
            UpdateCameraTransform();
        }
    }

}