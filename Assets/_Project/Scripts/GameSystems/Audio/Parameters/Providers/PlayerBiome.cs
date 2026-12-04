using System;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class PlayerBiome : ParamProvider
    {
        public override string OutputDescription =>
            $"Outputs which biome the player is mostly in. Possible values are {string.Join(", ", Enum.GetNames(typeof(Biome)))}";

        protected override float DefaultTickInterval => 1.0f;

        protected override ParamProvider CreateClone()
        {
            return new PlayerBiome();
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            var biomeVals = Enum.GetValues(typeof(Biome));

            Biome mainBiome = default;
            int mainBiomeTiles = -1;

            foreach (var biomeObj in biomeVals)
            {
                var biome = (Biome)biomeObj;
                int count = SurroundingTileSampler.Instance.Summary.GetBiomeCount(biome);

                if (count > mainBiomeTiles)
                {
                    mainBiomeTiles = count;
                    mainBiome = biome;
                }
            }

            SetParam(Enum.GetName(typeof(Biome), mainBiome));
        }
    }
}