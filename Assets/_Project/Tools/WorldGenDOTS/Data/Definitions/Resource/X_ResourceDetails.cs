using BitCraft.WorldGeneration_4_0.Resources;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource
{
    public struct X_ResourceDetails
    {
        private int _clumpId;
        public int ClumpId => _clumpId;

        private bool _spawnsOnLand;
        public bool SpawnsOnLand => _spawnsOnLand;

        private Vector2 _landElevationRange;
        public Vector2 LandElevationRange => _landElevationRange;

        private bool _spawnsInWater;
        public bool SpawnsInWater => _spawnsInWater;

        private Vector2 _waterDepthRange;
        public Vector2 WaterDepthRange => _waterDepthRange;

        private int _spawnsOnUnevenTerrain;
        public int SpawnsOnUnevenTerrain => _spawnsOnUnevenTerrain;

        //todo clump resources must spawn on even terrain
        private bool _clumpResourcesSpawnOnUnevenTerrain;
        public bool ClumpResourcesSpawnOnUnevenTerrain => _clumpResourcesSpawnOnUnevenTerrain;

        public X_ResourceDetails(ResourceDetails resourceDetails)
        {
            _clumpId = resourceDetails.ClumpId;

            _spawnsOnLand = resourceDetails.SpawnsOnLand;
            _landElevationRange = resourceDetails.LandElevationRange;
            _spawnsInWater = resourceDetails.SpawnsInWater;
            _waterDepthRange = resourceDetails.WaterDepthRange;
            _spawnsOnUnevenTerrain = resourceDetails.MaxElevationDelta;
            _clumpResourcesSpawnOnUnevenTerrain = resourceDetails.ClumpResourcesSpawnOnUnevenTerrain;
        }
    }
}