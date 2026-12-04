using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public class QuestStageCompletionCondition
    {
        public enum Type
        {
            ItemStack,
            Achievement,
            Collectible,
            Level,
            SecondaryKnowledge,
            EquippedItem,
        }

        [HorizontalGroup, HideLabel]
        public Type type;

        [HideLabel, ShowIf(nameof(type), Type.ItemStack)]
        public Stack itemStack;

        [ShowIf(nameof(type), Type.ItemStack)]
        public bool consumeStack;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Achievement), ReadOnly]
        [InfoBox("Not supported yet")]
        public Achievement achievement;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Collectible)]
        public Collectible collectible;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.Level), ReadOnly]
        [InfoBox("Not supported yet")]
        public SkillAndLevel skillAndLevel;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.SecondaryKnowledge)]
        public SecondaryKnowledge knowledge;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), Type.EquippedItem), ReadOnly]
        [InfoBox("Not supported yet")]
        public Equipment equipment;

        public bool IsMet()
        {
            // When adding support for new types, remember to update CompletionConditionListener.cs
            switch (type)
            {
                case Type.ItemStack:
                    return InventoryState.HasInInventoryOrNearbyDeployableInventories(Player.Local, new[] { itemStack.ToSats() });

                case Type.Collectible:
                    return collectible == null || Player.Local.Vault.GetCollectibleWithId(collectible.id) != null;

                case Type.SecondaryKnowledge:
                    return knowledge == null || Discovery.AcquiredSecondaryKnowledge(knowledge.id);

                default:
                    return true;
            }
        }

        public CompletionCondition ToSats()
        {
            return type switch
            {
                Type.ItemStack => new CompletionCondition.ItemStack(new ItemStackCompletionCondition
                {
                    ItemStack = itemStack.ToSats(),
                    IsConsumed = consumeStack
                }),

                Type.Collectible => new CompletionCondition.Collectible(collectible != null ? collectible.id : 0),

                Type.SecondaryKnowledge => new CompletionCondition.SecondaryKnowledge(knowledge != null ? knowledge.id : 0),

                _ => throw new NotImplementedException()
            };
        }
    }
}