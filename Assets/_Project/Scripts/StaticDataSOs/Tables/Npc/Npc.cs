using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using HexGridUtil;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Npc : StaticDataScriptableObject<NpcDesc>, InteriorToolAsset
    {
        [StaticDataFilterable]
        public BitCraft.Spacetime.NpcType npcType;

        [StaticDataFilterable, RenameAssetField]
        public string npcName;

        public float population;

        public int speed;

        [HorizontalGroup, Unit(Units.Second)]
        public int minTimeAtRuin;

        [HorizontalGroup, Unit(Units.Second)]
        public int maxTimeAtRuin;

        public string prefabAddress;

        [IconDropdown]
        public char icon;

        public bool forceMarketMode;

        public List<Skill> taskSkillCheck;

        public override string DisplayName => npcName;
        protected override bool ShowIdInInspector => false;

        int InteriorToolAsset.Id => this.id;
        string InteriorToolAsset.iconAssetName => this.icon.ToString();

        string InteriorToolAsset.prefabAssetName => this.prefabAddress;

        protected override NpcDesc ToSats()
        {
            return new NpcDesc
            {
                NpcType = (int)npcType,
                Name = npcName,
                Population = population,
                Speed = speed,
                MinTimeAtRuin = minTimeAtRuin,
                MaxTimeAtRuin = maxTimeAtRuin,
                PrefabAddress = prefabAddress,
                IconAddress = icon.ToString(),
                ForceMarketMode = forceMarketMode,
                TaskSkillCheck = taskSkillCheck.Select(s => s.id).ToList(),
            };
        }

        public override Action<List<NpcDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportNpcDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_npc_desc";
        }

        public override object GetPrimaryKey(NpcDesc sat)
        {
            return sat.NpcType;
        }

    }
}