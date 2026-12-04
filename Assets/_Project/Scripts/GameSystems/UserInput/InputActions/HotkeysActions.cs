using BitCraft.Spacetime;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;
#if !BITCRAFT_PRODUCTION
using BitCraft.Cheats;
#endif
using BitCraft.UI;
using BitCraft.UI.Randy;
using Sappy;
using BitCraft.Combat;
using RishUI.MemoryManagement;

namespace BitCraft
{
    public partial class HotkeysActions : MonoBehaviour, InputActions.IHotkeysActions, InputActions.IConstructionActions, InputActions.ITextInputActions, InputActions.IBasicControlsActions
    {
        private static InputActions _controls;

        public static InputActions Controls { get { return _controls; } private set { _controls = value; } }

        public static InputActions.HotkeysActions Hotkeys { get; private set; }
        public static InputActions.BasicControlsActions BasicControls { get; private set; }

        public static InputActions ControlsStatic => _controls;
        public static bool IsHoldingShift;
        public static bool IsHoldingClimb;
        public static bool IsHoldingControl;

        private void OnEnable()
        {
            if (_controls == null)
            {
                _controls = new InputActions();
                // Tell the "gameplay" action map that we want to get told about
                // when actions get triggered.
                _controls.BasicControls.SetCallbacks(this);
                _controls.Hotkeys.SetCallbacks(this);
                _controls.Construction.SetCallbacks(this);
                _controls.TextInput.SetCallbacks(this);
            }
            Hotkeys = _controls.Hotkeys;
            BasicControls = _controls.BasicControls;

            RishInput.OnFocus.Add(Sappy.OnRishFocus);
            RishInput.OnBlur.Add(Sappy.OnRishBlur);

            // Load key overrides
            LoadKeyOverrides();

            Log.Verbose("HotkeysActions.OnEnable");
        }

        private void OnDisable()
        {
            RishInput.OnFocus.Remove(Sappy.OnRishFocus);
            RishInput.OnBlur.Remove(Sappy.OnRishBlur);

            Log.Verbose("HotkeysActions.OnDisable");
        }

        private void LoadKeyOverrides()
        {
            foreach (var inputAction in _controls)
            {
                var json = UserPrefs.LoadInputActionOverrides(inputAction);

                if (!string.IsNullOrWhiteSpace(json))
                {
                    inputAction.LoadBindingOverridesFromJson(json);
                }
            }
        }

        private static void OnActionBar(InputAction.CallbackContext context, int index)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            //Prevent Emoting using Shift+Number keys from also triggering attacks on action bar
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                return;
            }

            var currentBarIndex = ActionBar.CurrentIndex;
            var actionBar = SpacetimeService.conn.Db.ActionBarState.ByPlayerSlot.Filter((Player.LocalEntityId, (byte)currentBarIndex, (byte)index)).FirstOrDefault();
            if (actionBar != null)
            {
                var ability = AbilityBase.FromServerType(actionBar.Ability);
                if (!ability.TryExecute(out var error))
                {
                    UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
                }
            }
        }

        public static void ProcessExit(InputAction.CallbackContext context)
        {
            var isInterruptibleAction = Player.Local?.BaseActionState != null &&
                                        !Player.Local.BaseActionState.ClientCancel &&
                                        Player.Local.BaseActionState.ActionType != PlayerActionType.Climb &&
                                        Player.Local.BaseActionState.ActionType != PlayerActionType.UseElevator &&
                                        Player.Local.BaseActionState.ActionType != PlayerActionType.PlayerMove &&
                                        Player.Local.BaseActionState.ActionType != PlayerActionType.DeployableMove &&
                                        Player.Local.BaseActionState.ActionType != PlayerActionType.None;

            var shouldExit = !CameraManager.InGame ||
                             CameraController.Instance.ShowingMap ||
                             (UIState.GetOpenModalsCount() > 0 && !UIState.IsOpen(ModalType.Options)) ||
                             (UIState.ShowingInterior && !UIState.IsOpen(ModalType.Options)) ||
                             ArbitraryEmpireModal.IsOpen() ||
                             CombatManager.StagedAbility != null ||
                             TargetManager.TargetEntityId != 0 ||
                             PlayerActionController.Shared.IsPaving ||
                             PlayerActionController.Shared.IsPillarShaping ||
                             FullScreenContext.IsOpen ||
                             isInterruptibleAction;

            Log.Verbose($"HotkeysActions.ProcessExit (performed: {context.performed}, EscShouldExit: {shouldExit}, showing map: {CameraController.Instance.ShowingMap}, " +
                $"showing interior: {UIState.ShowingInterior}, target: {TargetManager.TargetEntityId}, paving: {PlayerActionController.Shared.IsPaving})");

            if (!context.performed)
            {
                return;
            }

            if (RegionTravelState.PreparingToTravel)
            {
                RegionTravelState.CancelTravel();

                return;
            }

            if (WorldContextMenu.Shared?.IsShowingMenu ?? false)
            {
                WorldContextMenu.Shared.HideContextMenu();

                return;
            }

            // TODO: Maybe we should have an actions map with Escape key only and disable that when showing context menu or dropdown instead
            if (RishInput.ProcessingEscapeKey)
            {
                return;
            }

            if (!shouldExit)
            {
                UIState.Toggle(ModalType.Options);
                return;
            }

            if (!CameraManager.InGame)
            {
                CameraManager.SetCameraMode(CameraManager.C_CameraMode.Game);
            }
            else if (CameraController.Instance.ShowingMap)
            {
                CameraController.Instance.GoToWorld();
            }
            else if (FullScreenContext.IsOpen)
            {
                FullScreenContext.CloseLast();
            }
            else if (ArbitraryEmpireModal.IsOpen())
            {
                ArbitraryEmpireModal.Close();
            }
            else if (UIState.ShowingInterior || UIState.GetOpenModalsCount() > 0)
            {
                if ((UIState.CloseInteriorFirst && UIState.ShowingInterior) || UIState.GetOpenModalsCount() == 0)
                {
                    UIState.CloseInterior(UIState.GetLastInterior());
                    UIState.CloseInteriorFirst = false;
                }
                else
                {
                    UIState.CloseAllModals();
                }
            }
            else if (CombatManager.StagedAbility != null)
            {
                CombatManager.UnstageCurrent();
            }
            else if (PlayerActionController.Shared.IsPaving)
            {
                PlayerActionController.Shared.StopPaving();
            }
            else if (PlayerActionController.Shared.IsPillarShaping)
            {
                PlayerActionController.Shared.StopPillarShaping();
            }
            else if (isInterruptibleAction)
            {
                RequestManager.Shared.PlayerCancel();
            }
            else if (TargetManager.TargetEntityId != 0)
            {
                TargetManager.LocalTargetChange(0);
            }
        }

        void InputActions.IHotkeysActions.OnExit(InputAction.CallbackContext context)
        {
            Log.Verbose("HotkeysActions.IHotkeysActions.OnExit");
            ProcessExit(context);
        }

        void InputActions.IHotkeysActions.OnBuild(InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            ConstructionController.EnterConstructionMode();
        }

        void InputActions.IHotkeysActions.OnCompendium(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(ModalType.Compendium);
        }

        void InputActions.IHotkeysActions.OnInventory(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(ModalType.Inventory);
        }

        void InputActions.IHotkeysActions.OnToggleSettings(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            var escapePressed = context.control.path == "/Keyboard/escape";

            //handled in exit
            if (escapePressed)
            {
                return;
            }

            UIState.Toggle(ModalType.Options);
        }

        void InputActions.IHotkeysActions.OnCharacter(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(ModalType.Character);
        }

        void InputActions.IHotkeysActions.OnVault(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(ModalType.Vault);
        }

        void InputActions.IHotkeysActions.OnChat(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            // if (CameraController.Instance.ShowingMap)
            // {
            //     // This should probably be a different control scheme but for now let's prevent most toggles in map mode
            //     return;
            // }

            ChatArea.ChatTab.Activate();
        }

        void InputActions.IHotkeysActions.OnChatExpanded(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            UIState.Toggle(ModalType.Chat);
        }

        void InputActions.IHotkeysActions.OnToggleActionBar(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(TogglableUI.ActionBar);
        }

        void InputActions.IHotkeysActions.OnMap(InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (Dimensions.ShouldHideMap())
            {
                return;
            }

            if (!CameraController.Instance.ShowingMap &&
                !Player.Local.State.CanUseMap())
            {
                return;
            }

            CameraController.Instance.ToggleMap();
        }

        void InputActions.IHotkeysActions.OnHideNearbyTrees(InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            TreeTopVisibility.Toggle();
        }

        void InputActions.IHotkeysActions.OnAchievements(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(ModalType.Achievements);
        }

        void InputActions.IHotkeysActions.OnActionBar1(InputAction.CallbackContext context) => OnActionBar(context, 0);

        void InputActions.IHotkeysActions.OnActionBar2(InputAction.CallbackContext context) => OnActionBar(context, 1);

        void InputActions.IHotkeysActions.OnActionBar3(InputAction.CallbackContext context) => OnActionBar(context, 2);

        void InputActions.IHotkeysActions.OnActionBar4(InputAction.CallbackContext context) => OnActionBar(context, 3);

        void InputActions.IHotkeysActions.OnActionBar5(InputAction.CallbackContext context) => OnActionBar(context, 4);

        void InputActions.IHotkeysActions.OnActionBar6(InputAction.CallbackContext context) => OnActionBar(context, 5);

        void InputActions.IHotkeysActions.OnActionBar7(InputAction.CallbackContext context) => OnActionBar(context, 6);

        void InputActions.IHotkeysActions.OnActionBar8(InputAction.CallbackContext context) => OnActionBar(context, 7);

        void InputActions.IHotkeysActions.OnActionBar9(InputAction.CallbackContext context) => OnActionBar(context, 8);

        void InputActions.IHotkeysActions.OnActionBar0(InputAction.CallbackContext context) => OnActionBar(context, 9);
        void InputActions.IHotkeysActions.OnActionBarMinus(InputAction.CallbackContext context) => OnActionBar(context, 10);
        void InputActions.IHotkeysActions.OnActionBarEqual(InputAction.CallbackContext context) => OnActionBar(context, 11);


        #region Construction

        public static void EnterConstructionMode()
        {
            _controls.Hotkeys.Disable();
            _controls.Construction.Enable();
            Log.Verbose("HotkeysActions.EnterConstructionMode");
        }

        public static void ExitConstructionMode()
        {
            _controls.Construction.Disable();
            _controls.Hotkeys.Enable();
            Log.Verbose("HotkeysActions.ExitConstructionMode");
        }

        private static void ProcessConstructionExit(InputAction.CallbackContext context)
        {
            // TODO: Maybe we should have an actions map with Escape key only and disable that when showing context menu or dropdown instead
            if (RishInput.ProcessingEscapeKey)
            {
                return;
            }

            if (!context.performed)
            {
                return;
            }

            ConstructionController.ExitConstructionMode();
            PlayerActionController.Shared.StopPaving();
            PlayerActionController.Shared.StopPillarShaping();
        }

        void InputActions.IConstructionActions.OnExit(InputAction.CallbackContext context)
        {
            Log.Verbose("HotkeysActions.IConstructionActions.OnExit");
            ProcessConstructionExit(context);
        }

        void InputActions.IConstructionActions.OnToggleChaining(InputAction.CallbackContext context)
        {
            ConstructionController.ToggleChaining();
        }

        void InputActions.IConstructionActions.OnInspectEntityModifier(InputAction.CallbackContext context)
        {
            if (context.started)
            {
                UIState.SetInspectEntityModifier(true);
            }
            else if (context.canceled)
            {
                UIState.SetInspectEntityModifier(false);
            }
        }

        #endregion

        public void OnClaim(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(ModalType.Claims);
        }

        void InputActions.ITextInputActions.OnExit(InputAction.CallbackContext context)
        {
            Log.Verbose($"HotkeysActions.ITextInputActions.OnExit (construction: {ConstructionController.InConstructionMode})");
            if (ConstructionController.InConstructionMode)
            {
                ProcessConstructionExit(context);
            }
            else
            {
                ProcessExit(context);
            }
        }

        [SapTarget]
        private void OnRishFocus()
        {
            // they may be null in Playground scene
            if (_controls == null)
            {
                return;
            }

            Log.Verbose("HotkeysActions.OnRishFocus");

            _controls.BasicControls.Disable();
            _controls.Hotkeys.Disable();

            _controls.Construction.Disable();
            // _controls.WASD.Disable();
            // _controls.TextInput.Enable();
        }

        [SapTarget]
        private void OnRishBlur()
        {
            // they may be null in Playground scene
            if (_controls == null)
            {
                return;
            }

            _controls.BasicControls.Enable();
            MoveRecognizer.UpdateKeybindState(CameraController.Instance.ShowingMap); //previous line enables ALL inputs within the control scheme

            // _controls.TextInput.Disable();
            if (ConstructionController.InConstructionMode)
            {
                _controls.Construction.Enable();
            }
            else
            {
                Hotkeys.Enable();
            }
        }

        public void OnToggleCheat(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

#if !BITCRAFT_PRODUCTION
            if (CheatModes.IsGameMaster)
            {
                UIState.Toggle(ModalType.CheatModal);
            }
#endif
        }

        public void OnToggleUserModerations(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (UIState.IsOpen(ModalType.UserModeration))
            {
                UIState.Close(ModalType.UserModeration);
            }
            else
            {
                UIState.Open(ModalType.UserModeration, new UserModerationModalProps
                {
                    username = Player.Local.State.Username
                });
            }
        }

        public void OnTeleportToMouseHoverOnMap(InputAction.CallbackContext context)
        {
#if !BITCRAFT_PRODUCTION
            if (!context.performed)
            {
                return;
            }

            if (!CheatModes.IsGameMaster)
            {
                return;
            }

            Vector2Int? coordinatesNE = PlayerActionController.Shared.GetFloatHexTileOnMapMouseHoverAsNECoordinates();

            if (!coordinatesNE.HasValue)
            {
                return;
            }

            Player.Local.StopMove(); // if warp is called while player is moving, it will cause a server side "State Error"
            CheatCommands.Warp(Player.LocalEntityId, coordinatesNE.Value.y, coordinatesNE.Value.x);
#endif
        }

        public void OnQuickDeployStore(InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            Player.Local.QuickDeployDeployable();
        }

        public void OnQuickBoard(InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            Player.Local.QuickBoardDeployable();
        }



        public void OnQuickEatFirstFood(InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            Player.Local.QuickEat();
        }

        void InputActions.IHotkeysActions.OnInspectEntityModifier(InputAction.CallbackContext context)
        {
            if (context.started)
            {
                UIState.SetInspectEntityModifier(true);
            }
            else if (context.canceled)
            {
                UIState.SetInspectEntityModifier(false);
            }
        }

        public void OnEmpire(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            UIState.Toggle(ModalType.Empire);
        }

        public void OnShowWorldspaceTooltipsToggle(InputAction.CallbackContext context)
        {

        }

        public void OnShowWorldspaceTooltipsHold(InputAction.CallbackContext context)
        {

        }

        void InputActions.IHotkeysActions.OnToggleThreat(InputAction.CallbackContext context)
        {
#if !BITCRAFT_PRODUCTION
            if (!context.performed)
            {
                return;
            }
            UIState.ToggleThreat();
#endif
        }

        public void OnToggleShift(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                IsHoldingShift = true;
            }
            else if (context.canceled)
            {
                IsHoldingShift = false;
            }
        }

        public void OnToggleControl(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                IsHoldingControl = true;
            }
            else if (context.canceled)
            {
                IsHoldingControl = false;
            }
        }

        void InputActions.IHotkeysActions.OnMarketSearch(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            UIState.Toggle(ModalType.TradeFinder);
        }

        void InputActions.IHotkeysActions.OnHexiteExchange(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            if (HexiteExchange.IsOpen)
            {
                FullScreenContext.CloseLast();
            }
            else
            {
                using (ManagedContext.New())
                {
                    FullScreenContext.Show(HexiteExchange.Create());
                }
            }
        }
        void InputActions.IHotkeysActions.OnTravelerTasks(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            UIState.Toggle(ModalType.TravelerTasks);
        }
        void InputActions.IHotkeysActions.OnSocial(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            UIState.Toggle(ModalType.Social);
        }
        void InputActions.IHotkeysActions.OnAbilities(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            UIState.Toggle(ModalType.Abilities);
        }

        void InputActions.IHotkeysActions.OnQuestLog(InputAction.CallbackContext context)
        {
            if (!context.performed)
            {
                return;
            }

            var activeQuestId = QuestChainState.GetLocalFirstTrackedQuest()?.QuestChainDescId ?? 0;

            if (!UIState.IsOpen(ModalType.QuestLog))
            {
                UIState.Open(ModalType.QuestLog, new QuestLogModalProps { externalQuestId = activeQuestId, externalNavigationTimestamp = Time.time });
            }
            else
            {
                UIState.Close(ModalType.QuestLog);
            }
        }

        void InputActions.IHotkeysActions.OnActionBarUp(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            ActionBar.GoUp();
        }

        void InputActions.IHotkeysActions.OnActionBarDown(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            ActionBar.GoDown();
        }

        void InputActions.IHotkeysActions.OnActionBarDrawer1(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            ActionBar.SetIndex(0);
        }

        void InputActions.IHotkeysActions.OnActionBarDrawer2(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            ActionBar.SetIndex(1);
        }

        void InputActions.IHotkeysActions.OnActionBarDrawer3(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            ActionBar.SetIndex(2);
        }

        void InputActions.IHotkeysActions.OnActionBarDrawer4(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            ActionBar.SetIndex(3);
        }

        void InputActions.IHotkeysActions.OnEnableBackgroundMode(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            BackgroundModeManager.Toggle();
        }

        #region Basic Controls Actions

        void InputActions.IBasicControlsActions.OnCameraRotate(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnCameraPan(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnTargetContextMenu(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnInteract(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnMoveToCursor(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnTargetMoveInteract(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnMoveOnMap(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnQuickClimb(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                IsHoldingClimb = true;
                QuickClimbController.TryQuickClimb();
            }
            else if (context.canceled)
            {
                IsHoldingClimb = false;
            }
        }

        void InputActions.IBasicControlsActions.OnCancelMove(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                Player.Local.StopMove(true);
                Player.Local.Deployable?.StopMove(true);
            }
        }

        void InputActions.IBasicControlsActions.OnResetCamera(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (CameraController.Instance.ShowingMap)
            {
                // This should probably be a different control scheme but for now let's prevent most toggles in map mode
                return;
            }

            if (Player.Local.State.CanResetCamera())
            {
                MainSceneController.Shared.CameraController.ResetWorldCamera();
            }
        }

        void InputActions.IBasicControlsActions.OnToggleRPWalk(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            if (Player.Local.State.CanToggleRpWalk())
            {
                Player.Local.IsRpWalking = !Player.Local.IsRpWalking;
            }
        }

        public void OnTarget(InputAction.CallbackContext context)
        {

        }

        public void OnTargetCycling(InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }
            TargetManager.CycleTarget(true, 20f); // for now, max of 20 tiles
        }

        void InputActions.IBasicControlsActions.OnRegionTeleport(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (!context.performed || Player.Local == null)
            {
                return;
            }

            Player.Local.StopMove();
            RegionTravelState.StartTravel();
        }

        void InputActions.IBasicControlsActions.OnMove(InputAction.CallbackContext context)
        {

        }

        void InputActions.IBasicControlsActions.OnAutorun(InputAction.CallbackContext context)
        {

        }

        #endregion
    }
}