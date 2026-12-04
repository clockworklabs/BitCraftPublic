using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft.Audio.Params
{
    [Serializable]
    public class GroundMaterial : ParamProvider
    {
        public enum GroundMaterialType
        {
            Grass,
            Snow,
            Sand,
            Dirt,
            Water,
            Stone,
            Wood,
            Metal,
            PremiumPavement
        }

        public override string OutputDescription => $"Outputs a label depending on where the entity is standing. Possible values are {string.Join(", ", Enum.GetNames(typeof(GroundMaterialType)))}. The local player's footstep material will tick every frame regardless of the tick interval set.";
        protected override float DefaultTickInterval => 0.5f;
        private PavingAudioMap pavingAudioMatMap;

        private uint currentDimension;
        private GroundMaterialType interiorGroundMat;
        private bool isIndoors;
        private string interiorFloorMaterial;
        private GroundMaterialType materialAtFeet;

#if UNITY_EDITOR
        public (bool InWater, string interiorFloorMaterial, string Paving, Biome Biome) CalculateDebugValues()
        {
            var mobileEntityState = MobileEntityState.Get(EntityID);
            if (mobileEntityState == null)
                return default;

            var smallTile = mobileEntityState.Location.ParentSmallTile;
            var largeTile = mobileEntityState.Location.ParentLargeTile;
            bool inWater = TerrainChunks.IsCellSubmerged(largeTile);

            string paving = null;
            bool pavingEntryExists = PavedTileState.TryGetComponentAtLocation(smallTile, out var pavingKVP);
            if (pavingEntryExists)
            {
                int tileId = pavingKVP.TileTypeId;
                bool onPaving = tileId > 0;
                if (onPaving)
                    paving = PavingTileDesc.Get(tileId).Name;
            }

            TerrainChunks.TryGetBiome(largeTile, out var biome);

            return (inWater, interiorFloorMaterial, paving, biome);
        }
#endif
        protected override ParamProvider CreateClone()
        {
            var clone = new GroundMaterial();
            return clone;
        }

        protected override void Start()
        {
            Addressables.LoadAssetAsync<PavingAudioMap>("ScriptableObjects/Audio/PavingMap").Completed += (handle) => pavingAudioMatMap = handle.Result;

            if (Player.LocalEntityId == EntityID)
            {
                tickInterval = 0;
            }
        }

        protected override void Update(float dt)
        {
            var material = DetermineMaterialAtFeet();
            if (materialAtFeet == material)
            {
                return;
            }

            materialAtFeet = material;
            SetParam(material.ToString());
        }

        private GroundMaterialType DetermineMaterialAtFeet()
        {
            if (SpacetimeService.conn == null)
            {
                return GroundMaterialType.Grass;
            }

            var pos = Transform.position;

            var smallTile = SmallHexTile.FromPosition(pos, Dimensions.CurrentDimensionId);
            var largeTile = LargeHexTile.FromPosition(pos, Dimensions.CurrentDimensionId);

            bool inWater = TerrainChunks.IsCellSubmerged(largeTile);
            if (inWater)
                return GroundMaterialType.Water;

            UpdateInteriorStatus();
            if (isIndoors)
                return interiorGroundMat;

            bool pavingEntryExists = PavedTileState.TryGetComponentAtLocation(smallTile, out var pavingKVP);
            if (pavingEntryExists)
            {
                int tileId = pavingKVP.TileTypeId;
                bool onPaving = tileId > 0;
                if (onPaving)
                    return PavingToGroundMat(tileId);
            }

            bool onBiome = TerrainChunks.TryGetBiome(largeTile, out var biome);
            if (onBiome)
                return BiomeToGroundMat(biome);

            return default;
        }

        private void UpdateInteriorStatus()
        {
            uint newDimension = Dimensions.CurrentDimensionId;
            if (newDimension == currentDimension)
                return;

            currentDimension = newDimension;
            interiorFloorMaterial = null;

            var dimensionDescription = DimensionDescriptionState.Get(newDimension);
            if (dimensionDescription == null)
            {
                interiorGroundMat = default;
                return;
            }

            var interiorInstance = InteriorInstanceDesc.Get(dimensionDescription.InteriorInstanceId);

            isIndoors = interiorInstance != null;
            interiorGroundMat = InteriorToGroundMat(interiorInstance);
        }

        private GroundMaterialType InteriorToGroundMat(InteriorInstanceDesc interiorInstance)
        {
            // TODO: This is a hacky approach for now. When interiors get more complicated we can create a more sophisticated + customizable solution.
            if (interiorInstance == null)
                return default;

            interiorFloorMaterial = interiorInstance.FloorMaterial;

            if (interiorFloorMaterial.Equals("InteriorsFloorDirt", StringComparison.InvariantCultureIgnoreCase))
                return GroundMaterialType.Dirt;

            if (interiorFloorMaterial.Equals("SeamlessFloorRuins", StringComparison.InvariantCultureIgnoreCase))
                return GroundMaterialType.Stone;

            return default;
        }

        private GroundMaterialType PavingToGroundMat(int tileId)
        {
            if (!pavingAudioMatMap)
                return default;

            pavingAudioMatMap.TryGetMaterial(tileId, out var material);

            return material;
        }

        private GroundMaterialType BiomeToGroundMat(Biome biome)
        {
            return biome switch
            {
                Biome.Dev
                or Biome.CalmForest
                or Biome.PineWoods
                or Biome.BreezyPlains
                or Biome.AutumnForest
                or Biome.Swamp
                or Biome.Jungle
                or Biome.Sapwoods
                or Biome.TropicalCanopy
                or Biome.SafeMeadows =>
                GroundMaterialType.Grass,

                Biome.SnowyPeaks =>
                GroundMaterialType.Snow,

                Biome.Desert
                or Biome.DesertedBeach =>
                GroundMaterialType.Sand,

                Biome.Ocean
                or Biome.UnchartedOcean =>
                GroundMaterialType.Water,

                Biome.Cave
                or Biome.Canyon
                or Biome.VolcanicCrag
                or Biome.Tundra =>
                GroundMaterialType.Stone,

                _ => GroundMaterialType.Grass,
            };
        }
    }
}