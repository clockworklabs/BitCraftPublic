using System;
using System.Text.RegularExpressions;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class Dialogue : RishElement<DialogueProps, DialogueState>, IMountingListener
    {
        private DialogueContext Context { get; set; }
        private CountdownId SkipProtectionCountdown { get; set; }

        void IMountingListener.ElementDidMount()
        {
            Context = GetFirstAncestorOfType<DialogueContext>();
            RegisterCallback<PointerDownEvent>(OnClick);
            RegisterCallback<KeyDownEvent>(OnKeyDown);
            Focusable();
            Focus();
            SkipProtectionCountdown.Stop();
            SkipProtectionCountdown = DoMotion.Countdown(1.0f, Sappy.EndSkipProtection);
        }

        void IMountingListener.ElementWillUnmount()
        {
            SkipProtectionCountdown.Stop();
            UnregisterCallback<PointerDownEvent>(OnClick);
            UnregisterCallback<KeyDownEvent>(OnKeyDown);
        }

        protected override Element Render()
        {
            var dialogueBox = Div.Create(
                className: new ClassName
                {
                    "dialogue-box",
                    "position-absolute",
                    "bottom-0",
                    "left-50",
                    "translate-x",
                    "mb-5",
                },
                children: new Children
                {
                    Image.Create(
                        className: new ClassName{
                            "tint-paper",
                            "themed",
                            "absolute-fill"
                        },
                        spriteAddress: "UI/dialogue-container-background"
                    ),
                    Image.Create(
                        className: new ClassName{
                            "dialogue-container-rtl",
                            "tint-wine--2",
                            "themed",
                            "position-absolute",
                            "translate-middle",
                            "top-50",
                            "left-50"
                        },
                        spriteAddress: "UI/dialogue-container-rtl"),
                    FadeDiv.Create(
                        className: "dialogue-text",
                        visible: true,
                        children: P.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "text-ellipsis",
                                "text-middle-center",
                                "text-azure",
                                "themed",
                            },
                            text: Props.text,
                            enableRichText: true,
                            parseHyperlinks: true)),
                    Div.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "translate-x",
                            "left-50",
                            "dialogue-header-container",
                        },
                        children: new Children
                        {
                            Image.Create(className: "absolute-fill", spriteAddress: "UI/dialogue-header-container"),
                            H4.Create(
                                className: new ClassName
                                {
                                    "pt-3",
                                    "px-4",
                                    "text-middle-center",
                                    "text-paper"
                                },
                                text:Props.speakerName)
                        }),
                    Image.Create(
                        spriteAddress: "UI/dialogue-arrow-container",
                        className: new ClassName
                        {
                            "position-absolute",
                            "translate-x",
                            "left-50",
                            "dialogue-proceed-button",
                            "justify-content-center",
                            "align-items-center",
                            "text-azure",
                            "tint-paper",
                            "themed"
                        },
                        children: Icon.Create(size:4, symbol:BasicIcons.ChevronDown)),
                });

            var dialogueOptions = Props.HasOptions
                ? DialogueOptions.Create(options: Props.options, dismissDialogueAction: Sappy.Dismiss)
                : Element.Null;

            return Div.Create(
                name: "dialogue",
                className: new ClassName
                {
                    "pointer-detection",
                    "absolute-fill"
                },
                children: new Children
                {
                    dialogueBox,
                    dialogueOptions
                }
            );
        }

        private void OnClick(PointerDownEvent evt)
        {
            if (Props.HasOptions)
            {
                return;
            }

            // Disallow MMB for skipping.
            if (evt.button == 2)
            {
                return;
            }

            // Skip protection
            if (!State.readyToDismiss)
            {
                return;
            }

            Dismiss();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            var keyCode = evt.keyCode;

            if (Props.HasOptions)
            {
                if (keyCode == KeyCode.Escape)
                {
                    Dismiss();
                    return;
                }

                var dialogueOptionIndex = (int)keyCode - (int)KeyCode.Alpha0 - 1;
                if (dialogueOptionIndex < 0 || dialogueOptionIndex >= Props.options.Count)
                {
                    return;
                }

                Props.options[dialogueOptionIndex].action?.Invoke();
                Dismiss();
                return;
            }

            if (!HasFocus)
            {
                return;
            }

            if (!ExecuteAction(keyCode) && keyCode is not (KeyCode.Space or KeyCode.Escape or KeyCode.Return))
            {
                return;
            }


            Dismiss();
        }

        [SapTarget]
        private void Dismiss()
        {
            Props.dismissAction?.Invoke();
            Context?.DismissDialogue();
        }

        [SapTarget]
        private void EndSkipProtection()
        {
            SetReadyToDismiss(true);
        }

        private bool ExecuteAction(KeyCode code)
        {
            var text = Props.text.ToString();
            switch (code)
            {
                case KeyCode.V:
                    if (Regex.Matches(text, @"try opening your.*Vault", RegexOptions.IgnoreCase).Count > 0)
                    {
                        UIState.Open(ModalType.Vault);
                        return true;
                    }

                    break;
                case KeyCode.M:
                    if (!CameraController.Instance.ShowingMap && Regex.Matches(text, @"open your.*Map", RegexOptions.IgnoreCase).Count > 0)
                    {
                        CameraController.Instance.GoToWorld();
                        return true;
                    }

                    break;
                case KeyCode.Y:
                    if (Regex.Matches(text, @"Open up your.*Achievement", RegexOptions.IgnoreCase).Count > 0)
                    {
                        UIState.Open(ModalType.Achievements);
                        return true;
                    }

                    break;
            }

            return false;
        }
    }

    [RishValueType]
    public struct DialogueProps
    {
        public ulong id;
        public DialogueSource speaker;
        public RishString speakerName;
        public RishString text;
        public RishList<DialogueOptionProps> options;

        [IgnoreComparison]
        public Action dismissAction;

        public bool HasOptions => options.Count > 0;
    }

    [RishValueType]
    public struct DialogueState
    {
        public bool readyToDismiss;
    }
}