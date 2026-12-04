using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class EmpireColor : StaticDataScriptableObject<EmpireColorDesc>
    {
        public enum Type { Single, Pair }

        [StaticDataFilterable]
        public Type type;

        [Required]
        public Color32 color = new(255, 255, 255, 255);

        [ShowIf("type", Type.Pair)]
        public Color32 color2;

        protected override bool ShowIdInInspector => false;
        public override string DisplayName => id.ToString();

        protected override EmpireColorDesc ToSats()
        {
            return new EmpireColorDesc
            {
                Id = id,
                ColorArgb = color.ToUlongARGB(),
                Color2Argb = type == Type.Pair ? color2.ToUlongARGB() : null
            };
        }

        public override Action<List<EmpireColorDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEmpireColorsDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_empire_colors_desc";
        }

        public override object GetPrimaryKey(EmpireColorDesc sat)
        {
            return sat.Id;
        }
    }
}