using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class WeaponType : StaticDataScriptableObject<WeaponTypeDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string weaponTypeName;

        public bool hunting;

        public override string DisplayName => weaponTypeName;

        protected override WeaponTypeDesc ToSats()
        {
            return new WeaponTypeDesc
            {
                Id = id,
                Name = weaponTypeName,
                Hunting = hunting,
            };
        }

        public override Action<List<WeaponTypeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportWeaponTypeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_weapon_type_desc";
        }

        public override object GetPrimaryKey(WeaponTypeDesc sat)
        {
            return sat.Id;
        }

    }
}



