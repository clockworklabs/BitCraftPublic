using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    /// <summary>
    /// Responsible for doing event checks for a single quest chain. Holds additional runtime state for a chain.
    /// </summary>
    public class QuestChainRunner
    {
        public QuestChain Chain;
        public bool OnHandInStage { get; private set; }

        private bool _hintEventActive;
        public IStageRunner CurrentStageRunner { get; private set; }
        public int CurrentStageId { get; private set; }

        private Dictionary<int, QuestStage> _stages;
        private bool _waitingForStageResponse;

        public QuestChainRunner(QuestChainState chainState)
        {
            Chain = QuestChainManager.Registry.QuestChains[chainState.QuestChainDescId];
            _stages = Chain.questStages.ToDictionary(st => st.id);
            SetLocalStage(chainState.StageId);
            OnTracked(chainState.Tracked);
        }

        public void Cleanup()
        {
            if (CurrentStageRunner != null)
            {
                CurrentStageRunner.Cleanup();
                CurrentStageRunner = null;
            }
        }

        public void Tick()
        {
            if (OnHandInStage || CurrentStageRunner == null)
            {
                return;
            }

            CurrentStageRunner.Tick();
            if (!CurrentStageRunner.IsComplete)
            {
                return;
            }

            AdvanceStageOnServer();
            Cleanup(); // Prevent spam-sending requests via CurrentStageRunner = null.
        }

        public QuestStage GetCurrentStage()
        {
            if (_stages == null)
            {
                return null;
            }
            _stages.TryGetValue(CurrentStageId, out var stage);
            return stage;
        }

        public void SetLocalStage(int stageId)
        {
            Cleanup();

            if (stageId == QuestChain.ReadyForHandInStageId)
            {
                OnHandInStage = true;
                return;
            }

            // Safeguard against illegal stages, e.g. if a player is on a deleted stage.
            if (!_stages.ContainsKey(stageId))
            {
                stageId = Chain.questStages[0].id;
            }

            CurrentStageId = stageId;
            var stage = _stages[stageId];

            if (stage.type == QuestStage.Type.ActionSequence)
            {
                CurrentStageRunner = new ActionsRunner(Chain, stage.actionSequence);
            }
            else
            {
                CurrentStageRunner = new QuestRunner(stage);
            }
        }

        public void AdvanceStageOnServer()
        {
            SpacetimeService.conn.Reducers.AdvanceQuestStage(Chain.id);
        }

        public void OnTracked(bool tracked)
        {
            CurrentStageRunner?.OnChainTracked(tracked);
        }
    }
}