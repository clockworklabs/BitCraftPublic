using UnityEngine;
using System;
using BitCraft.Spacetime;

[CreateAssetMenu]
public class ResourceModels : ScriptableObject
{
    public GameObject available;
    public GameObject depleted;
    public bool gpuInstance;
    public bool spawnCollidersOnGPUInstances;

    [Serializable]
    public class BiomeOverride
    {
        public Biome biome;
        public GameObject available;
        public GameObject depleted;
    }

    public BiomeOverride[] biomeOverrides;
}
