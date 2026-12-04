using System;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class App : IApp
    {
        public static bool ProcessingEscapeKey { get; private set; }
        public static event Action<bool> OnContextMenuOpen;
        // TODO: This is a temporary solution. We need to revisit GameInputManager and gesture recognizers.
        public static int LastDraggingFrame { get; private set; } = -1;

        private static int RestartCount { get; set; }

        Element IApp.GetRoot(bool recovered)
        {
            string recoveryTitle, recoveryMessage;
            if (recovered)
            {
                RestartCount++;
                UIState.CloseAllOpenInteriors();
                UIState.CloseAllModals();
                if (RestartCount > 4)
                {
                    GameInitializer.Shared.RestartApp();
                    return Element.Null;
                }
                recoveryTitle = "Unexpected error";
                recoveryMessage = "We encountered an error. If you experience unexpected behaviour you may need to restart the game.";
            }
            else
            {
                recoveryTitle = null;
                recoveryMessage = null;
            }

            ProcessingEscapeKey = false;

            return Root.Create(recoveryTitle: recoveryTitle, recoveryMessage: recoveryMessage);
        }

        public static void ResetRestartCount() => RestartCount = 0;

        public partial class Root : RishElement<RootProps, RootState>, IMountingListener, IPropsListener
        {
            private string RecoveryTitle { get; set; }
            private string RecoveryMessage { get; set; }

            private static float LastLoadingProgress { get; set; }

            void IMountingListener.ElementDidMount()
            {
                GameInitializer.onLoadingProgress += OnLoadingProgress;
                UIState.OnModeChanged += SetVisibility;
                ConstructionController.OnBuildingModeChanged += SetBuildMode;
                ConstructionController.OnTabsSelected += SetBuildPanelTabs;
                CameraManager.OnCameraModeChanged += OnCameraModeChanged;

                OnLoadingProgress(LastLoadingProgress, null);
                SetVisibility();
                SetCameraMode(CameraManager.Mode);
            }
            void IMountingListener.ElementWillUnmount()
            {
                GameInitializer.onLoadingProgress -= OnLoadingProgress;
                UIState.OnModeChanged -= SetVisibility;
                ConstructionController.OnBuildingModeChanged -= SetBuildMode;
                ConstructionController.OnTabsSelected -= SetBuildPanelTabs;
                CameraManager.OnCameraModeChanged -= OnCameraModeChanged;

                RecoveryTitle = null;
                RecoveryMessage = null;
            }

            void IPropsListener.PropsDidChange()
            {
                RecoveryTitle = Props.recoveryTitle;
                RecoveryMessage = Props.recoveryMessage;
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                bool inGameCamera;
                Element gameView;
                if (State.loaded)
                {
                    switch (State.cameraMode)
                    {
                        case CameraManager.C_CameraMode.Game:
                            inGameCamera = true;

                            var inBuildMode = State.buildMode != BuildModeCode.None;

                            Children children;
                            if (inBuildMode)
                            {
                                var props = UIState.GetModalPropsOrDefault<BuildingPanelProps>(ModalType.Build);
                                props.buildMode = State.buildMode;
                                props.tabs = State.buildPanelTabs;
                                children = BuildingHUD.Create(props);
                            }
                            else
                            {
                                children = new Children
                                {
                                    HUD.Create(),
                                    ControlsOnboarding.Create(),
                                    WorldContextMenu.Create()
                                };
                            }

                            gameView = HyperlinkTooltipsContext.Create(
                                name: "hyperlink-tooltips",
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    State.gameViewHidden ? "hidden" : null
                                },
                                hideTooltips: State.dragging || State.showingContextMenu,
                                children: new Children
                                {
                                    ContextualContext.Create(
                                        name: "contextual",
                                        className: "absolute-fill",
                                        onShow: Sappy.OnContextMenu,
                                        children: HoverContext.Create(
                                            name: "hover",
                                            className: "absolute-fill",
                                            hideMarkers: State.showingContextMenu,
                                            children: DragAndDropContext.Create(
                                                name: "drag-and-drop",
                                                className: "absolute-fill",
                                                onDrag: Sappy.OnDrag,
                                                children: DropdownContext.Create(
                                                    name: "dropdown",
                                                    className: "absolute-fill",
                                                    onShow: Sappy.OnDropdownMenu,
                                                    forceFit: true,
                                                    children: new Children
                                                    {
                                                        FullScreenContext.Create(
                                                            name: "full-screen",
                                                            className: "absolute-fill",
                                                            children: WindowsContext.Create(
                                                                name: "windows",
                                                                className: "absolute-fill",
                                                                safeZoneSize: 100,
                                                                hideAllWindows: State.isDialogueOpen || inBuildMode,
                                                                children: new Children
                                                                {
                                                                    children,
                                                                    Modals.Create()
                                                                })),
                                                        DialogueContext.Create(onShow: SappyState.SetIsDialogueOpen)
                                                    })))),
                                    Notifications.Create(gameLoaded: State.loaded),
                                    HeroAlert.Create()
                                });

                            break;
                        case CameraManager.C_CameraMode.Screenshot:
                            inGameCamera = false;
                            gameView = ScreenshotModePanel.Create();
                            break;
                        default:
                            inGameCamera = false;
                            gameView = Element.Null;
                            break;
                    }
                }
                else
                {
                    inGameCamera = false;
                    gameView = Element.Null;
                }

                return Body.Create(
                    hidden: State.hidden,
                    forceDarkMode: !State.loaded,
                    children: TooltipsContext.Create(
                        name: "tooltips",
                        className: "absolute-fill",
                        hideTooltips: State.dragging || State.showingContextMenu,
                        children: new Children
                        {
                            BackgroundModeScreen.Create(),
                            gameView, // TODO: We can possibly create a new element for this
                            StoryIntro.Create(),
                            TitleScreen.Create(),
                            TakeoverAlert.Create(criticalOnly: !inGameCamera),
                            ReconnectWarning.Create()
                        }));
            }

            public bool FetchRecoveryMessage(out string title, out string message)
            {
                title = RecoveryTitle;
                message = RecoveryMessage;

                RecoveryTitle = null;
                RecoveryMessage = null;

                return !string.IsNullOrWhiteSpace(title) || !string.IsNullOrWhiteSpace(message);
            }

            private void OnLoadingProgress(float progress, string _)
            {
                LastLoadingProgress = progress;

                var loaded = progress >= 1;

                SetLoaded(loaded);
            }

            private void OnCameraModeChanged(CameraManager.C_CameraMode prev, CameraManager.C_CameraMode mode)
            {
                SetCameraMode(mode);
            }

            private void SetVisibility()
            {
                SetHidden(UIState.IsDisabled());
                SetGameViewHidden(!UIState.IsActive());
            }

            [SapTarget]
            private void OnDrag(bool dragging)
            {
                SetDragging(dragging);

                if (!dragging)
                {
                    LastDraggingFrame = UnityEngine.Time.frameCount;
                }
            }

            [SapTarget]
            private void OnContextMenu(bool showing)
            {
                SetShowingContextMenu(showing);

                ProcessingEscapeKey = showing || State.showingDropdownMenu;
                OnContextMenuOpen?.Invoke(showing);
            }

            [SapTarget]
            private void OnDropdownMenu(bool showing)
            {
                SetShowingDropdownMenu(showing);

                ProcessingEscapeKey = showing || State.showingContextMenu;
            }
        }

        [RishValueType]
        public struct RootProps
        {
            public RishString recoveryTitle;
            public RishString recoveryMessage;
        }

        [RishValueType]
        public struct RootState
        {
            public bool loaded;
            public BuildModeCode buildMode;
            public BuildingHUD.Tabs buildPanelTabs;

            public bool dragging;
            public bool showingContextMenu;
            public bool showingDropdownMenu;
            public bool hidden;
            public bool gameViewHidden;
            public bool isDialogueOpen;
            public CameraManager.C_CameraMode cameraMode;
        }
    }
}