using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public enum ActionPhase
        {
            LeadUp,
            Launch
        }
        public struct CombatActionEventArgs
        {
            public ulong entityId;
            public int combatActionId;
            public ActionPhase phase;
        }

        public static readonly SubscriptionDictionary<ulong, CombatActionEventArgs> OnCombatAction = new();

        public static void RaiseCombatActionEvent(ulong entityId, int combatActionId, ActionPhase phase)
        {
            var args = new CombatActionEventArgs { entityId = entityId, combatActionId = combatActionId, phase = phase };
            OnCombatAction.RaiseEvent(entityId, args);
        }
    }
}