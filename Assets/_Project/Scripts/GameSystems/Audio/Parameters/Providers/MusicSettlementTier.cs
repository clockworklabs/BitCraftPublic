using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class MusicSettlementTier : ParamProvider
    {
        [SerializeField]
        private List<int> tierMappings;

        public override string OutputDescription => "Outputs the tier of the settlement we're in. Outputs Tier_0 if N/A.";

        private const string Prefix = "Tier_";
        private const int MaxTier = 6;

        private int _tier = 0;

        protected override float DefaultTickInterval => 1.0f;
        protected override ParamProvider CreateClone()
        {
            return new MusicSettlementTier { tierMappings = tierMappings.Clone() };
        }

        protected override void Start()
        {
            OutputTier(0);
        }

        protected override void OnEnabled()
        {
            base.OnEnabled();
            BiomeMusic.OnBiomeMusicChanged += OnBiomeMusicChanged;
        }

        protected override void OnDisabled()
        {
            base.OnDisabled();
            BiomeMusic.OnBiomeMusicChanged -= OnBiomeMusicChanged;
        }

        protected override void Update(float dt)
        {
            // This will retain our tier output if settlement music is still playing, but we're no longer standing on a claim.
            if (BiomeMusic.ClaimTier > 0)
            {
                _tier = BiomeMusic.ClaimTier;
            }

            OutputTier(_tier);
        }

        private void OnBiomeMusicChanged(string oldParam, string newParam, BiomeMusic.SwitchReason reason)
        {
            _tier = newParam == BiomeMusic.OutputSettlement ? BiomeMusic.ClaimTier : -1;
        }

        private void OutputTier(int tier)
        {
            var musicTier = tier;
            var mappingsIndex = tier - 1;
            if (mappingsIndex >= 0)
            {
                if (mappingsIndex >= tierMappings.Count)
                {
                    mappingsIndex = tierMappings.Count - 1;
                }
                musicTier = tierMappings[mappingsIndex];
            }

            musicTier = Mathf.Clamp(musicTier, 0, MaxTier);
            SetParam($"{Prefix}{musicTier}");
        }
    }
}