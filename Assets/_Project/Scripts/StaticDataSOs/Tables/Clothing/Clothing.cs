using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class Clothing : StaticDataScriptableObject<ClothingDesc>
    {
        [StaticDataFilterable, Required]
        public Collectible collectible;

        [StaticDataFilterable]
        public ClothingMask hairMask;

        public override string DisplayName => collectible != null ? collectible.DisplayName : "=== Null Item ===";

        protected override ClothingDesc ToSats()
        {
            return new ClothingDesc
            {
                ItemId = collectible.id,
                Mask = hairMask
            };
        }

        public override Action<List<ClothingDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportClothingDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_clothing_desc";
        }

        public override object GetPrimaryKey(ClothingDesc sat)
        {
            return sat.ItemId;
        }

    }
}



