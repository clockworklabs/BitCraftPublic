using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using System.Collections;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.VFX.Emitters
{
    [Serializable]
    public class PassiveCraftVisualRule
    {
        public enum EnableMode
        {
            Together,
            OneByOne
        }

        public enum ProgressFilter
        {
            Ongoing,
            Complete,
            OngoingOrComplete,
        }

        public string RuleName
        {
            get
            {
                if (gameObjectNames == null || gameObjectNames.Length == 0)
                {
                    return "Rule";
                }

                return string.Join(", ", gameObjectNames);
            }
        }

        [LabelText("Enable"), HorizontalGroup("GameObjects")]
        public string[] gameObjectNames;

        [HideLabel, HorizontalGroup("GameObjects", width: 150)]
        public EnableMode enableMode;

        [ToggleButtons("Any Recipe", "A specific recipe"), LabelText("when"), LabelWidth(60)]
        public bool anyRecipe;
        
        [HideIf(nameof(anyRecipe))]
        [ValueDropdown("GetFilteredRecipes", IsUniqueList = true, DrawDropdownForListElements = false, SortDropdownItems = true)]
        public List<Crafting> recipes;

        [FormerlySerializedAs("craftMode")]
        [LabelText("is"), LabelWidth(30)]
        public ProgressFilter progressFilter;

        [ToggleButtons("Any slot", "A specific slot"), LabelText("in"), LabelWidth(30)]
        public bool anySlot;

        [HideIf(nameof(anySlot)), HideLabel]
        public int slot;

#if UNITY_EDITOR && ODIN_INSPECTOR
        private IEnumerable GetFilteredRecipes(InspectorProperty prop)
        {
            var parentProp = prop.FindParent(p => p.ValueEntry?.WeakSmartValue is PassiveCraftVisualRuleset, false);
            if (parentProp == null)
            {
                return null;
            }
            
            var ruleset = parentProp.ValueEntry?.WeakSmartValue as PassiveCraftVisualRuleset;
            if (ruleset == null)
            {
                return null;
            }

            StaticDataCache<Crafting>.Refresh();
            var buildingType = ruleset.buildingTypeFilter;
            return StaticDataCache<Crafting>.Get()
                .Where(c => c.isPassive)
                .Where(c => buildingType == null ||
                            (buildingType != null && buildingType == c.buildingRequired.Building))
                .Select(c => new ValueDropdownItem($"[{c.id}] {c.DisplayName}", c));
        }
#endif
    }
}