using BitCraft.Spacetime;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    // We can generalize this once animals and stuff can run.
    public class PlayerSpeed : ParamProvider
    {
        public override string OutputDescription => $"Outputs whether a player is stationary (0.0), walking (0.5) or running (1.0).";

        private Player player;

        protected override float DefaultTickInterval => 0;

        protected override ParamProvider CreateClone()
        {
            return new PlayerSpeed();
        }

        protected override void Start()
        {
            if (!MainSceneController.Shared)
                return;

            if (!MainSceneController.Shared.VisibleEntityManager.Players.TryGetValue(EntityID, out player))
            {
                Debug.LogError($"Unable to initialize PlayerSpeed param provider. Disabling.");
                SetEnabled(false);
            }
        }

        protected override void Update(float dt)
        {
            if (player)
            {
                if (player.IsRpWalking)
                    SetParam(0.5f);
                else if (player.IsMoving)
                    SetParam(1.0f);
                else
                    SetParam(0.0f);
            }
        }
    }
}