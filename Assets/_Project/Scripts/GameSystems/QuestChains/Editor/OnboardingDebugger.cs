using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public class OnboardingDebugger
    {
        // [ShowInInspector, DisplayAsString, EnableGUI]
        // public string ActiveChain => GetActiveQuest();
        //
        // [ShowInInspector, DisplayAsString, EnableGUI]
        // public string CurrentStage => GetCurrentStage();

        // [ShowInInspector, EnableGUI, ListDrawerSettings(ElementColor = nameof(DetermineItemColor)), PropertyOrder(1),
        // InfoBox("Green = The state we're on.\nYellow = A state that has triggered and will be next once this state is done if its dependencies are fulfilled.")]
        // public List<ActionSequence> ActiveStates => GetActiveStates();
        //
        // [ShowInInspector]
        // public bool SkipStates
        // {
        //     get => GetSkipStateToggle();
        //     set => SetSkipStateToggle(value);
        // }
        //
        // [ShowInInspector, OnCollectionChanged(nameof(SetSkipStates)), LabelText("States to skip [Editor only]"), ShowIf(nameof(SkipStates))]
        // public List<ActionSequence> StatesToSkip
        // {
        //     get => GetSkipStates();
        //     set => SetSkipStates(value);
        // }
        // private List<ActionSequence> _statesToSkip;

        // private List<ActionSequence> _allStates =
        //     AssetDatabaseExtensions.DeepFindAllAssetsOfType<ActionSequence>(OnboardingPlanner.OnboardingSOPath).ToList();
        //
        private QuestChain _currentChain;

        // [Button, BoxGroup("Controls"), HorizontalGroup("Controls/Row1")]
        // public void SkipCurrentStage()
        // {
        //     QuestChainManager.Instance.ActiveChains?.AdvanceStageOnServer();
        // }
        //
        // [Button, HorizontalGroup("Controls/Row1")]
        // public void SkipCurrentQuestChain()
        // {
        //     QuestChainManager.Instance.SkipCurrentChain();
        // }

        // [Button, HorizontalGroup("Controls/Row2")]
        // public void SkipAllOnboarding()
        // {
        //     QuestChainManager.Instance.SkipOnboarding();
        // }
        //
        // [Button, HorizontalGroup("Controls/Row3")]
        // public void ResetOnboarding()
        // {
        //     QuestChainManager.Instance.ResetOnboarding();
        // }
        //
        // [Button, HorizontalGroup("Controls/Row3")]
        // public void UnlockAllFeatures()
        // {
        //     OnboardingFeatures.SetAllFeaturesEnabled(true);
        // }
        //
        // [Button, HorizontalGroup("Controls/Row4")]
        // public void SkipToTempleQuestline()
        // {
        //     QuestChainManager.Instance.SkipOnboardingUpToTempleQuests();
        // }

        // private string GetActiveQuest()
        // {
        //     var manager = QuestChainManager.Instance;
        //
        //     if (QuestChainManager.Instance == null)
        //     {
        //         _currentChain = null;
        //         return "";
        //     }
        //
        //     _currentChain = manager.ActiveChains?.Chain;
        //     return _currentChain != null ? _currentChain.QuestChainNameInternal : "None";
        // }
        //
        // private string GetCurrentStage()
        // {
        //     if (_currentChain == null)
        //     {
        //         return "";
        //     }
        //
        //     var stage = QuestChainManager.Instance.ActiveChains.GetCurrentStage();
        //     if (stage == null)
        //     {
        //         return "Null";
        //     }
        //
        //     var id = QuestChainManager.Instance.ActiveChains.CurrentStageId;
        //
        //     return $"[{id}] {(id == -1 ? "Hand-In" : stage.stageNameInternal)}";
        // }

        // private bool GetSkipStateToggle()
        // {
        //     return EditorPrefs.GetBool("OnboardingSkipEnabled", false);
        // }
        //
        // private void SetSkipStateToggle(bool value)
        // {
        //     EditorPrefs.SetBool("OnboardingSkipEnabled", value);
        // }
        //
        // private List<ActionSequence> GetSkipStates()
        // {
        //     if (_statesToSkip == null)
        //     {
        //         _statesToSkip = new();
        //     }
        //     _statesToSkip.Clear();
        //
        //     var prefsString = EditorPrefs.GetString("OnboardingStatesToSkip", null);
        //     if (string.IsNullOrEmpty(prefsString))
        //     {
        //         return _statesToSkip;
        //     }
        //
        //     var tokens = prefsString.Split(',');
        //     var ids = tokens.Select(t => ushort.TryParse(t, out var parsed) ? parsed : 0);
        //     foreach (var id in ids)
        //     {
        //         var state = _allStates.Find(s => s.Id == id);
        //         if (state != null)
        //         {
        //             _statesToSkip.Add(state);
        //         }
        //     }
        //
        //     return _statesToSkip;
        // }
        //
        // private void SetSkipStates(List<ActionSequence> value)
        // {
        //     var prefsString = string.Join(',', value.Select(v => v.Id));
        //     EditorPrefs.SetString("OnboardingStatesToSkip", prefsString);
        // }
    }
}