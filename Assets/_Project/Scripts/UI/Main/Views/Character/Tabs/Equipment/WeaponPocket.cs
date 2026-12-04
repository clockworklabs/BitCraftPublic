using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CharacterEquipmentTab
    {
        public partial class WeaponPocket : RishElement<CharacterWeaponPocketProps, CharacterWeaponPocketState>, IPropsListener
        {
            private UIPocketKey PocketKey => new()
            {
                inventoryEntityId = State.inventoryEntityId,
                ownerId = Props.entityId,
                itemId = InventoryState.Get(State.inventoryEntityId).GetPocketContents(InventoryState.WeaponPocketIndex)?.ItemId ?? 0,
                index = InventoryState.WeaponPocketIndex,
                type = UIPocketKey.Type.Toolbelt,
            };

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => CharacterModal.Pocket.Create(
                pocketKey: PocketKey,
                canDrop: CanDrop,
                onDrop: OnDrop,
                onDropNowhere: OnDropNowhere,
                placeholderIcon: SimplifiedIcons.Swing,
                placeholderTooltipText: "Weapon");

            private bool CanDrop(UIPocketKey other)
            {
                var samePocket = RishUtils.SmartCompare(PocketKey, other);
                if (samePocket)
                {
                    return false;
                }

                var otherItemId = other.GetContentsItemId();

                return WeaponDesc.IsWeapon(otherItemId);
            }

            private void OnDrop(UIPocketKey other)
            {
                var pocket = PocketKey;
                if (RishUtils.SmartCompare(pocket, other))
                {
                    return;
                }

                if (other.type == UIPocketKey.Type.Toolbelt)
                {
                    // Toolbelt needs to swap against a tool or equipment
                    var inventory = InventoryState.Get(pocket.inventoryEntityId);
                    var pocketContent = inventory.GetPocketContents(pocket.index);
                    if (pocketContent?.ItemType == ItemType.Item)
                    {
                        var pocketItemId = pocketContent.ItemId;
                        if (!WeaponDesc.IsWeapon(pocketItemId))
                        {
                            // Cannot swap a toolbelt weapon with a non-weapon
                            return;
                        }
                    }
                }

                if (other.type == UIPocketKey.Type.Equipment)
                {
                    RequestManager.Shared.PlayerRemoveEquipment(
                        EquipmentSlot.GetSlotType(other.index), pocket, (int)other.inventoryEntityId);
                }
                else
                {
                    var otherInventory = InventoryState.Get(other.inventoryEntityId);
                    var otherPocketContent = otherInventory.GetPocketContents(other.index);
                    var otherQuantity = otherPocketContent.Quantity;
                    pocket.index = InventoryState.WeaponPocketIndex;

                    RequestManager.Shared.SwapPocketContents(other, pocket, otherQuantity);
                }
            }

            private void OnDropNowhere() => LocalPlayerAction.DropItems(PocketKey);

            private void Setup() => SetInventoryEntityId(InventoryState.GetByOwner(Props.entityId, Player.ToolbeltInventoryIndex)?.EntityId ?? 0);
        }

        [RishValueType]
        public struct CharacterWeaponPocketProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct CharacterWeaponPocketState
        {
            public ulong inventoryEntityId;
        }
    }
}