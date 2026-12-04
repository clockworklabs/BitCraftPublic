using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class LoadingScreen : RishElement<LoadingScreenProps>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                GeneralTransactionHandler.OnTransactionErrorEvent += GeneralTransactionHandler_OnTransactionErrorEvent;
            }
            void IMountingListener.ElementWillUnmount()
            {
                GeneralTransactionHandler.OnTransactionErrorEvent -= GeneralTransactionHandler_OnTransactionErrorEvent;
            }

            protected override Element Render() => ScreenBackground.Create(
                className: "absolute-fill",
                children: new Children
                {
                    Image.Create(
                        className: "absolute-fill",
                        spriteAddress: "UI/Loading/loading-overlay"),
                    GameInitializer.Shared.ShowReconnectScreen || Props.message == "Reconnecting" ?
                    Div.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-center",
                            "justify-content-center"
                        },
                        children: VStack.Create(
                            className: "align-items-center",
                            gap: 4,
                            children: new Children
                            {
                                Spinner.Create(text: "Reconnecting..."),
                                SmallButton.Create(label: "Disconnect", action: GameInitializer.Shared.DisconnectToTitleScreen)
                            })
                    ):
                    HStack.Create(
                        className: new ClassName
                        {
                            "title-screen-loading-screen",
                            "justify-content-between",
                            "align-items-end"
                        },
                        children: new Children
                        {
                            VStack.Create(
                                className: "title-screen-loading-screen-info",
                                gap: 4,
                                children: new Children
                                {
                                    HStack.Create(
                                        className: "align-items-center",
                                        gap: 4,
                                        children: new Children
                                        {
                                            Image.Create(
                                                className: "title-screen-loading-screen-icon",
                                                spriteAddress: "UI/Loading/loading-icon"),
                                            VStack.Create(
                                                gap: 2,
                                                children: new Children
                                                {
                                                    H5.Create(
                                                        className: "text-sand",
                                                        text: "Loading"),
                                                    P.Create(
                                                        className: "text-white",
                                                        text: Props.message)
                                                })
                                        }),
                                    ProgressBar.Create(
                                        value: Props.progress,
                                        color: ProgressBar.Color.Yellow)
                                }),
                            Image.Create(
                                className: new ClassName
                                {
                                    "title-screen-loading-screen-logo",
                                    "tint-white--5"
                                },
                                spriteAddress: "UI/Loading/loading-logo")
                        })
                }
            );

            private void GeneralTransactionHandler_OnTransactionErrorEvent(string title, string description)
            {
                if (Dimensions.IsChangingDimensions || Dimensions.LastDimensionChangeTime <= Time.time + 1f)
                {
                    UIState.ShowBannerNotification(description, NotificationSeverity.ReducerError);
                    return;
                }

                using (ManagedContext.New())
                {
                    ShowOverlay(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = ErrorOverlay.Create(
                            title: "We encountered an error",
                            description: description,
                            disconnectedAction: OnDisconnected)
                    });
                }
            }

            private void OnDisconnected()
            {
                Props.disconnectedAction?.Invoke();
                ShowOverlay(default);
            }

            private void ShowOverlay(ModalOverlay overlay) => Props.onOverlay?.Invoke(overlay);
        }

        [RishValueType]
        public struct LoadingScreenProps
        {
            public float progress;
            public RishString message;

            [IgnoreComparison]
            public Action disconnectedAction;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}