using System;
using BitCraft;
using Sappy;
using UnityEngine;

public class MinimapRotation : MonoBehaviour
{
    private static SapStem<float> OnRotateStem { get; } = new();
    public static SapTargets<float> OnRotate => OnRotateStem.Targets;

    private Transform MainCamera { get; set; }

    private static float _rotation;
    public static float Rotation
    {
        get => _rotation;
        private set
        {
            if (Mathf.Approximately(_rotation, value)) return;
            _rotation = value;
            OnRotateStem.Send(value);
        }
    }

    private static MinimapRotation Instance { get; set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        MainCamera = CameraController.Instance.Camera.transform;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
    }

    private void LateUpdate()
    {
        Rotation = UserPrefs.LockMinimap ? 0f : MainCamera.eulerAngles.y;
    }
}