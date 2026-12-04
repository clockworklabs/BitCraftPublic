using System;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using RishUI;
using RishUI.Events;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class QuestItem : RishElement<QuestItemProps, QuestItemState>, IMountingListener, IPropsListener
        {
            public QuestItem()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate += QuestChainState_OnUpdate;
                QuestChainManager.OnQuestChainManagerUpdate += Setup;
                QuestRunner.OnQuestTasksUpdated += QuestRunner_OnQuestTasksUpdated;
                ActionsRunner.OnDescriptionChanged += ActionsRunner_OnDescriptionChanged;
                TakeoverDialogueChain.OnEntered += TakeoverDialogueChain_OnChanged;
                TakeoverDialogueChain.OnExited += TakeoverDialogueChain_OnChanged;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
                SpacetimeService.conn.Db.QuestChainState.OnUpdate -= QuestChainState_OnUpdate;
                QuestChainManager.OnQuestChainManagerUpdate -= Setup;
                QuestRunner.OnQuestTasksUpdated -= QuestRunner_OnQuestTasksUpdated;
                ActionsRunner.OnDescriptionChanged -= ActionsRunner_OnDescriptionChanged;
                TakeoverDialogueChain.OnEntered -= TakeoverDialogueChain_OnChanged;
                TakeoverDialogueChain.OnExited -= TakeoverDialogueChain_OnChanged;
            }

            void IPropsListener.PropsDidChange()
            {
                SetOpacity(UserPrefs.TrackingBackgroundOpacity);
                Setup();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render()
            {
                var tasks = new Children();

                foreach (var task in State.tasks)
                {
                    tasks.Add(HStack.Create(
                                  gap: 2,
                                  children: new Children
                                  {
                                      Icon.Create(
                                          className: "text-white",
                                          size: 1,
                                          symbol: BasicIcons.ChevronRight),
                                      P.Create(
                                          className: new ClassName
                                          {
                                              task.complete ? "text-white--5" : "text-white",
                                              "pointer-detection",
                                          },
                                          text: task.complete ? $"<s>{task.description}</s>" : task.description.ToString(),
                                          enableRichText: true,
                                          parseHyperlinks: true)
                                  }));
                }

                return VStack.Create(
                    className: "m-3",
                    gap: 2,
                    children: new Children
                    {
                        Square.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "m-n3",
                                $"tint-wine--{Mathf.RoundToInt(State.opacity * 100)}",
                            },
                            radius: 3,
                            children: Roots.Image.Create(
                                className: "h-100",
                                spriteAddress: "UI/tracking-container-complex-rtl")),
                        HStack.Create(
                            className: new ClassName
                            {
                                "quest-item-header",
                                "justify-content-between",
                            },
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "text-white",
                                        "align-items-center",
                                    },
                                    gap: 2,
                                    children: new Children
                                    {
                                        Icon.Create(
                                            size: 3,
                                            symbol: SimplifiedIcons.Quests),
                                        H6.Create(text: State.name),
                                    }),
                                Roots.Div.Create(
                                    className: State.showUntrackButton ? string.Empty : "hidden",
                                    children: SmallButton.Create(
                                        context: UIContext.HUD,
                                        icon: BasicIcons.Cross,
                                        action: Sappy.OnUntrackButtonClicked))
                            }),
                        !State.description.IsEmpty
                            ? P.Create(
                                className: new ClassName
                                {
                                    "text-white",
                                    "pointer-detection"
                                },
                                text: State.description,
                                enableRichText: true,
                                parseHyperlinks: true)
                            : Element.Null,
                        tasks.Count > 0
                            ? new Children
                            {
                                FlexibleRTL.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "alpha-10"
                                    },
                                    context: UIContext.HUD),
                                VStack.Create(
                                    gap: 2,
                                    children: tasks),
                                !State.taskSuffix.IsEmpty
                                    ? FlexibleRTL.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "alpha-10"
                                        },
                                        context: UIContext.HUD)
                                    : Element.Null,
                            }
                            : Element.Null,
                        !State.taskSuffix.IsEmpty
                            ? QuestHint.Create(text: State.taskSuffix)
                            : Element.Null,
                        !State.dialogueStatus.IsEmpty
                            ? QuestHint.Create(text: State.dialogueStatus)
                            : Element.Null,
                        State.showHandInHint
                            ? P.Create(
                                className: "text-yellow",
                                text: $"<b>Press</b> <style=inline-icon-2>{InputActionUtils.GetIconDisplayString(HotkeysActions.Hotkeys.QuestLog, false)}</style> <b>to turn in quest</b>",
                                enableRichText: true)
                            : Element.Null,
                        !State.buttonText.IsEmpty
                            ? SmallButton.Create(
                                context: UIContext.HUD,
                                label: State.buttonText,
                                action: State.buttonCallback)
                            : Element.Null
                    });
            }

            private void OnHoverStart(HoverStartEvent evt) => SetShowUntrackButton(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetShowUntrackButton(false);

            private void QuestChainState_OnUpdate(EventContext context, QuestChainState oldRow, QuestChainState newRow)
            {
                if (newRow.EntityId == Props.entityId)
                {
                    Setup();
                }
            }

            private void QuestRunner_OnQuestTasksUpdated(System.Collections.Generic.List<OnboardingQuestTask> tasks) => Setup();
            private void ActionsRunner_OnDescriptionChanged(string description) => Setup();
            private void TakeoverDialogueChain_OnChanged(TakeoverDialogueChain chain) => Setup();

            private void Setup()
            {
                var questChainState = SpacetimeService.conn.Db.QuestChainState.EntityId.Find(Props.entityId);
                if (questChainState == null || !QuestChainManager.Registry.QuestChains.TryGetValue(questChainState.QuestChainDescId, out var questChain))
                {
                    return;
                }

                SetName(questChain.QuestChainName);
                SetDescription(questChainState, questChain);
            }

            private void SetDescription(QuestChainState questChainState, QuestChain questChain)
            {
                using (ManagedContext.New())
                {
                    var tasks = new RishList<QuestItemTask>();
                    RishString description = "";
                    RishString taskSuffix = "";
                    RishString dialogueStatus = "";
                    var showHandInHint = questChainState.StageId == QuestChain.ReadyForHandInStageId;
                    RishString buttonText = "";
                    Action buttonCallback = null;

                    if (!showHandInHint)
                    {
                        var stage = questChain.GetStageWithId(questChainState.StageId);
                        var chainRunner = QuestChainManager.Instance.ActiveChains
                            .FirstOrDefault(runner => runner.Chain.id == questChain.id);

                        if (stage.type == QuestStage.Type.Quest)
                        {
                            var quest = (chainRunner?.CurrentStageRunner as QuestRunner)?.Quest ?? stage.quest;
                            description = quest.questTaskPrefix.GetParsedText();
                            taskSuffix = quest.questTaskSuffix.GetParsedText();

                            if (quest.OverrideDescription != null)
                            {
                                tasks.Add(new QuestItemTask { description = quest.OverrideDescription });
                            }
                            else
                            {
                                foreach (var task in quest.tasks)
                                {
                                    tasks.Add(new QuestItemTask
                                    {
                                        complete = task.Complete,
                                        description = task.ParsedDescription
                                    });
                                }
                            }
                        }
                        else
                        {
                            var actionsRunner = chainRunner?.CurrentStageRunner as ActionsRunner;
                            var actions = actionsRunner?.ActionSequence ?? stage.actionSequence;
                            description = actions.description.GetParsedText();

                            if (actionsRunner?.GetCurrentAction() is TakeoverDialogueChain { IsComplete: false } dialogueAction)
                            {
                                var waitingForCombat = dialogueAction.CurrentState == TakeoverDialogueChain.State.WaitingForCombatEnd;
                                dialogueStatus = waitingForCombat
                                    ? $"{dialogueAction.FirstSpeakerName} is waiting to speak to you once you are out of combat."
                                    : $"{dialogueAction.FirstSpeakerName} is speaking to you.";
                                buttonText = waitingForCombat ? "Start Dialogue" : "Skip Dialogue";
                                buttonCallback = waitingForCombat
                                    ? () =>
                                    {
                                        dialogueAction.StartDialogue();
                                        Setup();
                                    }
                                : dialogueAction.SkipDialogue;
                            }
                        }
                    }

                    SetDescription(description);
                    SetTasks(tasks);
                    SetTaskSuffix(taskSuffix);
                    SetDialogueStatus(dialogueStatus);
                    SetShowHandInHint(showHandInHint);
                    SetButtonText(buttonText);
                    SetButtonCallback(buttonCallback);
                }
            }

            [SapTarget]
            private void OnUntrackButtonClicked()
            {
                var questChainState = SpacetimeService.conn.Db.QuestChainState.EntityId.Find(Props.entityId);
                if (questChainState != null)
                {
                    SpacetimeService.conn.Reducers.SetQuestTracked(questChainState.QuestChainDescId, false);
                }
            }
        }

        private partial class QuestHint : RishElement<QuestHintProps>, IPropsListener
        {
            public QuestHint() => RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);

            void IPropsListener.PropsDidChange()
            {
                // Measure after the new text has rendered, including when a shorter hint
                // would otherwise retain the previous minimum height.
                GetVisualChild()?.schedule.Execute(FitHeight);
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => P.Create(
                className: new ClassName { "text-white", "pointer-detection", "mini" },
                text: Props.text,
                enableRichText: true,
                parseHyperlinks: true);

            private void OnGeometryChanged(GeometryChangedEvent evt) => FitHeight();

            private void FitHeight()
            {
                if (GetVisualChild() is not TextElement label) return;

                var width = label.contentRect.width;
                if (width <= 0 || float.IsNaN(width)) return;

                // Use the final wrapped width and unlimited height. The parent must
                // reserve the whole paragraph rather than constrain it to its initial size.
                var size = label.MeasureTextSize(label.text,
                    width, VisualElement.MeasureMode.Exactly,
                    0, VisualElement.MeasureMode.Undefined);
                if (float.IsNaN(size.y) || float.IsInfinity(size.y)) return;

                var style = label.resolvedStyle;
                var height = Mathf.Ceil(size.y + style.paddingTop + style.paddingBottom
                    + style.borderTopWidth + style.borderBottomWidth);
                if (!Mathf.Approximately(label.style.minHeight.value.value, height))
                {
                    label.style.minHeight = height;
                }
            }
        }

        [RishValueType]
        public struct QuestHintProps
        {
            public RishString text;
        }

        [RishValueType]
        public struct QuestItemProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct QuestItemTask
        {
            public bool complete;
            public RishString description;
        }

        [RishValueType]
        public struct QuestItemState
        {
            public RishString name;
            public RishString description;
            public RishList<QuestItemTask> tasks;
            public RishString taskSuffix;
            public RishString dialogueStatus;
            public bool showHandInHint;
            public RishString buttonText;
            public bool showUntrackButton;
            public float opacity;
            [IgnoreComparison] public Action buttonCallback;
        }
    }
}
