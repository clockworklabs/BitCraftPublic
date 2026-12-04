using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using BitCraft.UI.Randy;

namespace BitCraft.Onboarding.New
{
    public class TakeoverDialogueChain : AtomicAction
    {
        public static event Action<TakeoverDialogueChain> OnEntered;
        public static event Action<TakeoverDialogueChain> OnExited;
        public enum State { WaitingForCombatEnd, InDialogue, Ending }

        [Serializable]
        private struct Dialogue
        {
            [SerializeField]
            public DialogueSource npc;

            [SerializeField]
            public string speakerName;

            [SerializeField, InlineProperty]
            public OnboardingRichTextbox text;
        }

        public string FirstSpeakerName => dialogueChain is { Count: > 0 } ? dialogueChain[0].speakerName : "Someone";

        public override string Description =>
            "Shows a dialog box on the UI, indicating an NPC speaking to you. This is often used for important dialog from Wisp. This action will wait until the player closes the dialog. For convenience, you can also have Wisp spawn and follow the player.";

        [SerializeField]
        private bool spawnWisp = true;

        [SerializeField, ListDrawerSettings(CustomAddFunction = nameof(ListAddFunction))]
        private List<Dialogue> dialogueChain;

        public State CurrentState { get; private set; } = State.WaitingForCombatEnd;

        public override void Execute()
        {
            QuestChainManager.OnRegionChanged += OnRegionChanged;
            if (spawnWisp)
            {
                Companion.FollowPlayer();
            }

            if (dialogueChain == null || dialogueChain.Count == 0)
            {
                Done();
                return;
            }

            if (PlayerIsInRealCombat())
            {
                SpacetimeService.conn.Db.ThreatState.OnDelete += ThreatStateOnOnDelete;
            }
            else
            {
                StartDialogue();
            }

            OnEntered?.Invoke(this);
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
            DialogueContext.Cancel((ulong)Chain.id);
        }

        public override void Cleanup()
        {
            QuestChainManager.OnRegionChanged -= OnRegionChanged;
            SpacetimeService.conn.Db.ThreatState.OnDelete -= ThreatStateOnOnDelete;
            OnExited?.Invoke(this);
        }

        public void StartDialogue()
        {
            if (CurrentState == State.InDialogue)
            {
                return;
            }

            UIState.CloseAllModals();
            SetState(State.InDialogue);
            for (int i = 0; i < dialogueChain.Count; i++)
            {
                var dialogue = dialogueChain[i];
                var isLast = i == dialogueChain.Count - 1;

                DialogueContext.Enqueue(new DialogueProps
                {
                    id = (ulong)Chain.id,
                    speaker = dialogue.npc,
                    speakerName = dialogue.speakerName,
                    text = dialogue.text.GetParsedText(),
                    dismissAction = isLast ? Done : null
                });
            }
        }

        public void SkipDialogue()
        {
            DialogueContext.Cancel((ulong)Chain.id);
            Done();
        }

        private void SetState(State state)
        {
            CurrentState = state;
        }

        private void OnRegionChanged()
        {
            Done();
        }

        private void ThreatStateOnOnDelete(EventContext context, ThreatState row)
        {
            if (row.OwnerEntityId == Player.LocalEntityId && !PlayerIsInRealCombat() && CurrentState == State.WaitingForCombatEnd)
            {
                StartDialogue();
            }
        }

        private bool PlayerIsInRealCombat()
        {
            return SpacetimeService.conn.Db.ThreatState.OwnerEntityId.Filter(Player.LocalEntityId)
                .Any(threatState => EnemyState.Get(threatState.TargetEntityId)?.EnemyType != EnemyType.PracticeDummy);
        }

        private Dialogue ListAddFunction()
        {
            var npc = DialogueSource.Wisp;
            var speakerName = "Wisp";

            if (dialogueChain.Count >= 1)
            {
                npc = dialogueChain[^1].npc;
                speakerName = dialogueChain[^1].speakerName;
            }

            return new Dialogue { npc = npc, speakerName = speakerName };
        }
    }
}