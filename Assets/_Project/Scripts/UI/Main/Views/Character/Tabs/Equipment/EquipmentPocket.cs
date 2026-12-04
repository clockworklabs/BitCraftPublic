using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CharacterEquipmentTab
    {
        public partial class EquipmentPocket : RishElement<EquipmentPocketProps>
        {
            protected override Element Render() => CharacterModal.Pocket.Create(
                pocketKey: new UIPocketKey
                {
                    inventoryEntityId = (ulong)Props.presetIndex, // EquipmentPocket use EquipmentState or EquipmentPresets
                    ownerId = Props.entityId,
                    itemId = 0, // Retrieved by EquipmentState at Pocket index
                    index = EquipmentSlot.GetSlotIndex(Props.slot),
                    type = UIPocketKey.Type.Equipment,
                },
                canDrop: Sappy.CanDrop,
                onDrop: Sappy.OnDrop,
                onDropNowhere: Sappy.OnDropNowhere,
                placeholderIcon: Props.slot switch
                {
                    EquipmentSlotType.HeadArtifact => SimplifiedIcons.PowerSource,
                    EquipmentSlotType.TorsoArtifact => SimplifiedIcons.PowerSource,
                    EquipmentSlotType.HandArtifact => SimplifiedIcons.PowerSource,
                    EquipmentSlotType.FeetArtifact => SimplifiedIcons.PowerSource,
                    EquipmentSlotType.HeadClothing => SimplifiedIcons.Head,
                    EquipmentSlotType.TorsoClothing => SimplifiedIcons.Shirt,
                    EquipmentSlotType.HandClothing => SimplifiedIcons.Hands,
                    EquipmentSlotType.BeltClothing => SimplifiedIcons.Belt,
                    EquipmentSlotType.LegClothing => SimplifiedIcons.Pants,
                    EquipmentSlotType.FeetClothing => SimplifiedIcons.Shoes,
                    EquipmentSlotType.ForestryCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.ForestryInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.CarpentryCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.CarpentryInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.MasonryCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.MasonryInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.MiningCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.MiningInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.SmithingCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.SmithingInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.LeatherworkingCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.LeatherworkingInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.HuntingCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.HuntingInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.TailoringCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.TailoringInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.FarmingCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.FarmingInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.FishingCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.FishingInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.ForagingCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.ForagingInstrument => SimplifiedIcons.Tool,
                    EquipmentSlotType.ScholarCharm => SimplifiedIcons.Featured,
                    EquipmentSlotType.ScholarInstrument => SimplifiedIcons.Tool,
                    _ => SimplifiedIcons.Placeholder
                },
                placeholderTooltipText: Props.slot.GetName());

            [SapTarget]
            private bool CanDrop(UIPocketKey other) => other.type == UIPocketKey.Type.PlayerInventory &&
                                                       EquipmentDesc.TryGet(other.GetContentsItemId(), out var equipmentDesc) &&
                                                       equipmentDesc.Slots.Contains(Props.slot);

            [SapTarget]
            private void OnDrop(UIPocketKey other)
            {
                var equipAbility = new AbilityEquip(other.index, other.inventoryEntityId, other.type);
                if (!equipAbility.TryExecute(out var error))
                {
                    UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
                }
            }

            [SapTarget]
            private void OnDropNowhere() => LocalPlayerAction.DropItems(new UIPocketKey { index = EquipmentSlot.GetSlotIndex(Props.slot), inventoryEntityId = (ulong)Props.presetIndex, type = UIPocketKey.Type.Equipment });
        }

        [RishValueType]
        public struct EquipmentPocketProps
        {
            public ulong entityId;
            public int presetIndex;
            public EquipmentSlotType slot;
        }
    }
}