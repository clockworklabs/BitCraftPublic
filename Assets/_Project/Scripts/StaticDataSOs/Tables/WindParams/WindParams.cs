using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class WindParams : StaticDataScriptableObject<WindParamsDesc>
    {
        public double scale;

        public float weight;

        public ulong cycleSec;

        public override string DisplayName => id.ToString();

        protected override WindParamsDesc ToSats()
        {
            return new WindParamsDesc
            {
                Id = id,
                Scale = scale,
                Weight = weight,
                CycleSec = cycleSec,
            };
        }

        public override Action<List<WindParamsDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportWindParamsDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_wind_params_desc";
        }

        public override object GetPrimaryKey(WindParamsDesc sat)
        {
            return sat.Id;
        }

    }
}