using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class EmpireSupplies : StaticDataScriptableObject<EmpireSuppliesDesc>
    {
        [StaticDataFilterable, Required]
        public Cargo cargo;

        public int energy;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => cargo != null ? cargo.DisplayName : "=== Null Cargo ===";

        protected override EmpireSuppliesDesc ToSats()
        {
            return new EmpireSuppliesDesc
            {
                CargoId = cargo.id,
                Energy = energy
            };
        }

        public override Action<List<EmpireSuppliesDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEmpireSuppliesDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_empire_supplies_desc";
        }

        public override object GetPrimaryKey(EmpireSuppliesDesc sat)
        {
            return sat.CargoId;
        }

    }
}



