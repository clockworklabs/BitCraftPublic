using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class CharacterStat : StaticDataScriptableObject<CharacterStatDesc>
    {
        public CharacterStatType type;

        [StaticDataFilterable]
        public string statName;

        [TextArea]
        public string description;

        public float baseValue;

        public float minValue;

        public float maxValue;

        public string suffix;

        public override string DisplayName => statName;
        protected override bool ShowIdInInspector => false;

        protected override CharacterStatDesc ToSats()
        {
            return new CharacterStatDesc
            {
                StatType = (int)type,
                Name = statName,
                Value = baseValue,
                MinValue = minValue,
                MaxValue = maxValue,
                Suffix = suffix,
                Desc = description
            };
        }

        public override Action<List<CharacterStatDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportCharacterStatDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_character_stat_desc";
        }

        public override object GetPrimaryKey(CharacterStatDesc sat)
        {
            return sat.StatType;
        }

    }
}



