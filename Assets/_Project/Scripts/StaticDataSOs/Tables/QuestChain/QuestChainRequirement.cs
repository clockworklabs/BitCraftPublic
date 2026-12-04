using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public class QuestChainRequirement
    {
        public enum Type
        {
            QuestChain,
            Level,
            Achievement,
            ItemStack,
            Collectible,
            SecondaryKnowledge,
        }

        [HorizontalGroup, HideLabel]
        public Type type;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.QuestChain)]
        public QuestChain questChain;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Level)]
        public SkillAndLevel skillAndLevel;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Achievement), ReadOnly]
        [InfoBox("Not supported yet")]
        public Achievement achievement;

        [HideLabel, ShowIf(nameof(type), Type.ItemStack)]
        public Stack itemStack;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Collectible), ReadOnly]
        [InfoBox("Not supported yet")]
        public Collectible collectible;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.SecondaryKnowledge), ReadOnly]
        [InfoBox("Not supported yet")]
        public SecondaryKnowledge knowledge;

        public bool IsMet()
        {
            switch (type)
            {
                case Type.QuestChain:
                    if (questChain == null)
                    {
                        return true;
                    }
                    return SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                        .Filter(Player.LocalEntityId)
                        .FirstOrDefault(qcs => qcs.QuestChainDescId == questChain.id)?.Completed ?? false;

                case Type.Level:
                    if (skillAndLevel.skill == null)
                    {
                        return true;
                    }
                    return GetRelevantSkillLevel() >= skillAndLevel.level;

                case Type.ItemStack:
                    if (itemStack.type == ItemType.Cargo && itemStack.cargo == null)
                    {
                        return true;
                    }
                    if (itemStack.type == ItemType.Item && itemStack.item == null)
                    {
                        return true;
                    }
                    return GetRelevantItemCount() >= itemStack.quantity;

                default: return true;
            }
        }

        public QuestRequirement ToSats()
        {
            return type switch
            {
                Type.QuestChain => new QuestRequirement.QuestChain(questChain.id),
                Type.Level => new QuestRequirement.Level(skillAndLevel.ToSats()),
                Type.ItemStack => new QuestRequirement.ItemStack(itemStack.ToSats()),

                _ => throw new NotImplementedException()
            };
        }

        public ChecklistEntry GetChecklistEntry(out bool check)
        {
            check = IsMet();

            var label = "Not implemented yet.";
            switch (type)
            {
                case Type.QuestChain:
                    label = $"Completed (quest={questChain.id})";
                    break;
                case Type.Level:
                    var skill = skillAndLevel.skill;
                    var skillName = skill == null ? "" : skill.id == 1 ? "in Anything" : skill.GetHyperlink();
                    label = $"Level {skillAndLevel.Level} {skillName}";
                    break;
                case Type.ItemStack:
                    label = $"{itemStack.GetHyperlink()} in Inventory";
                    break;
            }

            return new ChecklistEntry(check, label);
        }

        /// <summary>
        /// Returns how far we are from meeting this requirement. Useful for sorting.
        /// </summary>
        public float GetDistance()
        {
            if (IsMet())
            {
                return 0;
            }

            return type switch
            {
                Type.QuestChain => questChain != null ? 1.0f + questChain.GetDistanceToMeetingRequirements() : 0,

                Type.Level => Mathf.Max(0, skillAndLevel.level - GetRelevantSkillLevel()) * 0.1f,

                Type.Achievement => 0,

                Type.ItemStack => GetItemDistance(),

                Type.Collectible => 0,

                Type.SecondaryKnowledge => 0,

                _ => throw new ArgumentOutOfRangeException()
            };
        }

        private int GetRelevantSkillLevel()
        {
            if (skillAndLevel.skill == null)
            {
                return 0;
            }

            var expState = ExperienceState.Get(Player.LocalEntityId);
            if (skillAndLevel.skill.id == 1)
            {
                return expState.GetBestSkill().Level;
            }

            return expState.ExperienceStacks.FirstOrDefault(exp => exp.SkillId == skillAndLevel.skill.id)?
                .Level ?? 0;
        }

        private int GetRelevantItemCount()
        {
            if (itemStack.type == ItemType.Cargo)
            {
                if (itemStack.cargo == null)
                {
                    return 0;
                }
                return InventoryState.QuantityOfCargo_Player(Player.LocalEntityId, itemStack.cargo.id);
            }

            if (itemStack.item == null)
            {
                return 0;
            }
            return InventoryState.QuantityOfItem_Player(Player.LocalEntityId, itemStack.item.id);
        }

        private float GetItemDistance()
        {
            var count = GetRelevantItemCount();
            var missing = Mathf.Max(0, itemStack.quantity - count);
            var percentMissing = missing / (float)itemStack.quantity;
            return 5 * percentMissing;
        }
    }
}