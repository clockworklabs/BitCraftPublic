using System.Collections.Generic;
using BitCraft.Spacetime;
using Sappy;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public partial class OnBiomeEntered : OnboardingEvent
    {
        [SerializeField]
        private List<Biome> biomes;

        public override string Description => "Triggers when the player enters one of the biomes listed below.";

        public override void Activate()
        {
            base.Activate();
            Player.Local.PlayerMoved.Add(Sappy.CheckPlayerBiome);
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Player.Local.PlayerMoved.Remove(Sappy.CheckPlayerBiome);
        }

        [SapTarget]
        private void CheckPlayerBiome()
        {
            if (TerrainChunks.TryGetBiome(Player.Local.LargeHexTileCoordinates, out var biome))
            {
                if (biomes.Contains(biome))
                {
                    TriggerEvent();
                }
            }
        }
    }
}