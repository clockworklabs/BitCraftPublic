using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Onboarding.New
{
    public class OnStateCompleted : OnboardingEvent
    {
        public enum StateCompletionMode
        {
            SingleState,
            AllStatesInList,
        }

        [SerializeField, HorizontalGroup]
        private StateCompletionMode mode;

        [SerializeField, HorizontalGroup, ShowIf(nameof(mode), StateCompletionMode.SingleState), HideLabel]
        [InlineButton("SetStateToPreviousInCollection", Label = "Set to Previous", Icon = SdfIconType.BoxArrowInDown)]
        private ActionSequence state;

        [SerializeField, HorizontalGroup, HideIf(nameof(mode), StateCompletionMode.SingleState), HideLabel]
        private List<ActionSequence> states;

        public override string Description => "Triggers when the player completes one or many onboarding states.";

        public override void Activate()
        {
            base.Activate();

            // var onboardingState = SpacetimeService.conn.Db.OnboardingState.EntityId.Find(Player.LocalEntityId);
            // if (IsComplete(onboardingState))
            // {
            //     TriggerEvent();
            //     return;
            // }

            //SpacetimeService.conn.Db.OnboardingState.OnUpdate += OnboardingStateOnOnUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            //SpacetimeService.conn.Db.OnboardingState.OnUpdate -= OnboardingStateOnOnUpdate;
        }

        //         private void OnboardingStateOnOnUpdate(EventContext dbEvent, Spacetime.OnboardingState oldvalue, Spacetime.OnboardingState newvalue)
        //         {
        //             if (newvalue.EntityId != Player.LocalEntityId)
        //             {
        //                 return;
        //             }
        //
        //             if (IsComplete(newvalue))
        //             {
        //                 TriggerEvent();
        //             }
        //         }
        //
        //         private bool IsComplete(Spacetime.OnboardingState onboardingState)
        //         {
        //             if (mode == StateCompletionMode.SingleState)
        //             {
        //                 return QuestChainManager.Instance.IsStateComplete(state, onboardingState);
        //             }
        //
        //             if (mode == StateCompletionMode.AllStatesInList)
        //             {
        //                 foreach (var s in states)
        //                 {
        //                     if (!QuestChainManager.Instance.IsStateComplete(s, onboardingState))
        //                     {
        //                         return false;
        //                     }
        //                 }
        //                 return true;
        //             }
        //
        //             return false;
        //         }
        //
        // #if UNITY_EDITOR
        //         private void SetStateToPreviousInCollection(InspectorProperty prop)
        //         {
        //             var thisState = prop.SerializationRoot.ValueEntry.WeakSmartValue as ActionSequence;
        //             if(thisState == null)
        //             {
        //                 return;
        //             }
        //
        //             var states = AssetDatabaseExtensions.DeepFindAllAssetsOfType<ActionSequence>(ActionSequence.Editor_OnboardingSOPath)
        //                 .Where(s => s.Collection == thisState.Collection)
        //                 .OrderBy(s => s.Order)
        //                 .ToList();
        //             var index = states.IndexOf(thisState);
        //             if (index <= 0)
        //             {
        //                 return;
        //             }
        //
        //             state = states[index - 1];
        //         }
        // #endif
    }
}