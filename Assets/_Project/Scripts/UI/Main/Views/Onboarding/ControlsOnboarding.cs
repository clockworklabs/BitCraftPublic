using BitCraft.Onboarding.New;
using RishUI;
using Roots;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ControlsOnboarding : RishElement<NoProps>
    {
        protected override Element Render()
        {
            return Div.Create(
                name: "controls-onboarding",
                className: new ClassName
                {
                    "absolute-fill",
                    "text-white",
                    "text-drop-shadow"
                },
                children: new Children {
                   CameraRotationOnboarding.Create(),
                   CameraZoomOnboarding.Create(),
                   CameraResetOnboarding.Create(),
                   ClickToMoveOnboarding.Create(),
                   HoldToMoveOnboarding.Create(),
                   SprintOnboarding.Create()
                });
        }

        private partial class OnboardingGroup : RishElement<OnboardingGroupProps>
        {
            protected override Element Render()
            {
                if (!Props.content.IsValid)
                {
                    return Element.Null;
                }

                return MotionDiv.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "w-100",
                        "mx-auto"
                    },
                    initial: new Initial
                    {
                        opacity = 0
                    },
                    animate: new Target
                    {
                        opacity = 1
                    },
                    exit: new Target
                    {
                        opacity = 0
                    },
                    children: VStack.Create(
                        className: "align-items-center",
                        gap: 5,
                        children: new Children {
                            Props.title.IsEmpty ? Element.Null : H5.Create(text: Props.title),
                            Props.content
                        }));
            }
        }

        [RishValueType]
        public struct OnboardingGroupProps
        {
            public RishString title;
            public Element content;
        }

        private partial class CameraRotationOnboarding : RishElement<NoProps, CameraRotationOnboardingState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                CameraController.Instance.OnRotated += OnCameraRotated;
                ShowControlsUI.OnShowControlUIExecuted += OnShow;
            }

            void IMountingListener.ElementWillUnmount()
            {
                CameraController.Instance.OnRotated -= OnCameraRotated;
                ShowControlsUI.OnShowControlUIExecuted -= OnShow;
            }

            protected override Element Render()
            {
                if (!State.show)
                {
                    return Element.Null;
                }

                return OnboardingGroup.Create(
                    title: "To rotate your camera",
                    content: SettingsContent.KeybindingsScreen.MostRecentlySetScheme == SettingsContent.ControlSchemeOverlay.ControlScheme.WASD ?
                        VStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children {
                                MouseControl.Create(new MouseControlProps
                                {
                                    state = State.rotationInProgress ? MouseControlProps.State.Highlighted : MouseControlProps.State.Normal,
                                    input = MouseControlProps.Input.RightClick
                                }),
                                H6.Create(text: "Hold + Drag")
                            })
                        : HStack.Create(
                            className: "align-items-center",
                            gap: 6,
                            children: new Children {
                                VStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children {
                                        KeyboardControl.WASDGroup.Create(
                                            mode: KeyboardControl.WASDGroup.Mode.ArrowKeys,
                                            state: State.rotationInProgress
                                                ? KeyboardControlProps.State.Highlighted
                                                : KeyboardControlProps.State.Normal
                                        ),
                                        H6.Create(text: "Arrow Keys")
                                    }),
                                H6.Create(text: "or"),
                                VStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children {
                                        MouseControl.Create(new MouseControlProps
                                        {
                                            state = State.rotationInProgress ? MouseControlProps.State.Highlighted : MouseControlProps.State.Normal,
                                            input = MouseControlProps.Input.MiddleClick
                                        }),
                                        H6.Create(text: "Hold + Drag")
                                    })
                            }));
            }

            private void OnCameraRotated() => SetRotationInProgress(true);

            private void OnShow(bool show, ShowControlsUI.ControlUIType uiType)
            {
                if (uiType != ShowControlsUI.ControlUIType.CameraRotation)
                {
                    return;
                }

                SetShow(show);
            }
        }

        [RishValueType]
        public struct CameraRotationOnboardingState
        {
            public bool show;
            public bool rotationInProgress;
        }

        private partial class CameraZoomOnboarding : RishElement<NoProps, CameraZoomOnboardingState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                CameraController.Instance.OnZoomed += OnCameraZoomed;
                ShowControlsUI.OnShowControlUIExecuted += OnShow;
            }

            void IMountingListener.ElementWillUnmount()
            {
                CameraController.Instance.OnZoomed -= OnCameraZoomed;
                ShowControlsUI.OnShowControlUIExecuted -= OnShow;
            }

            protected override Element Render()
            {
                if (!State.show)
                {
                    return Element.Null;
                }

                return OnboardingGroup.Create(
                    title: "To zoom your camera",
                    content: VStack.Create(
                        gap: 2,
                        className: "align-items-center",
                        children: new Children
                        {
                            MouseControl.Create(
                                state: State.zoomInProgress ? MouseControlProps.State.Highlighted : MouseControlProps.State.Normal,
                                input: MouseControlProps.Input.Scroll),
                            H6.Create(text: "Scroll")
                        }));
            }

            private void OnCameraZoomed() => SetZoomInProgress(true);

            private void OnShow(bool show, ShowControlsUI.ControlUIType uiType)
            {
                if (uiType != ShowControlsUI.ControlUIType.CameraZoom)
                {
                    return;
                }

                SetShow(show);
            }
        }

        [RishValueType]
        public struct CameraZoomOnboardingState
        {
            public bool show;
            public bool zoomInProgress;
        }

        private partial class CameraResetOnboarding : RishElement<NoProps, CameraResetOnboardingState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                ShowControlsUI.OnShowControlUIExecuted += OnShow;
            }

            void IMountingListener.ElementWillUnmount()
            {
                ShowControlsUI.OnShowControlUIExecuted -= OnShow;
            }

            protected override Element Render()
            {
                if (!State.show)
                {
                    return Element.Null;
                }

                return OnboardingGroup.Create(
                    title: "To reset your camera",
                    content: HStack.Create(
                        className: "align-items-center",
                        gap: 6,
                        children: new Children {
                                VStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        KeyboardControl.Create(keyCode: KeyCode.Z),
                                        H6.Create(text: "Press")
                                    }),
                                // H5.Create(text: "or"),
                                // VStack.Create(
                                //     className: "align-items-center",
                                //     gap: 2,
                                //     children: new Children
                                //     {
                                //         MouseControl.Create(input: MouseControlProps.Input.MiddleClick),
                                //         H6.Create(text: "Click")
                                //     })
                        }));
            }

            private void OnShow(bool show, ShowControlsUI.ControlUIType uiType)
            {
                if (uiType != ShowControlsUI.ControlUIType.CameraReset)
                {
                    return;
                }

                SetShow(show);
            }
        }

        [RishValueType]
        public struct CameraResetOnboardingState
        {
            public bool show;
        }

        private partial class ClickToMoveOnboarding : RishElement<NoProps, ClickToMoveOnboardingState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                ShowControlsUI.OnShowControlUIExecuted += OnShow;
                PlayerActionController.Shared.OnGroundClick += OnMove;
            }

            void IMountingListener.ElementWillUnmount()
            {
                ShowControlsUI.OnShowControlUIExecuted -= OnShow;
                PlayerActionController.Shared.OnGroundClick -= OnMove;
            }

            protected override Element Render()
            {
                if (!State.show)
                {
                    return Element.Null;
                }

                return OnboardingGroup.Create(
                    title: "To move",
                    content: VStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: SettingsContent.KeybindingsScreen.MostRecentlySetScheme == SettingsContent.ControlSchemeOverlay.ControlScheme.WASD ?
                            VStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: KeyboardControl.WASDGroup.Create(
                                mode: KeyboardControl.WASDGroup.Mode.WASD,
                                state: State.highlight
                                    ? KeyboardControlProps.State.Highlighted
                                    : KeyboardControlProps.State.Normal
                            ))
                            : new Children
                            {
                                MouseControl.Create(
                                    state: State.highlight ? MouseControlProps.State.Highlighted : MouseControlProps.State.Normal,
                                    input: MouseControlProps.Input.LeftClick,
                                    animated: true),
                                H6.Create(text: "Click")
                            }));
            }

            private void OnShow(bool show, ShowControlsUI.ControlUIType uiType)
            {
                if (uiType != ShowControlsUI.ControlUIType.ClickToMove)
                {
                    return;
                }

                SetShow(show);
            }

            private void OnMove(FloatHexTile tile) => SetHighlight(true);
        }

        [RishValueType]
        public struct ClickToMoveOnboardingState
        {
            public bool show;
            public bool highlight;
        }

        private partial class HoldToMoveOnboarding : RishElement<NoProps, HoldToMoveOnboardingState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                ShowControlsUI.OnShowControlUIExecuted += OnShow;
                PlayerActionController.Shared.OnGroundClick += OnMove;
            }

            void IMountingListener.ElementWillUnmount()
            {
                ShowControlsUI.OnShowControlUIExecuted -= OnShow;
                PlayerActionController.Shared.OnGroundClick -= OnMove;
            }

            protected override Element Render()
            {
                if (!State.show)
                {
                    return Element.Null;
                }

                return OnboardingGroup.Create(
                    title: "To keep moving",
                    content: VStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            MouseControl.Create(
                                state: State.highlight ? MouseControlProps.State.Highlighted : MouseControlProps.State.Normal,
                                input: MouseControlProps.Input.LeftClick,
                                animated: true,
                                hold: true),
                            H6.Create(text: "Click + Hold")
                        }));
            }

            private void OnShow(bool show, ShowControlsUI.ControlUIType uiType)
            {
                if (uiType != ShowControlsUI.ControlUIType.HoldToMove)
                {
                    return;
                }

                SetShow(show);
            }

            private void OnMove(FloatHexTile tile)
            {
                SetHighlight(true);
            }
        }

        [RishValueType]
        public struct HoldToMoveOnboardingState
        {
            public bool show;
            public bool highlight;
        }

        private partial class SprintOnboarding : RishElement<NoProps, SprintOnboardingState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                ShowControlsUI.OnShowControlUIExecuted += OnShow;
                UIState.OnTogglableUIStateChanged += UpdateHighlight;
            }

            void IMountingListener.ElementWillUnmount()
            {
                ShowControlsUI.OnShowControlUIExecuted -= OnShow;
                UIState.OnTogglableUIStateChanged -= UpdateHighlight;
            }

            protected override Element Render()
            {
                if (!State.show)
                {
                    return Element.Null;
                }

                return OnboardingGroup.Create(
                    title: "To sprint",
                    content: VStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            KeyboardControl.Create(
                                state: State.highlight ? KeyboardControlProps.State.Highlighted : KeyboardControlProps.State.Normal,
                                keyCode: KeyCode.Space),
                            H6.Create(text: "Press Space to toggle sprinting")
                        }));
            }

            private void OnShow(bool show, ShowControlsUI.ControlUIType uiType)
            {
                if (uiType != ShowControlsUI.ControlUIType.Sprint)
                {
                    return;
                }

                SetShow(show);
            }

            private void UpdateHighlight()
            {
                // This would make the "Space" text almost invisible once pressed twice. For this tutorial, we want
                // the label to be readable at all time since we can toggle it on and off.
                /*
                var state = GetState(false);
                state.highlight = UIState.IsOn(TogglableUI.SprintButton);
                State = state;
                */
            }
        }

        [RishValueType]
        public struct SprintOnboardingState
        {
            public bool show;
            public bool highlight;
        }
    }
}