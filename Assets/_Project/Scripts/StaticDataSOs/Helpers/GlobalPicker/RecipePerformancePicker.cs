using System;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public class RecipePerformancePicker : GlobalPicker<RecipePerformance>
    {
#if UNITY_EDITOR && ODIN_INSPECTOR
        protected override string Editor_GetDropdownItemName(RecipePerformance obj)
        {
            return obj.DetermineFriendlyName();
        }

        protected override string GetNewObjectName(ScriptableObject obj)
        {
            var p = obj as RecipePerformance;
            if (p == null)
            {
                return "Error";
            }
            
            return p.DetermineFileName();
        }

        protected override void Editor_SetupNewObjectFields(RecipePerformance newObj)
        {
            base.Editor_SetupNewObjectFields(newObj);
            newObj.Editor_GenerateIdIfBad();
        }

        protected override void Editor_OnNewObjectedCreated(RecipePerformance newObj)
        {
            base.Editor_OnNewObjectedCreated(newObj);

            newObj.Editor_CreateAudioMap();
            
            var performanceList = StaticDataHelper.LoadGlobal<RecipePerformanceList>();
            if (!performanceList.recipePerformances.Contains(newObj))
            {
                performanceList.recipePerformances.Add(newObj);
                EditorUtility.SetDirty(performanceList);
            }
        }
#endif

        public int GetId()
        {
            if (obj == null)
            {
                return 0;
            }
            return obj.id;
        }

        public override string ToString()
        {
            if (obj == null)
            {
                return "Null";
            }

            return obj.DetermineFriendlyName();
        }
    }
}