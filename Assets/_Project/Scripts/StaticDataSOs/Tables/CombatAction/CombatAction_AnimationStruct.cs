using System;
using System.Globalization;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class CombatAction
    {
        [Serializable, InlineProperty]
        public struct Animation
        {
            [ToggleButtons("Player Animation", "NPC Animation"), HorizontalGroup, HideLabel]
            public bool isPlayerAnim;

            // Commented out for now. If/When we allow a choice of which Npc animation to play for their attack,
            // then we should bring this back.
            // [HideIf(nameof(isPlayerAnim)), HorizontalGroup, HideLabel]
            // public string npcAnimationStateName;

            [HideIf(nameof(isPlayerAnim)), HorizontalGroup, HideLabel]
            public string npcAnimationName;

            [ShowIf(nameof(isPlayerAnim)), HorizontalGroup, HideLabel, AttackAnimationDropdown]
            public string playerAnimationStateName;

            public int GetPlayerAnimID()
            {
#if UNITY_EDITOR
                return AttackAnimationDropdown.GetAttackAnimIDForState(playerAnimationStateName);
#else
                Debug.LogError("You shouldn't be calling this code outside of the editor!");
                return -1;
#endif
            }
        }
    }
}