using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using SpacetimeDB;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public struct PlayerActionStateUpdateArgs
        {
            public PlayerActionState oldState;
            public PlayerActionState newState;
            public Reducer reducer;
        }

        public static readonly SubscriptionDictionary<ulong, PlayerActionStateUpdateArgs> OnActionStateUpdate = new();

        private static void RaiseActionStateUpdate(ulong entityId, PlayerActionState oldState, PlayerActionState newState, Reducer reducer)
        {
            var args = new PlayerActionStateUpdateArgs() { newState = newState, oldState = oldState, reducer = reducer };
            OnActionStateUpdate.RaiseEvent(entityId, args);
        }

        private static void RaiseActionStateStart(ulong entityId, Reducer reducer)
        {
            var args = new PlayerActionStateUpdateArgs { reducer = reducer };
            OnActionStateUpdate.RaiseEvent(entityId, args);
        }
    }
}