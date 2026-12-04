using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public class PointGroupPicker : GlobalPicker<PointGroup>
    {
        public float Points => obj != null ? obj.points : 0;
#if UNITY_EDITOR && ODIN_INSPECTOR
        protected override string Editor_GetDropdownItemName(PointGroup p)
        {
            return $"{p.name} ({p.points})";
        }
#endif

        public override string ToString()
        {
            return obj != null ? $"{obj.name} ({obj.points: 0.00})" : "Null";
        }
    }
}