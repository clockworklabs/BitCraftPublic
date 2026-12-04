using System;
using System.Collections.Generic;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public partial class CombatActionMultiHit : StaticDataScriptableObject<CombatActionMultiHitDesc>
    {
        public CombatAction combatAction;

        public int maxSecondaryTargets;

        public float secondaryTargetDamageMultiplier = 1f;


        public override string DisplayName => combatAction.DisplayName;

        protected override CombatActionMultiHitDesc ToSats()
        {
            return new CombatActionMultiHitDesc
            {
                Id = combatAction.id,
                MaxSecondaryTargets = maxSecondaryTargets,
                SecondaryTargetMultiplier = secondaryTargetDamageMultiplier,
            };
        }

        public override Action<List<CombatActionMultiHitDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportCombatActionMultiHitDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_combat_action_multi_hit_desc";
        }

        public override object GetPrimaryKey(CombatActionMultiHitDesc sat)
        {
            return sat.Id;
        }

    }
}