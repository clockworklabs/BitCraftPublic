using BitCraft.UI;
using UnityEngine;

public class ClickIndicator : MonoBehaviour
{
    private GameObject _child;
    private ParticleSystem _particleSystem;

    private void Awake()
    {
        _child = transform.GetChild(0).gameObject;
        MainSceneController.Shared.CameraController.OnShowMapChanged += OnMapChange;
        _particleSystem = GetComponentInChildren<ParticleSystem>();
    }

    private void OnDestroy()
    {
        MainSceneController.Shared.CameraController.OnShowMapChanged -= OnMapChange;
    }

    private void OnMapChange(bool displaying, bool transitioning)
    {
        _child.SetActive(!displaying);
    }

    public void EmitOnce()
    {
        _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        _particleSystem.Play(true);
    }
}