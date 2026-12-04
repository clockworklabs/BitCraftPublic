using BitCraft.Spacetime;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class SurroundingTileTypes : ParamProvider
    {
        [SerializeField]
        private SurroundingTileSampler.TileType type = SurroundingTileSampler.TileType.Grass;

        public override string OutputDescription => $"Outputs 0 to 1 depending on what percentage of tiles around the local player are {type} tiles.";

        protected override float DefaultTickInterval => .1f;

        protected override ParamProvider CreateClone()
        {
            var clone = new SurroundingTileTypes();

            clone.type = type;

            return clone;
        }

        protected override void Start()
        {

        }

        protected override void Update(float dt)
        {
            bool inBuilding = Dimensions.CurrentDimension.DimensionType == DimensionType.BuildingInterior;
            if (inBuilding)
                return; // When inside a building, we want to keep the tile state exactly where it was so that we can have muffled ambience outside.

            int tileCount = SurroundingTileSampler.Instance.Summary.GetTileCount(type);

            float tilePercent = (float)tileCount / SurroundingTileSampler.Instance.Summary.TotalTiles;
            SetParam(tilePercent);
        }
    }
}