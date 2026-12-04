using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.StaticData
{
    public class RecipePerformanceList : ScriptableObject
    {
        public List<RecipePerformance> recipePerformances;

#if UNITY_EDITOR
        [Button("Refresh", Icon = SdfIconType.ArrowClockwise, ButtonHeight = 30, ButtonAlignment = 0),
         PropertyOrder(-1), HorizontalGroup("Buttons", width:110)]
        public void Refresh()
        {
            recipePerformances =
                AssetDatabaseExtensions.DeepFindAllAssetsOfType<RecipePerformance>(StaticDataHelper
                    .StaticDataGlobalsPath).ToList();
            EditorUtility.SetDirty(this);
        }
#endif
    }
}