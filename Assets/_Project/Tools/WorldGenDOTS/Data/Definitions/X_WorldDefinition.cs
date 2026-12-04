using System;
using BitCraft._Project.Tools.WorldGenDOTS.Data.AnimationCurve;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions
{
    /// <summary>
    /// DOTS translation of the <see cref="WorldDefinition"/>
    /// </summary>
    public struct X_WorldDefinition : IDisposable
    {
        // TODO: This is just ugly
        public const int TerrainChunkWidth = 32;
        public const int TerrainChunkHeight = 32;

        /// <summary>
        /// 
        /// </summary>
        public const int Step = 5;

        /// <summary>
        /// 
        /// </summary>
        public BlobAssetReference<X_BlobCurve> LandCurve;

        /// <summary>
        /// 
        /// </summary>
        public Vector2Int Size;

        /// <summary>
        /// 
        /// </summary>
        public float NoiseInfluence;

        /// <summary>
        /// 
        /// </summary>
        public short SeaLevel;

        public X_WorldDefinition(WorldDefinition worldDef)
        {
            Size = worldDef.Size;
            NoiseInfluence = worldDef.NoiseInfluence;
            SeaLevel = worldDef.SeaLevel;
            LandCurve = X_BlobCurve.Create(worldDef.LandCurve, Allocator.Persistent);
        }

        public void Dispose()
        {
            LandCurve.Dispose();
        }
    }
}