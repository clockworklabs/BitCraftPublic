using UnityEngine;

public class BillboardingLabel : MonoBehaviour
{
    private Camera _cameraController;
    private Canvas _canvas;
    private MeshRenderer _meshRenderer;

    private void Awake()
    {
        _meshRenderer = GetComponentInChildren<MeshRenderer>();
        _canvas = GetComponentInChildren<Canvas>();
        _cameraController = Camera.main;
    }

    private bool ShouldUpdate()
    {
        if (_cameraController == null)
        {
            return false;
        }

        if (Vector3.Distance(transform.position, _cameraController.transform.position) > 150)
        {
            if (_meshRenderer)
            {
                if (_meshRenderer.enabled)
                {
                    _meshRenderer.enabled = false;
                }
            }
            else if (_canvas)
            {
                if (_canvas.enabled)
                {
                    _canvas.enabled = false;
                }
            }

            return false;
        }

        if (_meshRenderer)
        {
            if (!_meshRenderer.enabled)
            {
                _meshRenderer.enabled = true;
            }
        }
        else if (_canvas)
        {
            if (!_canvas.enabled)
            {
                _canvas.enabled = true;
            }
        }

        if (_cameraController.transform.forward == -transform.forward)
        {
            return false;
        }

        return true;
    }

    private void LateUpdate()
    {
        if (ShouldUpdate())
        {
            var plane = new Plane(_cameraController.transform.forward, _cameraController.transform.position);
            var lookAt = plane.ClosestPointOnPlane(transform.position);
            transform.LookAt(-(lookAt - transform.position) + transform.position);
        }
    }
}