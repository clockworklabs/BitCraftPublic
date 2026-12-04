using BitCraft.Spacetime;
using System.Collections;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class PlayerDimension : ParamProvider
    {
        [SerializeField]
        private DimensionType type = DimensionType.Overworld;

        public override string OutputDescription => $"Outputs 1 if the player's dimension is {type}, otherwise 0.";

        protected override float DefaultTickInterval => 0.5f;

        protected override ParamProvider CreateClone()
        {
            var clone = new PlayerDimension();
            clone.type = type;
            return clone;
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            bool inCorrectDimension = Dimensions.CurrentDimension.DimensionType == type;
            SetParam(inCorrectDimension ? 1.0f : 0.0f);
        }
    }
}