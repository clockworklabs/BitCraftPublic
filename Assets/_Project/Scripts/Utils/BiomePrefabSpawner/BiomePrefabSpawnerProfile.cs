using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.VFX;
using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft
{
    public class BiomePrefabSpawnerProfile : ScriptableObject
    {
        [Serializable]
        public struct Biome
        {
            public string name;
            public BiomeDefinition biomeDefinition;
        }

        [Serializable]
        public struct ResourceType
        {
            public string name;
            public List<string> tagNames;
            public float displaySize;
            public float displaySpacing;
        }
        
        public GameObject displayPrefab;
        public GameObject displayLabelPrefab;
        public GameObject tierColumnPrefab;
        public GameObject rowEvenPrefab;
        public GameObject rowOddPrefab;
        public float tierColumnWidth;
        public List<Biome> biomes;
        public List<ResourceType> resourceTypes;
    }
}