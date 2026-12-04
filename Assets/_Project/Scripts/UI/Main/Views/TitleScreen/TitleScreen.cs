using System;
using System.Collections;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen : RishElement<NoProps, TitleScreenState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.OnConnect += SpacetimeService_OnConnect;
            SpacetimeService.OnDisconnect += SpaceTimeService_OnDisconnect;
            GameInitializer.onLoadingProgress += GameInitializer_OnLoadingProgress;
            GameInitializer.OnDisconnectToTitleScreen += GameInitializer_OnDisconnectToTitleScreen;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.OnConnect -= SpacetimeService_OnConnect;
            SpacetimeService.OnDisconnect -= SpaceTimeService_OnDisconnect;
            GameInitializer.onLoadingProgress -= GameInitializer_OnLoadingProgress;
            GameInitializer.OnDisconnectToTitleScreen -= GameInitializer_OnDisconnectToTitleScreen;
        }

        void IPropsListener.PropsDidChange()
        {
            if (SpacetimeService.conn?.IsActive ?? false)
            {
                SetScreen(Screen.Loading);
                return;
            }

#if UNITY_EDITOR
            if (UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.QUICKSTART_SKIP_LANDDING_PAGE, false))
            {
                SetScreen(Screen.Login);
            }
#endif
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => DropdownContext.Create(
            name: "title-screen",
            className: new ClassName
            {
                "absolute-fill",
                "dark-mode",
                "themed",
                "text-azure"
            },
            children: new Children
            {
                State.screen switch
                {
                    Screen.Landing => LandingScreen.Create(dismissAction: Sappy.ShowLoginScreen),
                    Screen.Login => LoginScreen.Create(
                        loadingScreenAction: Sappy.ShowLoadingScreen,
                        onOverlay: SappyState.SetOverlay),
                    Screen.Loading => State.loadingProgress is > 0f and < 1f
                        ? LoadingScreen.Create(
                            progress: State.loadingProgress,
                            message: State.loadingMessage,
                            disconnectedAction: Sappy.ShowLoginScreen,
                            onOverlay: SappyState.SetOverlay)
                        : Element.Null
                },
                Modal.Overlay.Create( // TODO: Should use OverlayContext
                    className: "modal-overlay",
                    border: State.overlay.border,
                    content: State.overlay.content,
                    minHeight: State.overlay.minHeight),
                State.screen is Screen.Landing or Screen.Login
                    ? P.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "m-2",
                            "right-0",
                            "bottom-0"
                        },
                        text: BuildVersion.StaticDisplayString)
                    : Element.Null
            });

        private void SpacetimeService_OnConnect(DbConnection dbConnection, Identity identity, string authToken) => dbConnection.Reducers.OnPlayerQueueJoin += Reducers_OnPlayerQueueJoin;

        private void SpaceTimeService_OnDisconnect(DbConnection dbConnection, Exception exception) => dbConnection.Reducers.OnPlayerQueueJoin -= Reducers_OnPlayerQueueJoin;

        private void Reducers_OnPlayerQueueJoin(ReducerEventContext ctx)
        {
            if (ctx.Event.CallerIdentity != GameInitializer.Shared.LoggedInUser.Identity)
            {
                return;
            }

            if (ctx.Event.Status is Status.Failed(var reason))
            {
                using (ManagedContext.New())
                {
                    SetOverlay(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = ErrorOverlay.Create(
                            title: "We encountered an error",
                            description: reason,
                            disconnectedAction: () => SetOverlay(default(ModalOverlay)))
                    });
                }
                return;
            }

            if (SpacetimeService.conn.Db.PlayerQueueState.EntityId.Find(GameInitializer.LocalEntityId) == null)
            {
                ShowLoadingScreen();
                return;
            }

            using (ManagedContext.New())
            {
                SetOverlay(new ModalOverlay
                {
                    border = RTLDetails.Simple(),
                    content = QueueOverlay.Create(
                        loadingAction: StartLoading,
                        leaveAction: LeaveQueue)
                });
            }
        }

        private void GameInitializer_OnLoadingProgress(float value, string message)
        {
            SetLoadingProgress(value);
            SetLoadingMessage(message);
            if (value > 0f && value < 1f)
            {
                ShowLoadingScreen();
            }
        }

        private void GameInitializer_OnDisconnectToTitleScreen() => ShowLoginScreen();

        [SapTarget]
        private void ShowLoginScreen() => SetScreen(Screen.Login);

        [SapTarget]
        private void ShowLoadingScreen() => SetScreen(Screen.Loading);

        private void StartLoading()
        {
            SetOverlay(default(ModalOverlay));
            ShowLoadingScreen();
        }

        private void LeaveQueue()
        {
            if (GameInitializer.Shared.PreviousRegionId != 0)
            {
                GameInitializer.Shared.CancelRegionTransfer();
                SetOverlay(default(ModalOverlay));
                return;
            }

            RequestManager.Shared.PlayerQueueLeave();
            SharedGameObject.Instance.StartCoroutine(DisconnectNextFrame());
        }

        private IEnumerator DisconnectNextFrame()
        {
            yield return null;
            GameInitializer.Shared.DisconnectToTitleScreen();

            ShowLoginScreen();
            SetOverlay(default(ModalOverlay));
        }
    }

    [RishValueType]
    public struct TitleScreenState
    {
        public TitleScreen.Screen screen;
        public float loadingProgress;
        public RishString loadingMessage;
        public ModalOverlay overlay; // TODO: We should use takeovers
    }
}