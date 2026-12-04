using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable]
    public struct InputStack
    {
        [HorizontalGroup(width: 50), HideLabel]
        public int quantity;

        [HorizontalGroup(width: 90), HideLabel]
        public ItemType type;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), ItemType.Item)]
        public Item item;

        [HorizontalGroup, HideLabel, ShowIf(nameof(type), ItemType.Cargo)]
        public Cargo cargo;

        [HorizontalGroup("Bottom", width: 0.4f), LabelWidth(150)]
        public int discoveryScore;

        [HorizontalGroup("Bottom", width: 13), HideLabel]
        public bool hasConsumptionChance;

        [HorizontalGroup("Bottom"), Range(0, 1), LabelWidth(150), EnableIf("hasConsumptionChance")]
        public float consumptionChance;

        public InputStack(Item item, int quantity, int discoveryScore = 0)
        {
            this.item = item;
            this.quantity = quantity;
            type = ItemType.Item;
            cargo = null;
            this.discoveryScore = discoveryScore;
            hasConsumptionChance = false;
            consumptionChance = 0;
        }

        public InputStack(Cargo cargo, int quantity, int discoveryScore = 0)
        {
            this.cargo = cargo;
            this.quantity = quantity;
            type = ItemType.Cargo;
            item = null;
            this.discoveryScore = discoveryScore;
            hasConsumptionChance = false;
            consumptionChance = 0;
        }

        public override string ToString()
        {
            if (type == ItemType.Item)
            {
                return item != null ? $"{quantity}x {item.itemName}" : "Null Item";
            }

            return cargo != null ? $"{quantity}x {cargo.cargoName}" : "Null Cargo";
        }

        public InputItemStack ToSats()
        {
            return new InputItemStack
            {
                ItemId = type == ItemType.Item ? item.id : cargo.id,
                Quantity = quantity,
                ItemType = type,
                DiscoveryScore = discoveryScore,
                ConsumptionChance = hasConsumptionChance ? consumptionChance : 1.0f,
            };
        }
    }
}