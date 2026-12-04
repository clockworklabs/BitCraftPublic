using System.Collections;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class ReverbLevel : ParamProvider
    {
        public override string OutputDescription => "Outputs 0 if the player is in the overworld or in a player structure. Outputs 1 if in ruins.";

        protected override float DefaultTickInterval => 1.5f;

        protected override ParamProvider CreateClone()
        {
            return new ReverbLevel();
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            float reverb = Dimensions.CurrentDimension.DimensionType is Spacetime.DimensionType.AncientRuin or Spacetime.DimensionType.Dungeon ? 1.0f : 0.0f;
            SetParam(reverb);
        }
    }
}