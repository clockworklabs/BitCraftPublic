using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Buildings
{
    [CreateAssetMenu(fileName = "NewBuildingCollection", menuName = "BitCraft/World Generation 4.0/Building Collection")]
    public class BuildingDefinitionCollection : ScriptableObject
    {
        [SerializeField]
        private BuildingDefinition[] _buildings;
        public BuildingDefinition[] Buildings => _buildings;
    }
}