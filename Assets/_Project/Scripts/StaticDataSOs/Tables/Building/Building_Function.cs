using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class Building
    {
        [Serializable]
        public struct Function
        {
            [Required]
            public BuildingType buildingType;

            public int tier;

            public int craftingSlots;

            [HorizontalGroup("Storage")]
            public int storageSlots;

            [EnableIf("@this.storageSlots > 0"), HorizontalGroup("Storage")]
            public int itemSlotSize;

            [HorizontalGroup("Cargo")]
            public int cargoSlots;

            [EnableIf("@this.cargoSlots > 0"), HorizontalGroup("Cargo")]
            public int cargoSlotSize;

            [EnableIf("@this.cargoSlots > 0"), LabelText("Cargo allowed per slot"),
             ToggleButtons("Certain Cargo", "Any Cargo"), HorizontalGroup("CargoLock")]
            public bool onlyCertainCargoAllowed;

            [EnableIf(nameof(onlyCertainCargoAllowed)), HorizontalGroup("CargoLock")]
            public List<Cargo> allowedCargoPerSlot;

            public int refiningSlots;

            public int refiningCargoSlots;

            public int concurrentCraftsPerPlayer;

            public int tradeOrders;

            public bool terraform;

            public int housingSlots;

            [EnableIf("@this.housingSlots != 0")]
            public uint housingIncome;

            public BuildingFunction ToSats()
            {
                return new BuildingFunction
                {
                    FunctionType = buildingType.id,
                    Level = tier,
                    CraftingSlots = craftingSlots,
                    StorageSlots = storageSlots,
                    CargoSlots = cargoSlots,
                    RefiningSlots = refiningSlots,
                    RefiningCargoSlots = refiningCargoSlots,
                    CargoSlotSize = cargoSlotSize != 0 ? cargoSlotSize : 6000, // 6000 is the default slot size that can hold 1 cargo, and this is what the server used to do when loading csv.
                    ItemSlotSize = itemSlotSize != 0 ? itemSlotSize : 6000,
                    TradeOrders = tradeOrders,
                    AllowedItemIdPerSlot = allowedCargoPerSlot == null || !onlyCertainCargoAllowed ? new List<int>() :
                        allowedCargoPerSlot.Select(i => i.id).ToList(),
                    ConcurrentCraftsPerPlayer = (byte)concurrentCraftsPerPlayer,
                    Terraform = terraform,
                    HousingSlots = housingSlots,
                    HousingIncome = housingIncome,
                };
            }
        }
    }
}