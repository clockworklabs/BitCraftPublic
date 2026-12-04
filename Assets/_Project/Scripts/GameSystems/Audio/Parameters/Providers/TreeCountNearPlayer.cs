using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class TreeCountNearPlayer : ParamProvider
    {
        [SerializeField]
        [InlineProperty]
        [HideLabel]
        private Normalizer normalizer;

        [SerializeField]
        private float outputSmoothingSpeed = 0.05f;

        [SerializeField]
        private float saplingMultiplier = 0.4f;

        [SerializeField]
        private float youngTreeMultiplier = 0.8f;

        [SerializeField]
        private float matureTreeMultiplier = 2.0f;

        private float _smoothedOutput;

        public override string OutputDescription
        {
            get
            {
                return $"Tallies up a tree score depending on the trees around the local player. e.g. 3 nearby mature trees would add a score of {3 * matureTreeMultiplier:0.0}. {normalizer.GetOutputString("tree score")}";
            }
        }

        protected override float DefaultTickInterval => 0.3f;

        protected override ParamProvider CreateClone()
        {
            var clone = new TreeCountNearPlayer();

            clone.normalizer = normalizer;
            clone.saplingMultiplier = saplingMultiplier;
            clone.youngTreeMultiplier = youngTreeMultiplier;
            clone.matureTreeMultiplier = matureTreeMultiplier;

            return clone;
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            bool inBuilding = Dimensions.CurrentDimension.DimensionType == DimensionType.BuildingInterior;
            if (inBuilding)
                return; // When inside a building, we want to keep the trees state exactly where it was so that we can have muffled ambience outside.

            float score = SurroundingTileSampler.Instance.Summary.GetTreeCount(SurroundingTileSampler.TreeType.Sapling) * saplingMultiplier;
            score += SurroundingTileSampler.Instance.Summary.GetTreeCount(SurroundingTileSampler.TreeType.Young) * youngTreeMultiplier;
            score += SurroundingTileSampler.Instance.Summary.GetTreeCount(SurroundingTileSampler.TreeType.Mature) * matureTreeMultiplier;

            var target = normalizer.Normalize(score);
            _smoothedOutput = Mathf.MoveTowards(_smoothedOutput, target, dt * outputSmoothingSpeed);

            SetParam(_smoothedOutput);
        }
    }
}