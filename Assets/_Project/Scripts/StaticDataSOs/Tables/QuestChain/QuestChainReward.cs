using System;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public class QuestChainReward
    {
        public enum Type
        {
            ItemStack,
            Experience,
            Achievement,
            Collectible,
            SecondaryKnowledge
        }

        [HorizontalGroup(width: 150), HideLabel]
        public Type type;

        [HideLabel, ShowIf(nameof(type), Type.ItemStack)]
        public Stack itemStack;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Experience)]
        public SkillAndExperience experience;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Achievement), ReadOnly]
        [InfoBox("Not supported yet")]
        public Achievement achievement;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Collectible), ReadOnly]
        [InfoBox("Not supported yet")]
        public Collectible collectible;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.SecondaryKnowledge), ReadOnly]
        [InfoBox("Not supported yet")]
        public SecondaryKnowledge knowledge;

        public QuestReward ToSats()
        {
            return type switch
            {
                Type.ItemStack => new QuestReward.ItemStack(itemStack.ToSats()),

                Type.Experience => new QuestReward.Experience(experience.ToSats()),

                _ => throw new NotImplementedException($"Quest rewards type {type} isn't supported yet.")
            };
        }

        public bool SearchTermMatch(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm)) return true;

            switch (type)
            {
                case Type.ItemStack:
                    if (itemStack.type == ItemType.Item &&
                        LocalizedSearch.Matches(itemStack.item.itemName, searchTerm))
                    {
                        return true;
                    }
                    if (itemStack.type == ItemType.Cargo &&
                        LocalizedSearch.Matches(itemStack.cargo.cargoName, searchTerm))
                    {
                        return true;
                    }

                    break;
                case Type.Experience:
                    if (LocalizedSearch.Matches(experience.skill.skillName, searchTerm))
                    {
                        return true;
                    }
                    break;
            }

            return false;
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        [Button("", Icon = SdfIconType.Calculator, DisplayParameters = false), HorizontalGroup(width:20), ShowIf(nameof(type), Type.Experience)]
        private void AutocalculateExperience(Sirenix.OdinInspector.Editor.InspectorProperty prop)
        {
            if (prop.SerializationRoot.ValueEntry.WeakSmartValue is not QuestChain chain)
            {
                return;
            }

            var req = chain.requirements.FirstOrDefault(r => r.type == QuestChainRequirement.Type.Level);
            
            var expGain = Mathf.RoundToInt(ExperienceStack.ExperienceUntilNextLevel(req?.skillAndLevel.level ?? 0) * 0.1f);
            expGain = Mathf.Max(500, expGain);
            expGain = (expGain / 100) * 100;
            
            experience.skill = req?.skillAndLevel.skill;
            experience.experience = expGain;
            
            UnityEditor.EditorUtility.SetDirty(chain);
        }
#endif
    }
}