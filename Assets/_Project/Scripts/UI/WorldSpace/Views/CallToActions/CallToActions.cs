using System;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class CallToActions : RishElement, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            UIState.OnCallToActionsStateChange += Dirty;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnCallToActionsStateChange -= Dirty;
        }

        protected override Element Render()
        {
            var children = new Children();
            for (int i = 0, n = UIState.CallToActionsCount; i < n; i++)
            {
                var callToAction = UIState.GetCallToAction(i);
                children.Add(CallToAction.Create(
                    ownerId: callToAction.ownerId,
                    hexTile: callToAction.hexTile,
                    requestedControls: callToAction.requestedControls));
            }

            return Div.Create(
                name: "call-to-actions",
                className: new ClassName {
                    "absolute-fill",
                    "text-white",
                    "text-drop-shadow"
                },
                children: children);
        }

        // TODO: This should be in a separate file
        // TODO: We need to revisit this element, separate into smaller files and get rid of the function and property
        public partial class CallToAction : RishElement<CallToActionProps>
        {
            [RequiresManagedContext]
            private Element ShiftRightClickControls => HStack.Create(
                className: "align-items-center",
                gap: 2,
                children: new Children {
                    KeyboardControl.Create(keyCode: KeyCode.LeftShift),
                    H1.Create(text: "+"),
                    MouseControl.Create(input: MouseControlProps.Input.RightClick),
                }
            );

            protected override Element Render() => WorldSpaceElement.Create(
                key: Props.ownerId,
                hexTile: Props.hexTile,
                offset: Vector3.up * 2,
                inScreen: new AnchoredElement
                {
                    anchor = Anchor.Bottom,
                    element = VStack.Create(
                        className: new ClassName
                        {
                            "align-items-center",
                            "text-center",
                            "text-white",
                            "text-drop-shadow"
                        },
                        gap: 2,
                        children: new Children
                        {
                            Props.requestedControls == Controls.ShiftRightClick ? ShiftRightClickControls
                                : MouseControl.Create(
                                    animated: true,
                                    input: Props.requestedControls switch
                                    {
                                        Controls.LeftClick => MouseControlProps.Input.LeftClick,
                                        Controls.MiddleClick => MouseControlProps.Input.MiddleClick,
                                        Controls.LeftClickInteract => MouseControlProps.Input.LeftClick,
                                        Controls.ShiftRightClick => MouseControlProps.Input.RightClick,
                                        Controls.RightClick => MouseControlProps.Input.RightClick,
                                        _ => throw new ArgumentOutOfRangeException()
                                    },
                                    hold: Props.requestedControls == Controls.RightClick,
                                    state: MouseControlProps.State.Normal),
                            H6.Create(
                                text: Props.requestedControls switch
                                {
                                    Controls.LeftClick => "Left Click",
                                    Controls.MiddleClick => "Middle Click",
                                    Controls.LeftClickInteract => "Left click to\nquick interact",
                                    Controls.ShiftRightClick => "Shift + Right click\nto choose interaction",
                                    Controls.RightClick => "Right click to\n quick interact",
                                    _ => throw new ArgumentOutOfRangeException()
                                },
                                parseEscapeSequences: true)
                        })
                },
                offScreen: new AnchoredElement
                {
                    anchor = Anchor.Centered,
                    element = Div.Create(
                        className: new ClassName
                        {
                            "cta-off-screen",
                            "align-items-center",
                            "justify-content-center",
                            "text-white",
                            "text-drop-shadow"
                        },
                        children: Icon.Create(size: 6, symbol: SimplifiedIcons.Tutorials))
                });

            [RequiresManagedContext]
            private static Element AnimatedContainerElement(AnimatedContainerProps props) => MotionDiv.Create(
                className: props.className,
                initial: new Initial
                {
                    opacity = 0,
                    scale = new Vector3(0, 0, 1)
                },
                animate: new Target
                {
                    opacity = 1,
                    scale = Vector3.one,
                    transition = new Transition
                    {
                        opacity = new Tween
                        {
                            duration = 0.15f,
                            ease = Ease.Quad
                        }
                    }
                },
                exit: new Target
                {
                    opacity = 0,
                    scale = new Vector3(0, 0, 1),
                    transition = new Transition
                    {
                        opacity = new Tween
                        {
                            duration = 0.15f,
                            ease = Ease.Quad
                        }
                    }
                },
                children: props.children);

            [RishValueType]
            public struct AnimatedContainerProps
            {
                public ClassName className;
                public Children children;
            }
        }

        [RishValueType]
        public struct CallToActionProps
        {
            public ulong ownerId;
            public SmallHexTile hexTile;
            public Controls requestedControls;
        }
    }
}