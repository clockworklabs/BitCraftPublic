using BitCraft.GameSystems.AssetManagement;
using System;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public class PlaceCampsiteUI : MonoBehaviour
{
    public event Action<HexCoordinates, bool> Selected;

    [SerializeField]
    private Color valid;
    private Color Valid => valid;

    [SerializeField]
    private Color invalid;
    private Color Invalid => invalid;

    private ClickAndDragRecognizer ClickAndDrag { get; } = new ClickAndDragRecognizer();
    private TouchAndDragRecognizer TouchAndDrag { get; } = new TouchAndDragRecognizer();

    private GameObject CampsiteDirt { get; set; }
    private HexCoordinates Center { get; set; }
    private bool Dragging { get; set; }
    private Material DirtMaterial { get; set; }

    private void OnSelected(HexCoordinates coordinates, bool valid)
    {
        Selected?.Invoke(coordinates, valid);
    }

    private Camera MainCamera { get; set; }

    private HexCoordinates NearestCorner(HexCoordinates coordinates)
    {
        if (coordinates.IsCenter())
        {
            return coordinates.Neighbor(HexDirectionExtensions.Pointy[0]);
        }

        var center = coordinates.Scale(1 / 3f).Scale(3);
        var d = center.DirectionOfNeighbor(coordinates).Value;
        return coordinates.Neighbor(d.NextFlat());
    }

    public void Init(int itemId, HexCoordinates start, Camera mainCamera)
    {
        ClickAndDrag.OnBegan = OnClickAndDragBegan;
        ClickAndDrag.OnUpdated = OnClickAndDragUpdated;
        ClickAndDrag.OnEnded = OnClickAndDragEnded;

        TouchAndDrag.OnBegan = OnTouchAndDragBegan;
        TouchAndDrag.OnUpdated = OnTouchAndDragUpdated;
        TouchAndDrag.OnEnded = OnTouchAndDragEnded;

        GameInputManager.Shared.Register(HandleDrag, 10);

        MainCamera = mainCamera;

        if (start.IsCorner())
        {
            Center = start;
        }
        else
        {
            Center = NearestCorner(start);
        }

        CampsiteDirt = Instantiate(ItemAssetManager.GetModel(itemId), transform);
        DirtMaterial = CampsiteDirt.GetComponentInChildren<MeshRenderer>().material;
        UpdateLocation();
    }

    private bool HandleDrag()
    {
        return TouchAndDrag.Handle() || ClickAndDrag.Handle();
    }

    private void OnDestroy()
    {
        if (GameInputManager.Shared)
        {
            GameInputManager.Shared.Unregister(HandleDrag);
        }
    }

    private void OnClickAndDragBegan(Vector3 mousePosition)
    {
        OnDragBegan(mousePosition);
    }

    private void OnClickAndDragUpdated(Vector3 mousePosition)
    {
        OnDragUpdated(mousePosition);
    }

    private void OnClickAndDragEnded(Vector3 mousePosition)
    {
        OnDragEnded();
    }

    private void OnTouchAndDragBegan(Touch touch)
    {
        OnDragBegan(touch.position);
    }

    private void OnTouchAndDragUpdated(Touch touch)
    {
        OnDragUpdated(touch.position);
    }

    private void OnTouchAndDragEnded()
    {
        OnDragEnded();
    }

    private void OnDragBegan(Vector3 screenPosition)
    {
        var position = screenPosition;
        var inputRay = MainCamera.ScreenPointToRay(position);

        if (MainSceneController.Shared.Raycast(inputRay, out var result))
        {
            var target = HexCoordinates.FromPosition(result.HitPoint, Dimensions.CurrentDimensionId);
            if (target.DistanceTo(Center) <= 3)
            {
                Dragging = true;
            }
        }
    }

    private void OnDragUpdated(Vector3 screenPosition)
    {
        if (!Dragging)
        {
            return;
        }

        var position = screenPosition;
        var inputRay = MainCamera.ScreenPointToRay(position);
        if (MainSceneController.Shared.Raycast(inputRay, out var result))
        {
            var target = HexCoordinates.FromPosition(result.HitPoint, Dimensions.CurrentDimensionId);
            if (!Center.Equals(target) && target.IsCorner())
            {
                Center = target;
                UpdateLocation();
            }
        }
    }

    private void OnDragEnded()
    {
        Dragging = false;
    }

    private bool IsValidLocation(HexCoordinates target)
    {
        var terrainCoords = target.TerrainCoordinates();

        //All terrain cells must have the same elevation
        var elevation1 = TerrainChunks.GetElevation((LargeHexTile)terrainCoords.Item1);
        var elevation2 = TerrainChunks.GetElevation((LargeHexTile)terrainCoords.Item2);
        var elevation3 = TerrainChunks.GetElevation((LargeHexTile)terrainCoords.Item3);
        return elevation1 == elevation2 && elevation2 == elevation3;
    }

    public void UpdateLocation()
    {
        CampsiteDirt.transform.position = Center.ToCenterPosition(elevation: TerrainChunks.GetElevation((SmallHexTile)Center));
        if (Center.IsDownCorner())
        {
            CampsiteDirt.transform.rotation = Quaternion.Euler(0, 0, 0);
        }
        else
        {
            CampsiteDirt.transform.rotation = Quaternion.Euler(0, 60, 0);
        }

        if (IsValidLocation(Center))
        {
            DirtMaterial.color = Valid;
            OnSelected(Center, true);
        }
        else
        {
            DirtMaterial.color = Invalid;
            OnSelected(Center, false);
        }
    }
}