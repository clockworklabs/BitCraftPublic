using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using Unity.Serialization;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    [Serializable]
    public abstract class ExperiencePerProgress<T> where T : StaticDataScriptableObject
    {
        [OnValueChanged("RefreshAutoCalc"), HorizontalGroup("TopRow"), LabelWidth(100)]
        public bool manualMode;

        [ValueDropdown("GetSkills"), HideIf(nameof(manualMode)), OnValueChanged("RefreshAutoCalc")]
        [HorizontalGroup("TopRow"), LabelWidth(60)]
        public Skill skill;

        [ShowIf(nameof(manualMode)), LabelText("Experience")]
        public List<SkillAndExperienceGroup> manualExp;

        [HideIf(nameof(manualMode)), LabelText("Experience (Auto-calculated)"), LabelWidth(200), DisableGlobalPicker]
        public PointGroupPicker autoCalc;

#if UNITY_EDITOR && ODIN_INSPECTOR
        private void RefreshAutoCalc(InspectorProperty prop)
        {
            if (manualMode)
            {
                return;
            }

            var recipe = prop.SerializationRoot.ValueEntry.WeakSmartValue as T;
            CalculateAutoExp(recipe);
        }

        private IEnumerable<ValueDropdownItem> GetSkills()
        {
            return StaticDataCache<Skill>.Get().Where(s => s.DisplayName != "ANY")
                .Select(s => new ValueDropdownItem(s.DisplayName, s));
        }

#endif

#if UNITY_EDITOR
        public void CalculateAutoExp(T recipe)
        {
            if (skill == null)
            {
                return;
            }

            var recipeTypeName = typeof(T).Name;
            var tier = CalculateTier(recipe);
            var pointGroupName = tier > 0 ? $"{recipeTypeName}_{skill.skillName}T{tier}_Exp" : "_Zero";
            var allPointGroups = StaticDataHelper.LoadGlobals<PointGroup>();
            var pointGroup = allPointGroups.FirstOrDefault(p => p.name == pointGroupName) ??
                             Create(pointGroupName, tier);
            autoCalc = new PointGroupPicker { obj = pointGroup };
        }

        private PointGroup Create(string name, int tier)
        {
            var group = ScriptableObject.CreateInstance<PointGroup>();
            group.name = name;
            group.points = CalculateDefaultExp(tier);
            AssetDatabase.CreateAsset(group, $"{StaticDataHelper.StaticDataGlobalsPath}/PointGroups/{name}.asset");
            StaticDataHelper.RefreshGlobals<PointGroup>();
            return group;
        }
#endif

        public abstract int CalculateTier(T recipe);
        public abstract float CalculateDefaultExp(int tier);

        public List<ExperienceStackF32> ToSats(T recipe)
        {
            if (manualMode)
            {
                return manualExp?.Select(s => s.ToSats()).ToList() ?? new List<ExperienceStackF32>();
            }

#if UNITY_EDITOR
            CalculateAutoExp(recipe);
#else
            Debug.LogError("You shouldn't be calling ToSats() outside of the editor!");
#endif
            var skillId = skill == null ? 0 : skill.id;
            return new List<ExperienceStackF32> { new() { SkillId = skillId, Quantity = autoCalc.Points } };
        }

        public float GetExperience()
        {
            if (manualMode)
            {
                return manualExp?.FirstOrDefault().PointGroup != null ? manualExp.First().PointGroup.points : 0;
            }

            return autoCalc?.Points ?? 0;
        }
    }
}