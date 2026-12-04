using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class Food : StaticDataScriptableObject<FoodDesc>
    {
        [StaticDataFilterable, Required]
        public Item item;

        public int hp;

        public int upToHp;

        public int stamina;

        public int upToStamina;

        public int hunger;

        public int teleportationEnergy;

        public bool consumableWhileInCombat;

        public List<Buff.BuffEffect> buffEffects;

        public bool autoConsume;

        [InlineProperty, StaticDataFilterable, ListDrawerSettings(ListElementLabelName = "ToString")]
        public List<Stack> outputItems;

        public override string DisplayName => item != null ? item.DisplayName : "=== Null Item ===";
        protected override bool ShowIdInInspector => false;

        protected override FoodDesc ToSats()
        {
            return new FoodDesc
            {
                ItemId = item.id,
                Hp = hp,
                UpToHp = upToHp,
                Stamina = stamina,
                UpToStamina = upToStamina,
                Hunger = hunger,
                TeleportationEnergy = teleportationEnergy,
                ConsumableWhileInCombat = consumableWhileInCombat,
                Buffs = buffEffects?.Select(b => new BuffEffect { BuffId = b.buff.id, Duration = b.usePointGroup ? (int)b.durationPointGroup.Points : (b.duration == 0 ? null : b.duration) }).ToList() ?? new List<BuffEffect>(),
                AutoConsume = autoConsume,
                OutputItemStacks = outputItems?.Select(itemStack => itemStack.ToSats()).ToList() ?? new List<ItemStack>(),
            };
        }

        public override Action<List<FoodDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportFoodDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_food_desc";
        }

        public override object GetPrimaryKey(FoodDesc sat)
        {
            return sat.ItemId;
        }

    }
}