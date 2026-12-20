using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public class OnboardingQuestTask
    {
        public string ParsedDescription => description.GetParsedText();

        [InlineProperty, SerializeField]
        public OnboardingRichTextbox description;

        [field: SerializeField]
        public bool Optional { get; private set; }

        [SerializeReference]
        private OnboardingEvent completionEvent;

        public OnboardingEvent CompletionEvent => completionEvent;

        public bool CompletionEventTriggered => completionEvent?.HasTriggered ?? false;

        public bool Complete { get; set; }

        public void Init(QuestStage questStage)
        {
            if (completionEvent == null)
            {
                Log.Info($"Missing completion event for quest task {ParsedDescription}");
                return;
            }

            completionEvent.QuestStage = questStage;
            completionEvent?.Activate();
        }

        public void Cleanup()
        {
            completionEvent?.Deactivate();
        }
    }
}