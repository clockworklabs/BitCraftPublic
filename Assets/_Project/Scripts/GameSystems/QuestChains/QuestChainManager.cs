using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using System.Collections;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using SpacetimeDB;
using UnityEngine.Serialization;


#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.Onboarding.New
{
    public class QuestChainManager : MonoBehaviour
    {
        public static QuestChainManager Instance { get; private set; }
        public static QuestChainRegistry Registry => Instance.chainsRegistry;

        public static event Action OnQuestChainManagerUpdate;
        public static event Action OnRegionChanged;

        public List<QuestChainRunner> ActiveChains { get; private set; } = new List<QuestChainRunner>();

        [FormerlySerializedAs("allChains")]
        [SerializeField]
        private QuestChainRegistry chainsRegistry;

        [SerializeField]
        private InitialOnboardingFeatures initialFeatures;

        private OnboardingStuckDetector _stuckDetector;
        private List<QuestChain> _hints;
        private bool _paused;

#if UNITY_EDITOR
        public const string QuestChainStagePathEditor = "Assets/_Project/StaticAssets/ScriptableObjects/QuestChainStages";
#endif

        private void Awake()
        {
            enabled = false;
            Instance = this;
        }

        public void Init()
        {
            // To handle region-crossing
            GameInitializer.OnFullyInitialized += OnFullyInit;
            GameInitializer.onLoadingProgress += OnLoadProgress;

            TextWildcards.Init();
            OnboardingFeatures.Init();
            foreach (var feature in initialFeatures.alwaysActiveFeatures)
            {
                OnboardingFeatures.SetEnabled(feature, true);
            }

            chainsRegistry.Init();
            PopulateHints();

            StartCoroutine(DelayedActivate());
        }

        private IEnumerator DelayedActivate()
        {
            // Give the UI time to initialize. Not doing this can cause Wisp to hover around because there's a dialog chain that just isn't happening in the UI.
            yield return new WaitForSeconds(0.25f);

            var onboardingStatus = SpacetimeService.conn.Db.QuestChainState
                .PlayerEntityId.Filter(Player.LocalEntityId)
                .FirstOrDefault(qcs => qcs.QuestChainDescId == 1);
            // Unstarted.
            if (onboardingStatus == null)
            {
                SpacetimeService.conn.Reducers.StartQuestChain(1);
            }
            // Started, but untracked.
            else if (!onboardingStatus.Tracked)
            {
                SpacetimeService.conn.Reducers.SetQuestTracked(1, true);
            }

            LocallyStartActiveQuests();

            SpacetimeService.conn.Db.QuestChainState.OnInsert += QuestChainStateOnInsert;
            SpacetimeService.conn.Db.QuestChainState.OnUpdate += QuestChainStateOnUpdate;

            EnableCorrectFeatures();
            EnableHintEvents();
            CheckForHints();

#if UNITY_EDITOR
            if (EditorPrefs.GetBool(EditorPrefsKeys.QUICKSTART_SKIP_ONBOARDING, false))
            {
                SkipOnboarding();
            }
#endif
            _stuckDetector = new OnboardingStuckDetector();
            OnQuestChainManagerUpdate?.Invoke();
            enabled = true;
        }

        private void QuestChainStateOnUpdate(EventContext context, QuestChainState oldrow, QuestChainState newrow)
        {
            if (newrow.PlayerEntityId != Player.LocalEntityId)
            {
                return;
            }

            var chainRunner = ActiveChains.FirstOrDefault(qcr => qcr.Chain.id == newrow.QuestChainDescId);
            if (chainRunner == null)
            {
                return;
            }

            if (oldrow.StageId != newrow.StageId)
            {
                chainRunner.SetLocalStage(newrow.StageId);
            }

            if (oldrow.Tracked != newrow.Tracked)
            {
                chainRunner.OnTracked(newrow.Tracked);
            }

            if (!oldrow.Completed && newrow.Completed)
            {
                ClearChain(chainRunner);
                if (newrow.QuestChainDescId == 1)
                {
                    OnboardingFeatures.SetAllFeaturesEnabled(true);
                }
            }

            OnQuestChainManagerUpdate?.Invoke();
        }

        private void QuestChainStateOnInsert(EventContext context, QuestChainState row)
        {
            var desc = QuestChainDesc.Get(row.QuestChainDescId);
            if (row.PlayerEntityId != Player.LocalEntityId
                || desc.IsHint
                || row.Completed)
            {
                return;
            }

            LocalStartChain(row);

            OnQuestChainManagerUpdate?.Invoke();
        }

        private void LocalStartChain(QuestChainState chainState)
        {
            if (chainState != null)
            {
                ActiveChains.Add(new QuestChainRunner(chainState));
            }
        }

        private void ClearChain(QuestChainRunner chainRunner)
        {
            CleanupLooseEnds();
            if (chainRunner != null)
            {
                chainRunner.Cleanup();
                ActiveChains.Remove(chainRunner);
            }
        }

        public void SkipOnboarding()
        {
            CompleteQuestChain(1);
            UnlockEverythingAndCleanUp();
        }

        public void UnlockEverythingAndCleanUp()
        {
            CleanupLooseEnds();
            OnboardingFeatures.SetAllFeaturesEnabled(true);
            OnboardingHintNotifier.HideHint();
        }

        private void Update()
        {
            if (_paused)
            {
                return;
            }

            _stuckDetector?.Tick();
            CheckForHints();

            foreach (var runner in ActiveChains)
            {
                runner.Tick();
            }
        }

        private void OnFullyInit()
        {
            if (GameInitializer.IsFirstInit)
            {
                return;
            }

            // After a region transfer, re-do all events
            DisableHintEvents();
            EnableHintEvents();

            SpacetimeService.conn.Db.QuestChainState.OnInsert += QuestChainStateOnInsert;
            SpacetimeService.conn.Db.QuestChainState.OnUpdate += QuestChainStateOnUpdate;

            ClearAllActiveQuests();
            LocallyStartActiveQuests();

            OnRegionChanged?.Invoke();
        }

        private void ClearAllActiveQuests()
        {
            foreach (var runner in ActiveChains)
            {
                runner.Cleanup();
            }
            ActiveChains.Clear();
            CleanupLooseEnds();
        }

        private void LocallyStartActiveQuests()
        {
            var activeQuests = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                .Filter(Player.LocalEntityId).Where(qcs => !qcs.Completed);
            foreach (var quest in activeQuests)
            {
                LocalStartChain(quest);
            }
        }

        private void CompleteQuestChain(int id)
        {
            SpacetimeService.conn.Reducers.CompleteQuestChain(id);
        }

        private void CheckForHints()
        {
            foreach (var hint in _hints)
            {
                if (hint.onboardingEvent.HasTriggered)
                {
                    hint.HintPopup.ShowHintOnly();
                    hint.onboardingEvent.Deactivate();
                    CompleteQuestChain(hint.id);
                }
            }
        }

        private void DisableHintEvents()
        {
            foreach (var hint in _hints)
            {
                hint.onboardingEvent.Deactivate();
            }
        }

        private void EnableHintEvents()
        {
            foreach (var hint in _hints)
            {
                if (hint.IsComplete())
                {
                    continue;
                }
                hint.onboardingEvent.Activate();
            }
        }

        private void PopulateHints()
        {
            _hints = new List<QuestChain>();
            var completedIds = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                .Filter(Player.LocalEntityId)
                .Where(qcs => qcs.Completed)
                .Select(qcs => qcs.QuestChainDescId)
                .ToList();

            foreach (var chain in chainsRegistry.QuestChains.Values)
            {
                if (chain.isHint && !completedIds.Contains(chain.id))
                {
                    var clone = Instantiate(chain);
                    _hints.Add(clone);
                }
            }
        }

        private void CleanupLooseEnds()
        {
            ShowControlsUI.HideAllControlsUI();
            EnableControls.EnableAllControls();
            Companion.Hide();
        }

        private void OnLoadProgress(float value, string message)
        {
            _paused = value < 1;
        }

        private void EnableCorrectFeatures()
        {
            var chains = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                .Filter(Player.LocalEntityId).ToList();

            var onboardingChain = chains.FirstOrDefault(ch => ch.QuestChainDescId == 1);
            var completedOnboarding = onboardingChain?.Completed ?? false;
            if (completedOnboarding)
            {
                OnboardingFeatures.SetAllFeaturesEnabled(true);
                return;
            }

            if (onboardingChain == null)
            {
                return;
            }

            var currentOnboardingStageId = onboardingChain.StageId;
            if (currentOnboardingStageId == 0)
            {
                return;
            }

            var onboardingDesc = Registry.QuestChains[1];
            foreach (var stage in onboardingDesc.questStages)
            {
                if (stage.id == currentOnboardingStageId)
                {
                    return;
                }
                if (stage.type == QuestStage.Type.ActionSequence)
                {
                    stage.actionSequence.EnableFeatures();
                }
            }
        }
    }
}