using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class EmpireNotification : StaticDataScriptableObject<EmpireNotificationDesc>
    {
        [StaticDataFilterable]
        public EmpireNotificationType type;

        [StaticDataFilterable]
        public int priority;

        public bool showOnLogin;

        [TextArea]
        public string text;

        public override string DisplayName => type.ToString();
        protected override bool ShowIdInInspector => false;

        protected override EmpireNotificationDesc ToSats()
        {
            return new EmpireNotificationDesc
            {
                Id = (int)type,
                NotificationType = type,
                Priority = priority,
                ShowOnLogin = showOnLogin,
                Text = text
            };
        }

        public override Action<List<EmpireNotificationDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEmpireNotificationDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_empire_notification_desc";
        }

        public override object GetPrimaryKey(EmpireNotificationDesc sat)
        {
            return sat.Id;
        }

    }
}



