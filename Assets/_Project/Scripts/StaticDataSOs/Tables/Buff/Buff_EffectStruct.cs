using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public partial class Buff
    {
        [Serializable]
        public struct BuffEffect
        {
            [Required]
            public Buff buff;

            [HorizontalGroup, LabelText("Duration"), ToggleButtons("Point Group", "Hard-Coded")]
            public bool usePointGroup;

            [HorizontalGroup, HideIf(nameof(usePointGroup)), HideLabel, Unit(Units.Second)]
            public int duration;

            [HorizontalGroup, ShowIf(nameof(usePointGroup)), HideLabel]
            public PointGroupPicker durationPointGroup;

            public Spacetime.BuffEffect ToSats()
            {
                var d = duration;
                if (usePointGroup)
                {
                    d = Mathf.RoundToInt(durationPointGroup?.Points ?? 0);
                }
                return new Spacetime.BuffEffect { BuffId = buff.id, Duration = d };
            }
        }
    }
}