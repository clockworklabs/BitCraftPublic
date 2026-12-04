using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft.Audio.Params
{
    public class CraftingAnimationTarget : ParamProvider
    {
        public override string OutputDescription => $"Outputs what the player is playing the crafting animation on. Outputs are 'Item' or 'Structure'.";

        protected override float DefaultTickInterval => 2.0f; //Doesnt need to tick, since we update the param every time the table updates.

        private PlayerActionType currentAction;

        protected override ParamProvider CreateClone()
        {
            return new CraftingAnimationTarget();
        }

        protected override void OnEnabled()
        {
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate +=  ActionStateUpdate;
        }

        protected override void OnDisabled()
        {
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= ActionStateUpdate;
        }

        private void ActionStateUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
        {
            if (oldValue.EntityId != EntityID)
                return;

            currentAction = newValue.ActionType;
            SetOuput();
        }

        protected override void Start()
        {
            SetOuput();
        }

        protected override void Update(float dt) 
        {
            SetOuput();
        }

        private void SetOuput()
        {
            if (currentAction == PlayerActionType.Build)
                SetParam("Structure");
            else
                SetParam("Item");
        }
    }
}
