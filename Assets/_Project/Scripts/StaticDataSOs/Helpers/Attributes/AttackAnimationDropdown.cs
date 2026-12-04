using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEditor.Animations;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    /// <summary>
    /// Makes a string field into a dropdown of attack animations. Serializes the state name of the animation.
    /// </summary>
    [IncludeMyAttributes]
    [ValueDropdown("@BitCraft.StaticData.AttackAnimationDropdown.GetAttackAnimations()")]
    public class AttackAnimationDropdown : Attribute
    {
#if UNITY_EDITOR
        public static int GetAttackAnimIDForState(string stateName)
        {
            var playerAnimator = StaticDataHelper.LoadPlayerAnimatorController();
            if (playerAnimator == null)
            {
                return -1;
            }

            var transition = playerAnimator.layers[0].stateMachine.anyStateTransitions
                .FirstOrDefault(t => t.destinationState.name == stateName);
            if (transition == null)
            {
                Debug.LogError($"No transition found leading to state {stateName}");
                return -1;
            }

            var condition = transition.conditions.FirstOrDefault(c => c.parameter == "AttackAnimID");
            if (string.IsNullOrEmpty(condition.parameter))
            {
                Debug.LogError($"No condition relating to AttackAnimID found on transition to {stateName}.");
                return -1;
            }

            return Mathf.RoundToInt(condition.threshold);
        }

        private static IEnumerable<ValueDropdownItem> GetAttackAnimations()
        {
            var playerAnimator = StaticDataHelper.LoadPlayerAnimatorController();
            if (playerAnimator == null)
            {
                return null;
            }

            var combatStateMachine = FindSubStateMachine(playerAnimator.layers[0].stateMachine, "Combat");
            if (combatStateMachine == null)
            {
                Debug.LogError($"The player's animator controller doesn't have a sub state machine named 'Combat'.");
                return null;
            }

            // Make a dropdown item for each state in the combat SubStateMachine that has a AnyStateTransition to it.
            return combatStateMachine == null
                ? null
                : combatStateMachine.states
                    .Where(s => playerAnimator.layers[0].stateMachine.anyStateTransitions
                        .Any(t => t.destinationState == s.state))
                    .Select(s => new ValueDropdownItem(
                        $"[{GetAttackAnimIDForState(s.state.name)}] {s.state.name}", 
                        s.state.name));
        }

        private static AnimatorStateMachine FindSubStateMachine(AnimatorStateMachine stateMachine, string name)
        {
            foreach (var subStateMachine in stateMachine.stateMachines)
            {
                if (subStateMachine.stateMachine.name == name)
                {
                    return subStateMachine.stateMachine;
                }

                // Recursively search in nested sub-state machines
                var foundSubStateMachine = FindSubStateMachine(subStateMachine.stateMachine, name);
                if (foundSubStateMachine != null)
                {
                    return foundSubStateMachine;
                }
            }

            return null;
        }
#endif
    }
}