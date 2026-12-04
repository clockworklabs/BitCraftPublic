using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class PlayerHealth : ParamProvider
    {
        public override string OutputDescription => $"Outputs the local player's health in the [0-1] range, where 0 is dead and 1 is max health.";

        protected override float DefaultTickInterval => 0;

        protected override ParamProvider CreateClone()
        {
            return new PlayerHealth();
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            float maxHealth = BitCraft.Spacetime.CharacterStatsState.Stat(Player.LocalEntityId, BitCraft.Spacetime.CharacterStatType.MaxHealth);
            float health = BitCraft.Spacetime.HealthState.GetHealth(Player.LocalEntityId);

            SetParam(health / maxHealth);
        }
    }
}