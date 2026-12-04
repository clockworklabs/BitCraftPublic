using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Biome : StaticDataScriptableObject<BiomeDesc>
    {
        [StaticDataFilterable]
        public Spacetime.Biome biomeType;

        [StaticDataFilterable]
        public string biomeName;

        [TextArea]
        public string description;

        public string hazardLevel;

        public string iconAddress;

        public bool disallowPlayerBuild;

        public override string DisplayName => biomeName;
        protected override bool ShowIdInInspector => false;

        protected override BiomeDesc ToSats()
        {
            return new BiomeDesc
            {
                BiomeType = (byte)biomeType,
                Name = biomeName,
                Description = description,
                HazardLevel = hazardLevel,
                IconAddress = iconAddress,
                DisallowPlayerBuild = disallowPlayerBuild
            };
        }

        public override Action<List<BiomeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportBiomeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_biome_desc";
        }

        public override object GetPrimaryKey(BiomeDesc sat)
        {
            return sat.BiomeType;
        }

    }
}



