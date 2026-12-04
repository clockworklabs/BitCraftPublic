using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    public partial class PlaceableGrowth
    {
        [Serializable]
        public struct Possibility
        {
            public float probabilityWeight;
            public Placeable placeable;
            public UnityEngine.Vector2Int radius;

#if UNITY_EDITOR && ODIN_INSPECTOR
            public static string GetListLabel(InspectorProperty prop)
            {
                var thisObj = (Possibility)prop.ValueEntry.WeakSmartValue;
                float actualProbability = 1.0f;
                var parentListProp = prop.FindParent(parent => parent.ValueEntry.WeakSmartValue is List<Possibility>, false);
                if (parentListProp != null)
                {
                    var parentList = parentListProp.ValueEntry.WeakSmartValue as List<Possibility>;
                    float totalProbability = parentList?.Sum(roll => roll.probabilityWeight) ?? 1.0f;
                    actualProbability = thisObj.probabilityWeight / totalProbability;
                }

                return thisObj.placeable != null ?
                    $"[{actualProbability * 100:0.0}%] {thisObj.placeable.DisplayName}" :
                    $"[{actualProbability * 100:0.0}%] -Nothing-";
            }
#endif

            public PlaceableGrowthOutcomeV2 ToSats()
            {
                return new PlaceableGrowthOutcomeV2
                {
                    Probability = probabilityWeight,
                    PlaceableId = placeable != null ? placeable.id : 0,
                    RadiusMin = radius.x,
                    RadiusMax = radius.y,
                };
            }
        }
    }
}