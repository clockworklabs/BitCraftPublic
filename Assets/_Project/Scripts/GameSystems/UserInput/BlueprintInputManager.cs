#if !BITCRAFT_PRODUCTION
#define ENABLE_BLUEPRINTS
#endif

using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft;
using C5;
using UnityEngine;

public class BlueprintInputManager : MonoBehaviour
{
#if ENABLE_BLUEPRINTS
    enum InputMode
    {
        None,
        CreateBlueprint,
        PlaceBlueprint,
    }

    private InputMode CurrentMode;

    private Camera _Camera;
    private BlueprintManager.BlueprintSettings Settings = BlueprintManager.BlueprintSettings.Default;



    private void Start()
    {
        _Camera = MainSceneController.Shared.Camera;
        GameInputManager.Shared.Register(HandleInput, 10000);
    }



    #region General
    private void SetMode(InputMode mode)
    {
        if (CurrentMode == mode)
        {
            return;
        }

        CurrentMode = mode;
        ClearPreview();
        CloseDialogs();

        if (CurrentMode != InputMode.None)
        {
            HotkeysActions.BasicControls.Disable();
            HotkeysActions.Hotkeys.Disable(); //Disable hotkeys so typing stuff doesn't open inventory and such
            CameraController.Instance.GoToWorld(); //Exit map view
        }
        else
        {
            HotkeysActions.BasicControls.Enable(); //Re-enable baisc controls
            HotkeysActions.Hotkeys.Enable(); //Re-enable hotkeys
        }

        if (mode == InputMode.CreateBlueprint)
        {
            SelectedCorner = BlueprintBuilder.CornerCount() - 1;
            CurrentlyMovingCorner = -1;
            UpdatePreview_CreateBlueprint();
        }
        else if (mode == InputMode.PlaceBlueprint)
        {
            if (BlueprintBeingPlaced == null)
            {
                OpenLoadFileDialog();
            }
            else
            {
                UpdatePreview_PlaceBlueprint();
            }
        }
    }

    public void SetModeCreateBlueprint()
    {
        SetMode(InputMode.CreateBlueprint);
    }

    public void SetModePlaceBlueprint()
    {
        SetMode(InputMode.PlaceBlueprint);
    }

    #region Input
    private Vector3 PrevMousePosition;
    private Vector3 MouseDownPosition;
    private bool HandleInput()
    {
        #region Global
        if (Input.GetKeyDown(KeyCode.F7))
        {
            SetMode(CurrentMode == InputMode.CreateBlueprint ? InputMode.None : InputMode.CreateBlueprint);
        }
        if (Input.GetKeyDown(KeyCode.F8))
        {
            BlueprintBeingPlaced = null;
            SetMode(CurrentMode == InputMode.PlaceBlueprint ? InputMode.None : InputMode.PlaceBlueprint);
        }

        if (CurrentMode == InputMode.None)
        {
            return false; //Don't consume input
        }
        #endregion



        #region Any blueprint mode
        //Help
        if (Input.GetKeyDown(KeyCode.H))
        {
            IsShowingHelp = !IsShowingHelp;
        }
        //Exit dialogs
        if (HasDialogOpen && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F)))
        {
            CloseDialogs();
        }
        //Exit
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetMode(InputMode.None);
            return true; //Consume input
        }
        if (Input.GetKeyDown(KeyCode.F9))
        {
            SetMode(InputMode.None);
            return true; //Consume input
        }
        #endregion


        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (!shift)
        {
            DesktopGestures.Instance.HandleInput(); //Camera zoom and pan
        }
        //DesktopGestures.Instance.PanRecognizer.Handle(); //Rotate camera

        FloatHexTile? cursor = CursorPos();

        switch (CurrentMode)
        {
            case InputMode.CreateBlueprint:
                HandleInput_CreateBlueprint(cursor, ctrl, shift);
                break;

            case InputMode.PlaceBlueprint:
                HandleInput_PlaceBlueprint(cursor, ctrl, shift);
                break;
        }

        PrevMousePosition = Input.mousePosition;

        return true; //Consume input
    }

    private FloatHexTile? CursorPos()
    {
        var inputRay = _Camera.ScreenPointToRay(Input.mousePosition);
        if (MainSceneController.Shared.Raycast(inputRay, out var result))
        {
            return FloatHexTile.FromPosition(result.HitPoint, Dimensions.CurrentDimensionId);
        }
        return null;
    }
    #endregion

    private void OnGUI()
    {
        InitGuiStyles();

        switch (CurrentMode)
        {
            case InputMode.None:
                //if (Player.Local != null)
                //{
                //    //Temp label for blueprint awareness
                //    int w = 160;
                //    int h = 44;
                //    int y = 20;
                //    GUI.Box(new Rect(0, y, w, h), ""); //Background
                //    GUI.Label(new Rect(0, y, w, h), "[F7] Create Blueprint\r\n[F8] Place Blueprint", GuiStyleHelp);
                //}
                break;

            case InputMode.CreateBlueprint:
                OnGUI_CreateBlueprint();
                break;

            case InputMode.PlaceBlueprint:
                OnGUI_PlaceBlueprint();
                break;

            default:
                throw new Exception("Unhandled mode: " + CurrentMode);
        }
    }

    #region Preview
    private static List<int> PreviewCornerDbgObjectIds = new List<int>();
    private static int PreviewSmallGridDbgObjectId;
    private static int PreviewLargeGridDbgObjectId;
    private static int PreviewCenterDbgObjectId;

    private void ClearPreview()
    {
        foreach (var corner in PreviewCornerDbgObjectIds)
        {
            Dbg.HideObject(corner);
        }
        PreviewCornerDbgObjectIds.Clear();
        if (PreviewSmallGridDbgObjectId != 0)
        {
            Dbg.HideObject(PreviewSmallGridDbgObjectId);
            PreviewSmallGridDbgObjectId = 0;
        }
        if (PreviewLargeGridDbgObjectId != 0)
        {
            Dbg.HideObject(PreviewLargeGridDbgObjectId);
            PreviewLargeGridDbgObjectId = 0;
        }
        if (PreviewCenterDbgObjectId != 0)
        {
            Dbg.HideObject(PreviewCenterDbgObjectId);
            PreviewCenterDbgObjectId = 0;
        }
    }
    #endregion
    #endregion



    #region CreateBlueprint
    private int SelectedCorner; //Index of corner after which new corners will be added
    private int CurrentlyMovingCorner; //Index of corner currently being drag-and-dropped
    private UndoRedoCollection<HistoryEntry> History = new UndoRedoCollection<HistoryEntry>(64);
    private BlueprintManager.Blueprint CopiedBlueprint;
    private bool WasCornerJustDeleted;
    private bool DidRmbOnCorner;

    private void HandleInput_CreateBlueprint(FloatHexTile? cursor, bool ctrl, bool shift)
    {
        if (HasDialogOpen)
        {
            return;
        }

        #region LMB
        if (Input.GetMouseButtonDown(0))
        {
            if (cursor.HasValue)
            {
                if (BlueprintBuilder.InsertCorner(SelectedCorner + 1, cursor.Value))
                {
                    SelectedCorner++;
                    CurrentlyMovingCorner = SelectedCorner;
                    AddActionToHistory(HistoryEntry.HistoryAction.Inserted, SelectedCorner, cursor.Value);
                    UpdatePreview_CreateBlueprint();
                }
                else
                {
                    ShowBlueprintError("Can't insert corner here - it creates an invalid polygon");
                }
            }
        }
        else if (Input.GetMouseButton(0) && CurrentlyMovingCorner != -1)
        {
            if (BlueprintBuilder.SetCorner(CurrentlyMovingCorner, cursor.Value))
            {
                SetLastActionPosition(cursor.Value);
                UpdatePreview_CreateBlueprint();
            }
            else
            {
                ShowBlueprintError("Can't move corner here - it creates an invalid polygon");
            }
        }
        else if (Input.GetMouseButtonUp(0))
        {
            CurrentlyMovingCorner = -1;
            WasCornerJustDeleted = false;
        }
        #endregion

        #region RMB
        if (Input.GetMouseButtonDown(1))
        {
            DidRmbOnCorner = false;
            if (cursor.HasValue)
            {
                var corners = BlueprintBuilder.GetCornerCopies();
                if (corners.Count > 0)
                {
                    var cursorTile = cursor.Value;
                    var minDistance = corners[0].DistanceTo(cursorTile);
                    var minDistanceIndex = 0;
                    for (int i = 1; i < corners.Count; i++)
                    {
                        var distance = corners[i].DistanceTo(cursorTile);
                        if (distance < minDistance)
                        {
                            minDistance = distance;
                            minDistanceIndex = i;
                        }
                    }
                    if (minDistance < 1f)
                    {
                        DidRmbOnCorner = true;
                        SelectedCorner = minDistanceIndex;
                        MouseDownPosition = Input.mousePosition;
                        UpdatePreview_CreateBlueprint();
                    }
                }
            }
        }
        else if (DidRmbOnCorner && Input.GetMouseButton(1) && cursor.HasValue)
        {
            if (CurrentlyMovingCorner != -1)
            {
                if (BlueprintBuilder.SetCorner(CurrentlyMovingCorner, cursor.Value))
                {
                    SetLastActionPosition(cursor.Value);
                    UpdatePreview_CreateBlueprint();
                }
                else
                {
                    ShowBlueprintError("Can't move corner here - it creates an invalid polygon");
                }
            }
            else if (!WasCornerJustDeleted && (Input.mousePosition - MouseDownPosition).sqrMagnitude > 100)
            {
                CurrentlyMovingCorner = SelectedCorner;
                AddActionToHistory(HistoryEntry.HistoryAction.Moved, SelectedCorner, BlueprintBuilder.GetCornerCopies()[SelectedCorner]);
            }
        }
        else if (Input.GetMouseButtonUp(1))
        {
            CurrentlyMovingCorner = -1;
            WasCornerJustDeleted = false;
        }
        #endregion

        #region Keyboard
        //Delete selected corner
        if (SelectedCorner >= 0 && (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)))
        {
            var pos = BlueprintBuilder.GetCornerCopies()[SelectedCorner];
            if (BlueprintBuilder.RemoveCorner(SelectedCorner))
            {
                AddActionToHistory(HistoryEntry.HistoryAction.Deleted, SelectedCorner, pos);
                SelectedCorner--;
                CurrentlyMovingCorner = -1;
                UpdatePreview_CreateBlueprint();
                WasCornerJustDeleted = true;
            }
            else
            {
                ShowBlueprintError("Can't delete this corner - remaining corners will create an invalid polygon");
            }
        }
        //Clear all corners
        if (ctrl && Input.GetKeyDown(KeyCode.Delete))
        {
            BlueprintBuilder.ClearCorners();
            BlueprintBuilder.CenterTile = null;
            ClearPreview();
            SelectedCorner = -1;
            CurrentlyMovingCorner = -1;
            History.Clear();
            Settings = BlueprintManager.BlueprintSettings.Default;
        }
        //Undo / Redo
        if (ctrl && Input.GetKeyDown(KeyCode.X))
        {
            if (!shift) //Undo
            {
                History.TryUndo();
                UpdatePreview_CreateBlueprint();
            }
            else //Redo
            {
                History.TryRedo();
                UpdatePreview_CreateBlueprint();
            }
        }
        //Copy
        if (ctrl && Input.GetKeyDown(KeyCode.C))
        {
            CopiedBlueprint = BlueprintBuilder.CreateBlueprint(Settings);
        }
        //Paste
        if (ctrl && Input.GetKeyDown(KeyCode.V))
        {
            if (CopiedBlueprint != null)
            {
                SetBlueprintBeingPlaced(CopiedBlueprint);
                SetMode(InputMode.PlaceBlueprint);
            }
            else
            {
                ShowBlueprintError("No blueprint copied");
            }
        }
        //Save
        if (ctrl && Input.GetKeyDown(KeyCode.S))
        {
            OpenSaveFileDialog();
        }
        //Set center tile
        if (Input.GetKeyDown(KeyCode.F))
        {
            BlueprintBuilder.CenterTile = Dbg.LargeTileAtMousePosition();
            UpdatePreview_CreateBlueprint();
        }
        //Blueprint filter
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            Settings.IncludeTerrain = !Settings.IncludeTerrain;
            UpdatePreview_CreateBlueprint();
        }
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            Settings.IncludeBuildings = !Settings.IncludeBuildings;
            UpdatePreview_CreateBlueprint();
        }
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            Settings.IncludeResources = !Settings.IncludeResources;
            UpdatePreview_CreateBlueprint();
        }
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            Settings.IncludePavement = !Settings.IncludePavement;
            UpdatePreview_CreateBlueprint();
        }
        #endregion
    }

    private void OnGUI_CreateBlueprint()
    {
        var w = Screen.width;
        var h = Screen.height;

        GUI.Box(new Rect(0, 0, w, 60), "");
        GUI.Label(new Rect(0, 0, w, 60), "Create Blueprint", GuiStyleTitle);

        OnGUI_DrawFilters(BlueprintManager.BlueprintSettings.Default);

        GUI.Label(new Rect(0, 0, w, h), $"{BlueprintBuilder.CornerCount()} corner(s)\r\nPress [H] for help", GuiStyleTopRightInfo);

        OnGUI_DrawBlueprintError();

        OnGUI_DrawHelpWindow();

        OnGUI_DrawSaveFileDialog();
    }

    private void AddActionToHistory(HistoryEntry.HistoryAction action, int cornerIndex, FloatHexTile pos)
    {
        History.Add(new HistoryEntry(action, cornerIndex, pos));
    }

    private void SetLastActionPosition(FloatHexTile pos)
    {
        var v = History.PeekUndo();
        v.NewPosition = pos;
        History.UpdateLast(v);
    }

    private void UpdatePreview_CreateBlueprint()
    {
        ClearPreview();

        if (Settings.HasLargeGrid)
        {
            var largeGrid = BlueprintBuilder.GetLargeFootprint();
            if (largeGrid.Count > 0)
            {
                PreviewLargeGridDbgObjectId = Dbg.DrawLargeGridUncached(largeGrid, new Color(0f, 0.3f, 0.7f, 0.3f), float.MaxValue);
            }
        }
        if (Settings.HasSmallGrid)
        {
            var smallGrid = BlueprintBuilder.GetSmallFootprint();
            if (smallGrid.Count > 0)
            {
                PreviewSmallGridDbgObjectId = Dbg.DrawSmallGridUncached(smallGrid, new Color(0.8f, 0f, 0f, 0.3f), float.MaxValue);
            }
        }
        if (BlueprintBuilder.CenterTile.HasValue)
        {
            PreviewCenterDbgObjectId = Dbg.DrawLargeGridUncached(new List<LargeHexTile>() { BlueprintBuilder.CenterTile.Value }, new Color(0f, 0f, 0f, 0.3f), float.MaxValue);
        }

        var corners = BlueprintBuilder.GetCornerCopies();
        for (int i = 0; i < corners.Count; i++)
        {
            var corner = corners[i];
            PreviewCornerDbgObjectIds.Add(Dbg.DrawPrimitive(PrimitiveType.Cube, corner, new Vector3(1f, 5f, 1f),
                i == SelectedCorner ? new Color(0f, 1f, 0.5f, 0.5f) : new Color(0f, 0.5f, 1f, 0.5f), float.MaxValue));
        }
    }


    #region Save dialog
    private string FileName = "Untitled Blueprint";
    private bool IsFilenameValid;
    private System.Text.RegularExpressions.Regex FileNameRegex = new System.Text.RegularExpressions.Regex(@"[a-zA-Z\d\w\-_()]+");

    private void OpenSaveFileDialog()
    {
        IsSaveDialogOpen = true;
        ValidateFilename(FileName, DialogIsGlobalBlueprint);
        ResetBlueprintList();
    }

    private void OnGUI_DrawSaveFileDialog()
    {
        if (IsSaveDialogOpen)
        {
            int w = 800;
            int h = 440;
            int buttonHeight = 40;
            var rect = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);

            GUI.Box(rect, "");
            GUI.Box(rect, ""); //For darker, more readable background

            GUI.Label(rect, @"Save Blueprint", GuiStyleTitle);

            bool newGlobal = GUI.Toggle(new Rect(rect.x, rect.y + 90, w, 20), DialogIsGlobalBlueprint, "Global", GuiStyleIsGlobalToggle);
            if (newGlobal != DialogIsGlobalBlueprint)
            {
                DialogIsGlobalBlueprint = newGlobal;
                RefreshAvailableAndFilteredBlueprints();
                ValidateFilename(FileName, newGlobal);
            }

            var newFn = GUI.TextField(new Rect(rect.x, rect.y + 60, w, 30), FileName, GuiStyleFileName);
            if (newFn != FileName)
            {
                FileName = newFn;
                FilenameFilter = newFn;
                RefreshFilteredBlueprints();
                ValidateFilename(newFn, DialogIsGlobalBlueprint);
            }

            OnGUI_DrawBlueprintList(new Rect(rect.x, rect.y + 120, w, 200), onItemClick: i =>
            {
                FileName = SelectedFileName;
                ValidateFilename(FileName, DialogIsGlobalBlueprint);
            },
            onItemDoubleClick: i =>
            {
                SaveBlueprint();
                IsSaveDialogOpen = false;
            });

            GUI.Label(new Rect(rect.x, rect.y + 330, w, 40), $"Path: {(DialogIsGlobalBlueprint ? BlueprintManager.GlobalPath : BlueprintManager.LocalPath)}", GuiStyleInfoLabel);

            if (!string.IsNullOrEmpty(DialogErrorString))
            {
                GUI.color = DialogErrorColor;
                GUI.Label(new Rect(rect.x, rect.y + 370, w, 30), DialogErrorString, GuiStyleError);
                GUI.color = Color.white;
            }

            if (GUI.Button(new Rect(rect.x, rect.y + h - buttonHeight, w / 2, buttonHeight), "Cancel", GuiStyleButton))
            {
                IsSaveDialogOpen = false;
            }
            GUI.enabled = IsFilenameValid;
            if (GUI.Button(new Rect(rect.x + w / 2, rect.y + h - buttonHeight, w / 2, buttonHeight), "Save", GuiStyleButton))
            {
                SaveBlueprint();
                IsSaveDialogOpen = false;
            }
            GUI.enabled = true;
        }
    }

    private void SaveBlueprint()
    {
        var bp = BlueprintBuilder.CreateBlueprint(Settings);
        BlueprintManager.Save(FileName, bp, DialogIsGlobalBlueprint, true);
    }

    private void ValidateFilename(string fn, bool isGlobal)
    {
        if (isGlobal && !BlueprintManager.IsGlobalPathAvailable)
        {
            IsFilenameValid = false;
            DialogError("Global blueprint floder not found. Did you set BITCRAFT_BLUEPRINT_PATH?");
            return;
        }

        if (string.IsNullOrEmpty(fn))
        {
            IsFilenameValid = false;
            DialogError("Filename can't be empty");
            return;
        }

        IsFilenameValid = FileNameRegex.IsMatch(fn);
        if (!IsFilenameValid)
        {
            DialogError("Filename contains invalid characters");
            return;
        }

        if (BlueprintManager.DoesBlueprintExist(fn, isGlobal))
        {
            DialogWarning($"{(isGlobal ? "Global" : "Local")} blueprint with this name already exists and will be overwritten");
        }
        else
        {
            ClearError();
        }
    }
    #endregion
    #endregion



    #region PlaceBlueprint
    private BlueprintManager.Blueprint BlueprintBeingPlaced;
    private List<SmallHexTile> BlueprintBeingPlacedSmallFootprint;
    private List<LargeHexTile> BlueprintBeingPlacedLargeFootprint;
    private string LoadedBlueprintName;

    private SmallHexTile CurPlacementLocation; //Center of large tile for some blueprints and any small tile for others
    private short PlacementElevationOffset = 0;
    private int PlacementRotation;

    private bool IgnoreNextMouseUp = false;

    private void HandleInput_PlaceBlueprint(FloatHexTile? cursor, bool ctrl, bool shift)
    {
        //Paste (can do this if load dialog is open)
        if (ctrl && Input.GetKeyDown(KeyCode.V))
        {
            if (CopiedBlueprint != null)
            {
                SetBlueprintBeingPlaced(CopiedBlueprint);
                CloseDialogs();
            }
            else
            {
                ShowBlueprintError("No blueprint copied");
            }
        }

        if (HasDialogOpen)
        {
            return;
        }

        if (BlueprintBeingPlaced != null)
        {
            //Move preview
            if (cursor.HasValue && Input.mousePosition != PrevMousePosition)
            {
                bool largeGrid = Settings.HasLargeGrid;
                if (largeGrid && CurPlacementLocation.ParentLargeTile != cursor.Value.ParentLargeTile)
                {
                    CurPlacementLocation = cursor.Value.ParentLargeTile.CenterTile;
                    UpdatePreview_PlaceBlueprint();
                }
                else if (!largeGrid && CurPlacementLocation != cursor.Value.ParentSmallTile)
                {
                    CurPlacementLocation = cursor.Value.ParentSmallTile;
                    UpdatePreview_PlaceBlueprint();
                }
            }

            //LMB to place
            if (Input.GetMouseButtonUp(0) && cursor.HasValue)
            {
                if (IgnoreNextMouseUp) //Otherwise clicking to load blueprint will immediately place it
                {
                    IgnoreNextMouseUp = false;
                    return;
                }

                if (!Settings.HasLargeGrid && !Settings.HasSmallGrid)
                {
                    throw new Exception("Blueprint must have at least one filter enabled");
                }

                var blueprintJson = Newtonsoft.Json.JsonConvert.SerializeObject(BlueprintBeingPlaced);
                var settingsJson = Newtonsoft.Json.JsonConvert.SerializeObject(Settings);
                SpacetimeService.conn.Reducers.BlueprintPlace(CurPlacementLocation, blueprintJson, settingsJson, PlacementRotation, PlacementElevationOffset);

                if (!shift)
                {
                    PlacementElevationOffset = 0;
                }
            }

            //Elevation offset
            if (shift)
            {
                PlacementElevationOffset += (short)Input.mouseScrollDelta.y;
                PlacementElevationOffset = (short)Mathf.Clamp(PlacementElevationOffset, -50, 50);
            }

            #region Keyboard
            //Rotate
            if (Input.GetKeyDown(KeyCode.Q))
            {
                PlacementRotation = (PlacementRotation - 1 + 6) % 6;
                UpdatePreview_PlaceBlueprint();
            }
            if (Input.GetKeyDown(KeyCode.E))
            {
                PlacementRotation = (PlacementRotation + 1) % 6;
                UpdatePreview_PlaceBlueprint();
            }
            //Blueprint filter
            if (Input.GetKeyDown(KeyCode.Alpha1) && BlueprintBeingPlaced.Settings.IncludeTerrain)
            {
                Settings.IncludeTerrain = !Settings.IncludeTerrain;
                UpdatePreview_PlaceBlueprint();
            }
            if (Input.GetKeyDown(KeyCode.Alpha2) && BlueprintBeingPlaced.Settings.IncludeBuildings)
            {
                Settings.IncludeBuildings = !Settings.IncludeBuildings;
                UpdatePreview_PlaceBlueprint();
            }
            if (Input.GetKeyDown(KeyCode.Alpha3) && BlueprintBeingPlaced.Settings.IncludeResources)
            {
                Settings.IncludeResources = !Settings.IncludeResources;
                UpdatePreview_PlaceBlueprint();
            }
            if (Input.GetKeyDown(KeyCode.Alpha4) && BlueprintBeingPlaced.Settings.IncludePavement)
            {
                Settings.IncludePavement = !Settings.IncludePavement;
                UpdatePreview_PlaceBlueprint();
            }
            #endregion
        }

        //Load
        if (ctrl && Input.GetKeyDown(KeyCode.L))
        {
            OpenLoadFileDialog();
        }
    }

    private void OnGUI_PlaceBlueprint()
    {
        var w = Screen.width;
        var h = Screen.height;

        GUI.Box(new Rect(0, 0, w, 60), "");
        GUI.Label(new Rect(0, 0, w, 60), "Place Blueprint", GuiStyleTitle);

        if (BlueprintBeingPlaced == null)
        {
            GUI.color = Color.red;
            GUI.Label(new Rect(0, 20, w, h), "No blueprint loaded", GuiStyleFilters);
        }
        else
        {
            GUI.color = Color.green;
            if (BlueprintBeingPlaced == CopiedBlueprint)
            {
                GUI.Label(new Rect(0, 20, w, h), "Placing pasted blueprint", GuiStyleFilters);
            }
            else
            {
                GUI.Label(new Rect(0, 20, w, h), $"Placing blueprint '{LoadedBlueprintName}'", GuiStyleFilters);
            }
        }
        GUI.color = Color.white;

        if (BlueprintBeingPlaced != null)
        {
            OnGUI_DrawFilters(BlueprintBeingPlaced.Settings);
        }

        GUI.Label(new Rect(0, 0, w, h), $"Elevation offset: {PlacementElevationOffset}\r\nPress [H] for help", GuiStyleTopRightInfo);

        OnGUI_DrawBlueprintError();

        OnGUI_DrawHelpWindow();

        OnGUI_DrawLoadFileDialog();
    }

    private void SetBlueprintBeingPlaced(BlueprintManager.Blueprint bp)
    {
        PlacementRotation = 0;
        PlacementElevationOffset = 0;
        BlueprintBeingPlaced = bp;
        Settings = bp.Settings;
        var dimension = Dimensions.CurrentDimensionId;
        BlueprintBeingPlacedSmallFootprint = bp.PreviewSmallTiles.Select(a => new SmallHexTile(new OffsetCoordinates(a.X, a.Z, dimension))).ToList();
        BlueprintBeingPlacedLargeFootprint = bp.PreviewLargeTiles.Select(a => new LargeHexTile(new OffsetCoordinates(a.X, a.Z, dimension))).ToList();
        UpdatePreview_PlaceBlueprint();
    }

    private void UpdatePreview_PlaceBlueprint()
    {
        ClearPreview();

        if (BlueprintBeingPlaced == null)
        {
            return;
        }

        if (Settings.HasLargeGrid && BlueprintBeingPlacedLargeFootprint.Count > 0)
        {
            var centerLarge = CurPlacementLocation.ParentLargeTile;
            var offsetFootprint = BlueprintBeingPlacedLargeFootprint.Select(a => (a + centerLarge).RotateAround(centerLarge, PlacementRotation)).ToList();
            PreviewLargeGridDbgObjectId = Dbg.DrawLargeGridUncached(offsetFootprint, new Color(0f, 0f, 1f, 0.3f), float.MaxValue);
        }
        if (Settings.HasSmallGrid && BlueprintBeingPlacedSmallFootprint.Count > 0)
        {
            var offsetFootprint = BlueprintBeingPlacedSmallFootprint.Select(a => (a + CurPlacementLocation).RotateAround(CurPlacementLocation, PlacementRotation)).ToList();
            PreviewSmallGridDbgObjectId = Dbg.DrawSmallGridUncached(offsetFootprint, new Color(1f, 0f, 0f, 0.3f), float.MaxValue);
        }
    }


    #region Load dialog
    private void OpenLoadFileDialog()
    {
        IsLoadDialogOpen = true;
        ResetBlueprintList();
    }

    private void OnGUI_DrawLoadFileDialog()
    {
        if (IsLoadDialogOpen)
        {
            int w = 800;
            int h = 420;
            int buttonHeight = 40;
            var rect = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);

            GUI.Box(rect, "");
            GUI.Box(rect, ""); //For darker, more readable background

            GUI.Label(rect, @"Load Blueprint", GuiStyleTitle);

            var oldGlobal = DialogIsGlobalBlueprint;
            DialogIsGlobalBlueprint = GUI.Toggle(new Rect(rect.x, rect.y + 60, w, 20), DialogIsGlobalBlueprint, "Global", GuiStyleIsGlobalToggle);
            if (oldGlobal != DialogIsGlobalBlueprint)
            {
                RefreshAvailableAndFilteredBlueprints();
            }

            var oldFn = FilenameFilter;
            FilenameFilter = GUI.TextField(new Rect(rect.x, rect.y + 90, w, 30), FilenameFilter, GuiStyleFileName);
            if (oldFn != FilenameFilter)
            {
                RefreshFilteredBlueprints();
            }

            OnGUI_DrawBlueprintList(new Rect(rect.x, rect.y + 120, w, 200), onItemDoubleClick: i =>
            {
                LoadSelectedBlueprint();
                IsLoadDialogOpen = false;
            });

            GUI.Label(new Rect(rect.x, rect.y + 330, w, 40), $"Path: {(DialogIsGlobalBlueprint ? BlueprintManager.GlobalPath : BlueprintManager.LocalPath)}", GuiStyleInfoLabel);

            if (GUI.Button(new Rect(rect.x, rect.y + h - buttonHeight, w / 2, buttonHeight), "Cancel", GuiStyleButton))
            {
                IsLoadDialogOpen = false;
            }
            GUI.enabled = !string.IsNullOrEmpty(SelectedFileName);
            if (GUI.Button(new Rect(rect.x + w / 2, rect.y + h - buttonHeight, w / 2, buttonHeight), "Load", GuiStyleButton))
            {
                LoadSelectedBlueprint();
                IsLoadDialogOpen = false;
            }
            GUI.enabled = true;
        }
    }

    private void LoadSelectedBlueprint()
    {
        LoadedBlueprintName = SelectedFileName;
        var bp = BlueprintManager.Load(SelectedFileName, DialogIsGlobalBlueprint);
        SetBlueprintBeingPlaced(bp);
        IgnoreNextMouseUp = true;
    }
    #endregion
    #endregion



    #region General GUI
    private GUIStyle GuiStyleTitle;
    private GUIStyle GuiStyleFilters;
    private GUIStyle GuiStyleHelp;
    private GUIStyle GuiStyleTopRightInfo;
    private GUIStyle GuiStyleFileName;
    private GUIStyle GuiStyleButton;
    private GUIStyle GuiStyleError;
    private GUIStyle GuiStyleIsGlobalToggle;
    private GUIStyle GuiStyleInfoLabel;
    private GUIStyle GuiStyleBlueprintError;

    private bool IsShowingHelp;
    private bool IsSaveDialogOpen;
    private bool IsLoadDialogOpen;
    private bool HasDialogOpen => IsShowingHelp | IsSaveDialogOpen | IsLoadDialogOpen;
    private string DialogErrorString;
    private Color DialogErrorColor = Color.red;
    private bool DialogIsGlobalBlueprint = true;

    private string BlueprintError;
    private float BlueprintErrorTimeout;

    private string[] AvailableBlueprints;
    private string[] FilteredAvailableBlueprints;
    private string FilenameFilter;
    private Vector2 BlueprintListScrollPosition;
    private string SelectedFileName;

    private void OnGUI_DrawHelpWindow()
    {
        if (IsShowingHelp)
        {
            int helpW = 850;
            int helpH = 670;
            var helpRect = new Rect((Screen.width - helpW) / 2, (Screen.height - helpH) / 2, helpW, helpH);
            GUI.Box(helpRect, ""); //For darker, more readable background
            GUI.Box(helpRect, @"Global hotkeys:
[F7] - Toggle create blueprint mode
[F8] - Toggle place blueprint mode

Global blueprint hotkeys (only work in one of blueprint modes):
[F9], [Esc] - Exit blueprint mode
MMB - Rotate camera
[H] - Toggle this help window

Create blueprint hotkeys:
LMB - Add / insert corners after selected (green) corner
RMB - Select / drag corners
[Del], [Backspace] - Delete selected corner
[Ctrl-X], [Ctrl-Shift-X] - Undo, Redo (I know this is frustrating, but [Z] doesn't work well in Editor :( )
[Ctrl-Del] - Clear ALL corners (also clears undo / redo history)
[1-4] - Toggle what gets included in blueprints
[F] - Set center tile
[Ctrl-C] - Copy current blueprint (NOT saved to file)
[Ctrl-V] - Enter place blueprint mode with currently-copied blueprint
[Ctrl-S] - Save blueprint to file

Note: You can create any blueprint shape (convex or concave) as long as it doesn't have overlapping edges

Place blueprint hotkeys:
LMB - Place blueprint and reset elevation offset (useful for finding right elevation)
[Shift] + LMB - Place blueprint and keep elevation offset (useful when you want multiple areas to have same elevation)
[Q], [E] - Rotate blueprint
[Ctrl-V] - Use currently-copied blueprint (in case another one is selected)
[Ctrl-L] - Load blueprint from file
[Shift] + Mouse Wheel - Change elevation offset (you can place blueprint, adjust elevation and place it again)

Note: Blueprints with Terrain need to be placed on large grid, otherwise blueprints can be placed on small grid.
Note: All existing resources, buildings and pavement will be cleared before a blueprint is placed.
Note: You may see glitches after placing blueprints (terrain not updating, ghost resources, etc.).
    Those are visual, non-game-breaking glitches. Restarting your game should fix them

Note: You can use global blueprints in builds by specifying `BITCRAFT_BLUEPRINT_PATH` user environment variable.
    Its value should be a path to `BitCraftClient/Assets/_Project/Tools/Blueprints`.
    This value is set automatically if you ever use blueprints inside the editor
Note: Blueprints are disabled in prod builds by default
", GuiStyleHelp);
        }
    }

    private void OnGUI_DrawFilters(BlueprintManager.BlueprintSettings availableSettings)
    {
        int x = 0;
        int y = 60;
        int w = 160;
        int h = 110;
        Color filterColor(bool enabled, bool available)
        {
            if (!available)
            {
                return Color.gray;
            }
            return enabled ? Color.green : Color.red;
        }

        GUI.Box(new Rect(x, y, w, h), "");

        GUI.Label(new Rect(x, y + 0, w, h), "Blueprint Filters:", GuiStyleFilters);

        GUI.color = filterColor(Settings.IncludeTerrain, availableSettings.IncludeTerrain);
        GUI.Label(new Rect(x, y + 20, w, h), "[1] Terrain", GuiStyleFilters);

        GUI.color = filterColor(Settings.IncludeBuildings, availableSettings.IncludeBuildings);
        GUI.Label(new Rect(x, y + 40, w, h), "[2] Buildings", GuiStyleFilters);

        GUI.color = filterColor(Settings.IncludeResources, availableSettings.IncludeResources);
        GUI.Label(new Rect(x, y + 60, w, h), "[3] Resources", GuiStyleFilters);

        GUI.color = filterColor(Settings.IncludePavement, availableSettings.IncludePavement);
        GUI.Label(new Rect(x, y + 80, w, h), "[4] Paving", GuiStyleFilters);

        GUI.color = Color.white;
    }

    private void OnGUI_DrawBlueprintError()
    {
        if (BlueprintErrorTimeout < Time.time)
        {
            return;
        }

        int w = Screen.width;

        GUI.color = Color.red;
        GUI.Label(new Rect(200, 80, w - 400, 100), BlueprintError, GuiStyleBlueprintError);
        GUI.color = Color.white;
    }

    private void OnGUI_DrawBlueprintList(Rect rect, Action<int> onItemClick = null, Action<int> onItemDoubleClick = null)
    {
        int w = (int)rect.width;
        int elementWidth = w - 20; //-20 for scroll bar
        int elementHeight = 20;
        BlueprintListScrollPosition = GUI.BeginScrollView(new Rect(rect.x, rect.y, w, rect.height),
            BlueprintListScrollPosition, new Rect(0, 0, elementWidth, elementHeight * FilteredAvailableBlueprints.Length), false, true);
        for (int i = 0; i < FilteredAvailableBlueprints.Length; i++)
        {
            var name = FilteredAvailableBlueprints[i];
            if (name == SelectedFileName)
            {
                GUI.color = Color.cyan;
            }
            if (GUI.Button(new Rect(0, i * elementHeight, elementWidth, elementHeight), FilteredAvailableBlueprints[i]))
            {
                if (name != SelectedFileName)
                {
                    SelectedFileName = name;
                    onItemClick?.Invoke(i);
                }
                else
                {
                    onItemDoubleClick?.Invoke(i);
                }
            }
            GUI.color = Color.white;
        }
        GUI.EndScrollView(true);
    }

    private void ShowBlueprintError(string error, float duration = 3f)
    {
        BlueprintError = error;
        BlueprintErrorTimeout = Time.time + duration;
    }

    private void ResetBlueprintList()
    {
        FilenameFilter = "";
        SelectedFileName = "";
        BlueprintListScrollPosition = Vector2.zero;
        RefreshAvailableAndFilteredBlueprints();
    }

    private void RefreshAvailableAndFilteredBlueprints()
    {
        AvailableBlueprints = BlueprintManager.ListAll(DialogIsGlobalBlueprint)
            .Select(a => System.IO.Path.GetFileNameWithoutExtension(a))
            .ToArray();
        Array.Sort(AvailableBlueprints);
        RefreshFilteredBlueprints();
    }

    private void RefreshFilteredBlueprints()
    {
        if (string.IsNullOrEmpty(FilenameFilter))
        {
            FilteredAvailableBlueprints = AvailableBlueprints;
        }
        FilteredAvailableBlueprints = AvailableBlueprints.Where(a => a.Contains(FilenameFilter)).ToArray();
        if (!string.IsNullOrEmpty(SelectedFileName) && !FilteredAvailableBlueprints.Contains(SelectedFileName))
        {
            SelectedFileName = "";
        }
    }

    private void CloseDialogs()
    {
        IsShowingHelp = false;
        IsSaveDialogOpen = false;
        IsLoadDialogOpen = false;
    }

    private void DialogWarning(string warning)
    {
        DialogErrorString = warning;
        DialogErrorColor = Color.yellow;
    }

    private void DialogError(string error)
    {
        DialogErrorString = error;
        DialogErrorColor = Color.red;
    }

    private void ClearError()
    {
        DialogErrorString = null;
    }

    private void InitGuiStyles()
    {
        if (GuiStyleTitle == null)
        {
            GuiStyleTitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 40,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter
            };
            GuiStyleFilters = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.UpperLeft
            };
            GuiStyleHelp = new GUIStyle(GUI.skin.box)
            {
                fontSize = 16,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            GuiStyleTopRightInfo = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.UpperRight
            };
            GuiStyleFileName = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleLeft
            };
            GuiStyleButton = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter
            };
            GuiStyleError = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            GuiStyleIsGlobalToggle = new GUIStyle(GUI.skin.toggle)
            {
                fontSize = 16,
                alignment = TextAnchor.UpperLeft
            };
            GuiStyleInfoLabel = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            GuiStyleBlueprintError = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                alignment = TextAnchor.UpperCenter,
                wordWrap = true
            };
        }
    }
    #endregion



    struct HistoryEntry : IUndoRedoEntry
    {
        public enum HistoryAction
        {
            Inserted,
            Deleted,
            Moved
        }

        public HistoryAction Action;
        public int CornerIndex;
        public FloatHexTile OriginalPosition;
        public FloatHexTile NewPosition;

        public HistoryEntry(HistoryAction action, int cornerIndex, FloatHexTile position)
        {
            Action = action;
            CornerIndex = cornerIndex;
            OriginalPosition = position;
            NewPosition = position;
        }

        public void Undo()
        {
            bool success;
            switch (Action)
            {
                case HistoryAction.Inserted:
                    success = BlueprintBuilder.RemoveCorner(CornerIndex);
                    break;
                case HistoryAction.Deleted:
                    success = BlueprintBuilder.InsertCorner(CornerIndex, OriginalPosition);
                    break;
                case HistoryAction.Moved:
                    success = BlueprintBuilder.SetCorner(CornerIndex, OriginalPosition);
                    break;
                default:
                    throw new Exception("Unhandled action: " + Action);
            }

            if (!success)
            {
                throw new Exception("Failed to undo action");
            }
        }

        public void Redo()
        {
            bool success;
            switch (Action)
            {
                case HistoryAction.Inserted:
                    success = BlueprintBuilder.InsertCorner(CornerIndex, NewPosition);
                    break;
                case HistoryAction.Deleted:
                    success = BlueprintBuilder.RemoveCorner(CornerIndex);
                    break;
                case HistoryAction.Moved:
                    success = BlueprintBuilder.SetCorner(CornerIndex, NewPosition);
                    break;
                default:
                    throw new Exception("Unhandled action: " + Action);
            }

            if (!success)
            {
                throw new Exception("Failed to redo action");
            }
        }
    }
#endif
}