using BitCraft.Global;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Buildings;
using UnityEngine;

namespace BitCraft
{
    [CreateAssetMenu(fileName = "NewWorldBuildingSpawn", menuName = "BitCraft/World Controller/New Building Spawn")]
    public class T_BuildingPlacementSpawn : ScriptableObject
    {
        [SerializeField] public Building Building;

        [SerializeField]
        public BiomeDefinition[] BiomeDefinitions;

        [SerializeField]
        public ConstructionRecipe ConstructionRecipe;


    }
}