using System;
using System.Collections.Generic;
using BitCraft;
using UnityEngine;
using BitCraft.Spacetime;
using System.Threading.Tasks;

public class WorldMap : MonoBehaviour
{
    public void SetActive(bool active) { }

    public void Refresh() { }

    [SerializeField]
    private GlobalWorldMapRenderer _globalWorldMapRenderer;

    private MapOverlayEmpires _empireOverlay;

    private void Awake()
    {
        GameInitializer.OnDisconnectToTitleScreen += OnDisconnectToTitleScreen;
        CameraController.Instance.OnMap += OnMapToggled;
    }

    private void OnDestroy()
    {
        GameInitializer.OnDisconnectToTitleScreen -= OnDisconnectToTitleScreen;
        if (CameraController.Instance != null)
        {
            CameraController.Instance.OnMap -= OnMapToggled;
            CameraController.Instance.OnZoomed -= OnCameraZoomed;
        }
        GlobalWorldMapDownloader.Stop();
        // The renderer unparents itself in Awake, so it must be destroyed explicitly.
        if (_globalWorldMapRenderer != null)
        {
            Destroy(_globalWorldMapRenderer.gameObject);
        }
    }

    public void Init()
    {
        InitGlobalWorldMap();
        GlobalWorldMapDownloader.Init();
    }

    public void InitGlobalWorldMap()
    {
        _globalWorldMapRenderer.Init();
        UpdateGlobalWorldMapRendererTransform();
        _globalWorldMapRenderer.RefreshResourceMapVisibility();
    }

    private void OnMapToggled(bool onMap)
    {
        //make sure explored map is visible when returning to world map
        if (!onMap)
        {
            CameraController.Instance.OnZoomed -= OnCameraZoomed;
        }
        else
        {
            CameraController.Instance.OnZoomed += OnCameraZoomed;
        }

        _globalWorldMapRenderer.HandleCameraZoom();
    }

    private void OnCameraZoomed()
    {
        _globalWorldMapRenderer.HandleCameraZoom();
    }

    private void OnDisconnectToTitleScreen()
    {
        GlobalWorldMapDownloader.Stop();
        Destroy(this.gameObject);
    }

    public async Task AddOrUpdateWorldMap_Terrain(GlobalTerrainMapData terrainData)
    {
        await _globalWorldMapRenderer.UpdateTerrainMapData(terrainData);
    }

    public async Task AddOrUpdateWorldMap_Resource(GlobalResourceMapData resourceMapData)
    {
        await _globalWorldMapRenderer.UpdateResourceMapData(resourceMapData);
    }

    public async Task<bool> AddOrUpdateWorldMap_Empire(GlobalEmpireMapData empireMapData)
    {
        return await _globalWorldMapRenderer.UpdateEmpireMapData(empireMapData);
    }

    public void UpdateGlobalWorldMapRendererTransform()
    {
        _globalWorldMapRenderer.UpdateTransform();
    }
}
