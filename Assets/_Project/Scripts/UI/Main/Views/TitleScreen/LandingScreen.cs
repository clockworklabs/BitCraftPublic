using System;
using Motion;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class LandingScreen : RishElement<LandingScreenProps>, IMountingListener
        {
            public static event Action Dismissed;

            void IMountingListener.ElementDidMount()
            {
                InputSystem.onAnyButtonPress.Where(_ => Application.isFocused).CallOnce(OnAnyButtonPressed);
            }

            void IMountingListener.ElementWillUnmount()
            {
            }

            protected override Element Render() => ScreenBackground.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "justify-content-center",
                    "align-items-center"
                },
                children: new Children
                {
                    Image.Create(
                        className: "absolute-fill",
                        spriteAddress: "UI/title-menu-overlay"),
                    Spritesheet.Create(
                        className: "absolute-fill",
                        spriteAddress: "titlescreen_2024_0130_01",
                        frames: new FramesRange(1000, 1029),
                        framesPerSecond: 30,
                        loop: true,
                        scaleMode: ScaleMode.ScaleAndCrop,
                        useMultipleSprites: true,
                        intervalDelay: 3.0f),
                    Div.Create(
                        children: new Children
                        {
                            Image.Create(
                                className: "title-screen-landing-screen-logo",
                                spriteAddress: "UI/title-logo"),
                            MotionDiv.Create(
                                initial: new Initial
                                {
                                    color = Color.white,
                                    opacity = 1
                                },
                                animate: new Target
                                {
                                    opacity = 0,
                                    transition = new Transition
                                    {
                                        color = new Tween
                                        {
                                            duration = 20 / 60f,
                                            ease = Ease.Linear
                                        },
                                        repeat = new Repeat
                                        {
                                            count = -1,
                                            loopType = LoopType.PingPong
                                        }
                                    },
                                },
                                children: H4.Create(
                                    className: "text-center",
                                    text: "Press any button to start"))
                        })
                });

            private void OnAnyButtonPressed(InputControl obj)
            {
                Dismissed?.Invoke();
                Props.dismissAction?.Invoke();
            }
        }

        [RishValueType]
        public struct LandingScreenProps
        {
            [IgnoreComparison]
            public Action dismissAction;
        }
    }
}