using System;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class QuestItemContent : RishElement<QuestItemContentProps, QuestItemContentState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.QuestChainState.OnInsert += QuestChainState_OnChanged;
            SpacetimeService.conn.Db.QuestChainState.OnDelete += QuestChainState_OnChanged;
            SpacetimeService.conn.Db.QuestChainState.OnUpdate += QuestChainState_OnUpdate;
            QuestChainManager.OnQuestChainManagerUpdate += Setup;
            QuestRunner.OnQuestTasksUpdated += QuestRunner_OnQuestTasksUpdated;
            ActionsRunner.OnDescriptionChanged += ActionsRunner_OnDescriptionChanged;
            TakeoverDialogueChain.OnEntered += TakeoverDialogueChain_OnChanged;
            TakeoverDialogueChain.OnExited += TakeoverDialogueChain_OnChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.QuestChainState.OnInsert -= QuestChainState_OnChanged;
            SpacetimeService.conn.Db.QuestChainState.OnDelete -= QuestChainState_OnChanged;
            SpacetimeService.conn.Db.QuestChainState.OnUpdate -= QuestChainState_OnUpdate;
            QuestChainManager.OnQuestChainManagerUpdate -= Setup;
            QuestRunner.OnQuestTasksUpdated -= QuestRunner_OnQuestTasksUpdated;
            ActionsRunner.OnDescriptionChanged -= ActionsRunner_OnDescriptionChanged;
            TakeoverDialogueChain.OnEntered -= TakeoverDialogueChain_OnChanged;
            TakeoverDialogueChain.OnExited -= TakeoverDialogueChain_OnChanged;
        }

        void IPropsListener.PropsDidChange() => Setup();

        void IPropsListener.PropsWillChange()
        {
        }

        protected override Element Render()
        {
            if (!State.hasQuest) return Element.Null;

            var inHud = Props.context == UIContext.HUD;
            var tasks = new Children();

            foreach (var task in State.tasks)
            {
                tasks.Add(HStack.Create(
                              gap: 2,
                              children: new Children
                              {
                                  Icon.Create(
                                      className: new ClassName
                                      {
                                          inHud ? null : "themed",
                                          inHud ? "text-white" : "text-azure"
                                      },
                                      size: 1,
                                      symbol: BasicIcons.ChevronRight),
                                  P.Create(
                                      className: new ClassName
                                      {
                                          inHud ? null : "themed",
                                          (inHud, task.complete) switch
                                          {
                                              (true, true) => "text-white--5",
                                              (true, false) => "text-white",
                                              (false, true) => "text-azure--5",
                                              (false, false) => "text-azure"
                                          },
                                          "pointer-detection",
                                      },
                                      text: task.complete ? $"<s>{{0}}</s>|~{task.description}" : task.description.ToString(),
                                      enableRichText: true,
                                      parseHyperlinks: true)
                              }));
            }

            return VStack.Create(
                gap: 2,
                children: new Children
                {
                    !State.description.IsEmpty
                        ? P.Create(
                            className: new ClassName
                            {
                                inHud ? null : "themed",
                                inHud ? "text-white" : "text-azure",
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
                                context: Props.context),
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
                                    context: Props.context)
                                : Element.Null,
                        }
                        : Element.Null,
                    !State.taskSuffix.IsEmpty
                        ? QuestHint.Create(text: State.taskSuffix, context: Props.context)
                        : Element.Null,
                    !State.dialogueStatus.IsEmpty
                        ? QuestHint.Create(text: State.dialogueStatus, context: Props.context)
                        : Element.Null,
                    State.showHandInHint
                        ? P.Create(
                            className: new ClassName
                            {
                                inHud ? null : "themed",
                                inHud ? "text-yellow" : "text-gold",
                                inHud ? null : "dm-text-yellow"
                            },
                            text: $"<b>Press</b> <style=inline-icon-2>{{0}}</style> <b>to turn in quest</b>|~{InputActionUtils.GetIconDisplayString(HotkeysActions.Hotkeys.QuestLog, false)}",
                            enableRichText: true)
                        : Element.Null,
                    !State.buttonText.IsEmpty
                        ? SmallButton.Create(
                            context: Props.context,
                            label: State.buttonText,
                            action: Sappy.OnDialogueButtonClicked)
                        : Element.Null
                });
        }

        private void QuestChainState_OnUpdate(EventContext context, QuestChainState oldRow, QuestChainState newRow) =>
            QuestChainState_OnChanged(context, newRow);

        private void QuestChainState_OnChanged(EventContext context, QuestChainState row)
        {
            if (row.EntityId == Props.entityId)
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
            var questChains = QuestChainManager.Instance != null ? QuestChainManager.Registry?.QuestChains : null;
            if (questChainState == null || questChains == null ||
                !questChains.TryGetValue(questChainState.QuestChainDescId, out var questChain))
            {
                SetHasQuest(false);
                return;
            }

            SetDescription(questChainState, questChain);
            SetHasQuest(true);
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
                                ? $"{{0}} is waiting to speak to you once you are out of combat.|~{dialogueAction.FirstSpeakerName}"
                                : $"{{0}} is speaking to you.|~{dialogueAction.FirstSpeakerName}";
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
        private void OnDialogueButtonClicked() => State.buttonCallback?.Invoke();
    }

    [RishValueType]
    public struct QuestItemContentProps
    {
        public ulong entityId;
        public UIContext context;
    }

    [RishValueType]
    public struct QuestItemContentState
    {
        public RishString description;
        public RishList<QuestItemTask> tasks;
        public RishString taskSuffix;
        public RishString dialogueStatus;
        public bool showHandInHint;
        public RishString buttonText;
        public bool hasQuest;
        [IgnoreComparison] public Action buttonCallback;
    }

    [RishValueType]
    public struct QuestItemTask
    {
        public bool complete;
        public RishString description;
    }

    internal partial class QuestHint : RishElement<QuestHintProps>, IPropsListener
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
            className: new ClassName
            {
                Props.context == UIContext.HUD ? "text-white" : "text-wine",
                Props.context == UIContext.HUD ? null : "themed",
                "pointer-detection",
                "mini"
            },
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
        public UIContext context;
    }
}