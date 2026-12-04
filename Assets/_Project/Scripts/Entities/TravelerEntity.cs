using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using UnityEngine;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft
{
    public abstract class TravelerEntity : NpcEntity
    {
        public static ulong PlayerTalkingToTravelerEntityId;
        public static event Action<DialogueSource> OnDialogueStarted;

        protected List<ContextualEntry> ContextActions = new();
        Coroutine _idleCoroutine = null;

        [SerializeField]
        private NpcType TravelerType;

        private static readonly int CampHash = Animator.StringToHash("Camp");
        private static readonly int InteractHash = Animator.StringToHash("Interact");

        protected abstract DialogueSource DialogueSource { get; }
        protected abstract string TravellerName { get; }
        protected abstract string WelcomeDialogue { get; }
        protected abstract string[] LoreDialogue { get; }

        protected abstract IEnumerator Idle();

        protected virtual void OnResetIdle() { }

        public override void ShowDialog()
        {
            if (!NpcDesc.TryGet(TravelerType, out var desc)) return;
            if (Discovery.CanAcquireKnowledgeAboutEntity(_entityId))
            {
                Discovery.RequestKnowledgeAcquisition(_entityId);
            }
            PlayerTalkingToTravelerEntityId = _entityId;
            PlayInteractAnimation();

            OnDialogueStarted?.Invoke(DialogueSource);

            using (ManagedContext.New())
            {
                var options = new RishList<DialogueOptionProps>();

                foreach (var questOption in NpcQuestDialogOptions.Options)
                {
                    // Don't render disabled questOptions, they spam the screen if the player's accepted 10's of them.
                    if (questOption.Npc != DialogueSource || !questOption.IsEnabled())
                    {
                        continue;
                    }

                    options.Add(new DialogueOptionProps
                    {
                        icon = BasicIcons.Book,
                        text = questOption.QuestName,
                        action = questOption.OnClicked,
                    });
                }

                options.Add(new DialogueOptionProps
                {
                    icon = BasicIcons.Swap,
                    text = "Trade",
                    action = OpenTradeWindow
                });

                if (desc.TaskSkillCheck.Count > 0 && desc.TaskSkillCheck.All(id => id > 0))
                {
                    options.Add(new DialogueOptionProps
                    {
                        icon = BasicIcons.Swap,
                        text = "Traveler Tasks",
                        action = OpenTaskWindow
                    });
                }

                options.Add(new RishList<DialogueOptionProps>
                {
                    new()
                    {
                        icon = BasicIcons.Question,
                        text = "Who are you?",
                        action = () =>
                        {
                            PlayInteractAnimation();
                            for (int i = 0; i < LoreDialogue.Length; i++)
                            {
                                bool isLast = i == LoreDialogue.Length - 1;
                                DialogueContext.Enqueue(new DialogueProps
                                {
                                    id = _entityId,
                                    speaker = DialogueSource,
                                    speakerName = TravellerName,
                                    text = LoreDialogue[i],
                                    dismissAction = isLast ? ShowDialog : null
                                });
                            }
                        }
                    },
                    new()
                    {
                        icon = BasicIcons.Wave,
                        text = "Goodbye",
                        action = StopInteractTrigger
                    }
                });

                DialogueContext.Enqueue(new DialogueProps
                {
                    id = _entityId,
                    speaker = DialogueSource,
                    speakerName = TravellerName,
                    text = WelcomeDialogue,
                    options = options,
                    dismissAction = StopInteractTrigger
                });
            }
        }

        public override void Init(NpcState state, ulong entityId)
        {
            base.Init(state, entityId);
            if (_atDestination)
            {
                StartIdleCoroutine();

                // Find ruins and activate the camp, in case the player moved on a NPC that didn't send recently a NpcMove transaction.
                var vem = MainSceneController.Shared.VisibleEntityManager;
                var ruins = vem.GetRuins(State.BuildingEntityId);
                if (ruins != null)
                {
                    ruins.SetCamp((NpcType)State.NpcType, false);
                }
            }
        }

        public override void OnMoved()
        {
            bool wasAtDestination = _atDestination;
            _atDestination = AtDestination();

            DoToAnimator(a => a.SetBool(MovingHash, !_atDestination));
            DoToAnimator(a => a.SetBool(CampHash, _atDestination));

            if (_atDestination)
            {
                StartIdleCoroutine();
            }
            else if (wasAtDestination)
            {
                StopIdleCoroutine();
            }
        }

        private void StopIdleCoroutine()
        {
            if (_idleCoroutine != null)
            {
                StopCoroutine(_idleCoroutine);
                OnResetIdle();
                _idleCoroutine = null;
            }
        }

        private void StartIdleCoroutine()
        {
            StopIdleCoroutine();
            _idleCoroutine = StartCoroutine(Idle());
        }

        private void PlayInteractAnimation()
        {
            DoToAnimator(a => a.SetTrigger(InteractHash));
        }

        private void StopInteractTrigger()
        {
            DoToAnimator(a => a.ResetTrigger(InteractHash));
        }

        public GameObject GetOutlineMesh() => gameObject;

        public bool IsGpuInstanced() => false;

        public Matrix4x4 GetOutlineMeshTransform() => Matrix4x4.identity;

        public void OpenTradeWindow()
        {
            StartCoroutine(OpenTradeCoroutine());
        }

        public void OpenTaskWindow()
        {
            var state = NpcState.Get(_entityId);
            UIState.Open(ModalType.TravelerTasks, new TravelerTasksModalProps { travelerType = state.NpcType });
        }

        private IEnumerator OpenTradeCoroutine()
        {
            var buildingEntityId = SpacetimeService.conn.Db.NpcState.EntityId.Find(_entityId)?.BuildingEntityId ?? 0;
            UIState.CloseInterior(buildingEntityId);
            PlayInteractAnimation();
            yield return null;
            yield return null;
            UIState.OpenInterior(buildingEntityId);
        }
    }
}