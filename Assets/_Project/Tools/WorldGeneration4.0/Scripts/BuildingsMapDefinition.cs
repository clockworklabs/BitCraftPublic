using System;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Buildings
{
    public class BuildingsMapDefinition : ScriptableObject
    {
        [SerializeField]
        private Seed _seed;
        public Seed Seed => _seed;

        [SerializeField]
        private BuildingDefinitionCollection _buildingCollection;

        public BuildingDefinition[] Buildings => _buildingCollection != null ? _buildingCollection.Buildings : null;

        [SerializeField]
        [HideInInspector]
        private int[] _ignored;
        public int[] Ignored => _ignored;

        public int Count => Buildings?.Length ?? 0;

        public BuildingDefinition GetBuilding(int index)
        {
            if (Buildings == null || Buildings.Length <= 0)
            {
                return null;
            }

            index = Mathf.Clamp(index, 0, Buildings.Length - 1);

            return Buildings[index];
        }

        public bool IsIgnored(int index, int buildingIndex)
        {
            if (Ignored == null)
            {
                return false;
            }

            if (index < 0 || index > Ignored.Length)
            {
                return false;
            }

            return (Ignored[index] & GetBitmask(buildingIndex)) > 0;
        }

        public void ToggleIgnored(int index, int buildingIndex)
        {
            if (index < 0)
            {
                return;
            }

            if (_ignored == null)
            {
                _ignored = new int[index + 1];
            }
            else if (index >= _ignored.Length)
            {
                var newIgnored = new int[index + 1];
                Array.Copy(_ignored, newIgnored, _ignored.Length);
                _ignored = newIgnored;
            }

            _ignored[index] ^= GetBitmask(buildingIndex);
        }

        private int GetBitmask(int buildingIndex) => 1 << buildingIndex;
    }
}