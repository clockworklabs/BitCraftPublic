using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public class PrivateParameters : StaticDataScriptableObject<PrivateParametersDesc>
    {
        public override string DisplayName => "PrivateParams";
        protected override bool ShowIdInInspector => false;



        public int version;

        [Required]
        public MoveValidationParams moveValidation;



        protected override PrivateParametersDesc ToSats()
        {
            return new PrivateParametersDesc
            {
                Version = version,
                MoveValidation = new MoveValidationParamsDesc()
                {
                    StrikeCountBeforeMoveValidationFailure = moveValidation.StrikeCountBeforeMoveValidationFailure,
                    StrikeCounterTimeWindowSec = moveValidation.StrikeCounterTimeWindowSec,
                }
            };
        }

        public override Action<List<PrivateParametersDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPrivateParametersDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_private_parameters_desc";
        }



        [System.Serializable]
        public struct MoveValidationParams
        {
            public int StrikeCountBeforeMoveValidationFailure;
            public int StrikeCounterTimeWindowSec;
        }

        public override object GetPrimaryKey(PrivateParametersDesc sat)
        {
            return sat.Version;
        }

    }
}



