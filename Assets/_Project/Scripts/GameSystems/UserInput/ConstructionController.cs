using System;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;

namespace BitCraft
{
    public static class ConstructionController
    {
        public static event Action<int> OnConstruction;
        public static event Action<BuildingHUD.Tabs> OnTabsSelected;

        // Construction
        public static event Action OnToggleChaining;
        private static ConstructionRecipeDesc ConstructionRecipe;
        private static ResourcePlacementRecipeDesc ResourcePlacementRecipe;
        private static PlaceablePlacementDesc PlaceablePlacementRecipe;
        public static bool Chaining { get; private set; } = false;

        public static int RecipeId => ConstructionRecipe?.Id ?? ResourcePlacementRecipe?.Id ?? -1;

        public static BuildModeCode BuildMode;
        public static bool IsInBuildMode => BuildMode != BuildModeCode.None;

        public delegate void BuildModeChangedDelegate(BuildModeCode newBuildMode);
        public static event BuildModeChangedDelegate OnBuildingModeChanged;

        private static ulong MovedBuildingEntityId { get; set; }
        public static bool InMoveBuildingMode => BuildMode == BuildModeCode.MoveBuilding;
        public static bool InConstructionMode => BuildMode != BuildModeCode.None;

        static ConstructionController()
        {
            SpacetimeService.OnConnect += OnConnect;
        }

        private static void OnConnect(DbConnection connection, SpacetimeDB.Identity identity, string authToken)
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnInsert += ProjectSiteState_OnInsert;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
        }

        private static void ProjectSiteState_OnInsert(EventContext dbEvent, ProjectSiteState insertedValue)
        {
            if (dbEvent == null)
            {
                return;
            }

            var actorId = UserState.GetPlayerEntityId(dbEvent);
            if (actorId == Player.LocalEntityId && !Chaining)
            {
                //This callback might happen before ProjectSiteState's internal callback, so if UI opens immediately and tries to reference it it might crash
                UIState.OpenInteriorNextFrame(insertedValue.EntityId);
            }
        }

        public static void ToggleChaining()
        {
            if (InMoveBuildingMode || PlayerActionController.Shared.IsPaving || PlayerActionController.Shared.IsPillarShaping)
            {
                return;
            }

            Chaining = !Chaining;
            OnToggleChaining?.Invoke();
        }

        public static void DisableChaining()
        {
            if (Chaining)
            {
                Chaining = false;
                OnToggleChaining?.Invoke();
            }
        }

        public static bool BuildingWasCompleted()
        {
            if (InMoveBuildingMode)
            {
                MainSceneController.Shared.EndBuildingMoveMode(true, MovedBuildingEntityId);
                ExitMoveBuildingMode();
                UIEvents.RaiseEvent(UIEventType.BlueprintPlacementAccept);

                return true;
            }

            if (ConstructionRecipe == null && ResourcePlacementRecipe == null)
            {
                var keepPlacing = PlaceablePlacementRecipe != null && Chaining;
                var endInput = CompletePseudoPlacement();
                if (endInput && !keepPlacing && PlaceablePlacementRecipe != null)
                {
                    ExitConstructionMode();
                }

                return endInput;
            }

            var err = MainSceneController.Shared.ValidateConstruction(out var invalidEntrance, out var destroyResourcesWarning);
            if (err == null)
            {
                UIEvents.RaiseEvent(UIEventType.BlueprintPlacementAccept);
                MainSceneController.Shared.PlaceProjectSite(success: true, ConstructionRecipe, ResourcePlacementRecipe, 0);
                if (!Chaining)
                {
                    ExitConstructionMode();
                }
                else
                {
                    MainSceneController.Shared.ResumeConstructionMode();
                    return false;
                }

                return true;
            }
            else
            {
                UIEvents.RaiseEvent(UIEventType.BlueprintPlacementReject);
                UIState.ShowBannerNotification(err, NotificationSeverity.ActionDenied);

                // This will be when user attempts to place a project site at an invalid location (client side validation)
                // Instead of cancelling the project site placement process, we want to encourage the user to place at a different, valid location
                return false;
            }
        }

        private static void ProjectSitePlaced(ReducerEventContext ev, PlayerProjectSitePlaceRequest args)
        {
            var actorId = UserState.GetPlayerEntityId(ev);
            if (actorId == Player.LocalEntityId && Chaining)
            {
                if (ConstructionRecipe?.Id == args.ConstructionRecipeId || ResourcePlacementRecipe?.Id == args.ResourcePlacementRecipeId)
                {
                    MainSceneController.Shared.BeginConstructionMode(
                        Player.Local.SmallHexTileCoordinates,
                        ConstructionRecipe,
                        ResourcePlacementRecipe,
                        0
                    );
                    SpacetimeService.conn.Reducers.OnProjectSitePlace -= ProjectSitePlaced;
                }
            }
        }

        public static void CancelConstruction()
        {
            if (InMoveBuildingMode)
            {
                MainSceneController.Shared.EndBuildingMoveMode(false, 0);
                ExitMoveBuildingMode();
            }
            else if (InConstructionMode)
            {
                MainSceneController.Shared.PlaceProjectSite(success: false, null, null, 0);
                SpacetimeService.conn.Reducers.OnProjectSitePlace -= ProjectSitePlaced;

                OnConstruction?.Invoke(-1);
            }
        }

        public static void BeginPlaceablePlacement(SmallHexTile target, PlaceablePlacementDesc recipe, bool massPlace = false)
        {
            PlaceablePlacementRecipe = recipe;
            MainSceneController.Shared.BeginPlaceablePlacementMode(
                target,
                recipe,
                (coord, direction) => LocalPlayerAction.PlacePlaceable(coord, direction, recipe, massPlace),
                massPlace
            );
        }

        public static void StartConstruction(SmallHexTile target, ConstructionRecipeDesc recipe)
        {
            if (ConstructionRecipe != null || ResourcePlacementRecipe != null)
            {
                MainSceneController.Shared.PlaceProjectSite(success: false, null, null, 0);
            }

            MainSceneController.Shared.BeginConstructionMode(
                target,
                recipe,
                null,
                0
            );

            ConstructionRecipe = recipe;

            OnConstruction?.Invoke(recipe.Id);
        }

        public static void StartConstruction(SmallHexTile target, ResourcePlacementRecipeDesc recipe)
        {
            if (ConstructionRecipe != null || ResourcePlacementRecipe != null)
            {
                MainSceneController.Shared.PlaceProjectSite(success: false, null, null, 0);
            }

            ConstructionRecipe = null;

            MainSceneController.Shared.BeginConstructionMode(
                target,
                null,
                recipe,
                0
            );

            ResourcePlacementRecipe = recipe;

            OnConstruction?.Invoke(recipe.Id);
        }

        public static void EnterConstructionMode(BuildingHUD.Tabs tabs = BuildingHUD.Tabs.All, BuildModeCode buildMode = BuildModeCode.Construction)
        {
            if (!Player.Local.State.CanBuild())
            {
                return;
            }
            UIState.CloseAllOpenInteriors();
            UIState.SetOnOff(TogglableUI.TopRightArea, false);
            UIState.SetOnOff(TogglableUI.PlayerArea, false);
            // UIState.Open(ModalType.Build, new UI.Randy.BuildingPanelProps { openToPathing = openPavingTab });

            ConstructionController.OnTabsSelected(tabs);

            HotkeysActions.EnterConstructionMode();

            SetBuildMode(buildMode);
        }

        public static void EnterDeployMode()
        {
            UIState.CloseAllOpenInteriors();
            UIState.SetOnOff(TogglableUI.TopRightArea, false);
            UIState.SetOnOff(TogglableUI.PlayerArea, false);
            HotkeysActions.EnterConstructionMode();

            SetBuildMode(BuildModeCode.Deploy);
        }

        public static void EnterPlacingMode()
        {
            UIState.CloseAllOpenInteriors();
            UIState.SetOnOff(TogglableUI.TopRightArea, false);
            UIState.SetOnOff(TogglableUI.PlayerArea, false);
            HotkeysActions.EnterConstructionMode();

            SetBuildMode(BuildModeCode.Placing);
        }

        public static void ExitConstructionMode()
        {
            ConstructionRecipe = null;
            ResourcePlacementRecipe = null;
            PlaceablePlacementRecipe = null;
            UIState.SetOnOff(TogglableUI.TopRightArea, true);
            UIState.SetOnOff(TogglableUI.PlayerArea, true);
            UIState.Close(ModalType.Build);

#if !BITCRAFT_PRODUCTION
            CheatModes.PlaceBuilding = false;
            CheatModes.MoveBuilding = false;
#endif
            CancelConstruction();
            HotkeysActions.ExitConstructionMode();

            SetBuildMode(BuildModeCode.None);
        }

        public static void EnterMoveBuildingMode(SmallHexTile location, ulong buildingEntityId)
        {
            var buildingState = BuildingState.Get(buildingEntityId);
            MovedBuildingEntityId = buildingEntityId;
            MainSceneController.Shared.BeginBuildingMoveMode(location, buildingEntityId, buildingState);

            if (!InConstructionMode)
            {
                EnterConstructionMode(BuildingHUD.Tabs.All, BuildModeCode.MoveBuilding);
            }
        }

        public static void ExitMoveBuildingMode()
        {
            if (!InMoveBuildingMode)
            {
                return;
            }

            MovedBuildingEntityId = 0;

            //need to set manually to avoid problems with calling ExitConstructionMode
            BuildMode = BuildModeCode.Construction;
            ExitConstructionMode();
        }

        public static void ToggleConstructionMode()
        {
            if (InConstructionMode)
            {
                ExitConstructionMode();
            }
            else
            {
                EnterConstructionMode();
            }
        }

        public static void SetBuildMode(BuildModeCode buildModeCode)
        {
            BuildMode = buildModeCode;
            OnBuildingModeChanged?.Invoke(buildModeCode);
        }

        private static void InventoryState_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (BuildMode != BuildModeCode.Placing || PlaceablePlacementRecipe == null)
            {
                return;
            }

            var inventory = Player.Local.Inventory;
            if (newValue.EntityId != inventory?.EntityId)
            {
                return;
            }

            if (inventory.QuantityOf(PlaceablePlacementRecipe.InputItem) <= 0)
            {
                ExitConstructionMode();
            }
        }

        private static bool CompletePseudoPlacement()
        {
            // Deployables and placeables both use the pseudo-entity placement flow.
            (var coord, var dir) = MainSceneController.Shared.GetProjectSitePlacement();
            var placementError = PlaceProjectSiteController.CurrentPseudoEntity.IsValidPlacement(
                coord,
                PlaceProjectSiteController.CurrentPseudoEntity.GetFootprint(coord),
                out bool _
            );
            if (placementError != null)
            {
                UIEvents.RaiseEvent(UIEventType.BlueprintPlacementReject);
                UIState.ShowBannerNotification(placementError, NotificationSeverity.ActionDenied);
                return false;
            }

            PlaceProjectSiteController.CurrentPseudoEntity.OnComplete(coord, dir);
            return !(PlaceablePlacementRecipe != null && Chaining);
        }
    }
}