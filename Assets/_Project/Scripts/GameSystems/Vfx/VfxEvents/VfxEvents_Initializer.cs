using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        static VfxEvents()
        {
            if (SpacetimeService.conn != null)
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryStateOnUpdate;
                SpacetimeService.conn.Db.HealthState.OnUpdate += HealthStateOnUpdate;
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionStateOnOnUpdate;
                SpacetimeService.conn.Db.ExtractStartEvent.OnInsert += ExtractStartEvent_OnInsert;
            }
        }

        private static void HealthStateOnUpdate(EventContext update, HealthState oldvalue, HealthState newvalue)
        {
            if (oldvalue.Health > 0.0f && newvalue.Health <= 0.0f)
            {
                RaiseDeathEvent(newvalue.EntityId);
            }
        }

        private static void PlayerActionStateOnOnUpdate(EventContext update, PlayerActionState oldValue, PlayerActionState newValue)
        {
            var reducer = update.Event is SpacetimeDB.Event<Reducer>.Reducer r ? r.ReducerEvent.Reducer : null;
            RaiseActionStateUpdate(oldValue.EntityId, oldValue, newValue, reducer);
        }

        private static void ExtractStartEvent_OnInsert(EventContext _, ExtractStartEvent actionEvent)
        {
            if (actionEvent.ActorId != Player.LocalEntityId)
            {
                RaiseActionStateStart(actionEvent.ActorId, new Reducer.ExtractStart(actionEvent.Request));
            }
        }

        private static void InventoryStateOnUpdate(EventContext update, InventoryState oldvalue, InventoryState newvalue)
        {
            RaiseInventoryUpdateEvent(newvalue.OwnerEntityId, newvalue);
        }
    }
}