using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Alert : StaticDataScriptableObject<AlertDesc>
    {
        [StaticDataFilterable]
        public AlertType type;

        public bool showTimer;

        public int durationMinutes;

        public string header;

        [TextArea]
        public string body;

        public override string DisplayName => type.ToString();
        protected override bool ShowIdInInspector => false;

        protected override AlertDesc ToSats()
        {
            return new AlertDesc
            {
                AlertType = (int)type,
                ShowTimer = showTimer,
                Duration = durationMinutes,
                Header = header,
                Body = body
            };
        }

        public override Action<List<AlertDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportAlertDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_alert_desc";
        }

        public override object GetPrimaryKey(AlertDesc sat)
        {
            return sat.AlertType;
        }

    }
}



