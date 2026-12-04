using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public partial class Resource
    {
        [Serializable]
        public struct DestroyBuildingOutcome
        {
            public float probabilityWeight;
            public Building building;
            public Vector2Int radius;

#if UNITY_EDITOR && ODIN_INSPECTOR
            public static string GetListLabel(InspectorProperty prop)
            {
                var thisObj = (DestroyBuildingOutcome)prop.ValueEntry.WeakSmartValue;
                float actualProbability = 1.0f;
                var parentListProp = prop.FindParent(parent => parent.ValueEntry.WeakSmartValue is List<DestroyBuildingOutcome>, false);
                if (parentListProp != null)
                {
                    var parentList = parentListProp.ValueEntry.WeakSmartValue as List<DestroyBuildingOutcome>;
                    float totalProbability = parentList?.Sum(roll => roll.probabilityWeight) ?? 1.0f;
                    actualProbability = totalProbability > 0.0f ? thisObj.probabilityWeight / totalProbability : 0.0f;
                }

                return thisObj.building != null ?
                    $"[{actualProbability * 100:0.0}%] {thisObj.building.DisplayName}" :
                    $"[{actualProbability * 100:0.0}%] None";
            }
#endif

            public ResourceDestroyBuildingOutcome ToSats()
            {
                return new ResourceDestroyBuildingOutcome
                {
                    Probability = probabilityWeight,
                    BuildingId = building != null ? building.id : 0,
                    RadiusMin = radius.x,
                    RadiusMax = radius.y,
                };
            }
        }
    }
}