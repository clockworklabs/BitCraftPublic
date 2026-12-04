using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using BitCraft.Spacetime;
using BitCraft;

public class WorldBuildUI : MonoBehaviour
{
    private BuildingDesc _building;

    private HexCoordinates _buildPosition;

    // using non-existing hex direction 12 for index of center marker
    private HexDirection _centerIdx = (HexDirection)12;

    private ClickAndDragRecognizer _clickAndDrag;
    private TouchAndDragRecognizer _touchAndDrag;

    private HexDirection _direction;

    private bool _dragging;
    private HexCoordinates _dragStartCoords;

    private BuildingState _existingBuilding;

    private Camera _mainCamera;
    public Action OnCancel;
    public Action<HexCoordinates, HexDirection> OnFinish;

    private readonly List<BuildingState> _proposedBuildingStates = new List<BuildingState>();
    public RotateBuildingPanel rotateBuildingPanelPrefab;

    // TODO: Used to prevent clicking through rotate canvas, there should be a better way...
    public Canvas rotateBuildingCanvas;
    private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();
    private readonly PointerEventData _pointerData = new PointerEventData(EventSystem.current);

    private int _collidersLayerMask;

    private bool HandleDrag()
    {
        var handled = _touchAndDrag.Handle();
        return _clickAndDrag.Handle() || handled;
    }

    private void OnDestroy()
    {
        if (GameInputManager.Shared)
        {
            GameInputManager.Shared.Unregister(HandleDrag);
        }
    }

    public void SetLocation(HexCoordinates target)
    {
        //This is using old GameState system and, since this script doesn't seem to be used in current iteration of the game and porting it is non-trivial, I'm commenting this method out

        //var vem = MainSceneController.Shared.VisibleEntityManager;
        //
        //vem.PseudoDeletedBuildingStates.Clear();
        //vem.PseudoBuildingStates.Remove(0);
        //
        //var buildingState = new BuildingState
        //{
        //    Id = 0,
        //    BuildingDescriptionId = _building.Id,
        //    DirectionIndex = (int)_direction
        //};
        //buildingState.Coordinates = target;
        //_proposedBuildingStates.Add(buildingState);
        //vem.PseudoBuildingStates.Add(buildingState.Id, buildingState);
        //
        //if (_existingBuilding != null)
        //{
        //    vem.PseudoDeletedBuildingStates.Add(_existingBuilding.Id);
        //}
        //
        //vem.UpdateVisibleBuildings();
        //var feature = vem.Buildings[buildingState.Id];
        //var rotateBuildingPanel = Instantiate(rotateBuildingPanelPrefab, feature.Canvas.transform, false);
        //feature.Canvas.gameObject.SetActive(true);
        //rotateBuildingCanvas = feature.Canvas;
        //rotateBuildingPanel.rotateRightButton.onClick.AddListener(() =>
        //{
        //    OnRotate(-1);
        //});
        //rotateBuildingPanel.rotateLeftButton.onClick.AddListener(() =>
        //{
        //    OnRotate(1);
        //});
        //_buildPosition = target;
    }

    private void OnRotate(int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            _direction = _direction.NextFlat();
        }

        for (var i = 0; i > steps; i--)
        {
            _direction = _direction.PreviousFlat();
        }

        SetLocation(_buildPosition);
    }
}