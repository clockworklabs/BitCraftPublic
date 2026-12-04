using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class EnvironmentDebuff : StaticDataScriptableObject<EnvironmentDebuffDesc>
    {
        [StaticDataFilterable, Required]
        public Buff buff;

        [StaticDataFilterable]
        public EnvironmentResistanceType resistType;

        public int resistanceLevel;

        public int groundDamage;

        public int waterDamage;

        public string resistanceUnmetText;

        public string resistanceMetText;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => buff != null ? buff.DisplayName : "=== Null Buff ===";

        protected override EnvironmentDebuffDesc ToSats()
        {
            return new EnvironmentDebuffDesc
            {
                BuffId = buff.id,
                ResistanceType = resistType,
                ResistanceLevel = resistanceLevel,
                GroundDamage = groundDamage,
                WaterDamage = waterDamage,
                ResistanceUnmetText = resistanceUnmetText,
                ResistanceMetText = resistanceMetText
            };
        }

        public override Action<List<EnvironmentDebuffDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEnvironmentDebuffDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_environment_debuff_desc";
        }

        public override object GetPrimaryKey(EnvironmentDebuffDesc sat)
        {
            return sat.BuffId;
        }

    }
}



