using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PrimaryProfession
    {
        public partial class Pocket : RishElement<PocketProps, PocketState>, IPropsListener
        {
            private UIPocketKey PocketKey => new() // TODO: Remove. We should pass this only to the abstract pocket once we refactor Pockets
            {
                inventoryEntityId = State.toolbeltEntityId,
                ownerId = Props.playerEntityId,
                itemId = InventoryState.Get(State.toolbeltEntityId).Pockets[State.toolIndex].Contents?.ItemId ?? 0,
                index = State.toolIndex,
                type = UIPocketKey.Type.Toolbelt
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
                placeholderIcon: SimplifiedIcons.Hands,
                placeholderTooltipText: $"{{0}} Tool|~{SkillDesc.Get(Props.skillId).Name}");

            private bool CanDrop(UIPocketKey other)
            {
                var samePocket = RishUtils.SmartCompare(PocketKey, other);
                if (samePocket)
                {
                    return false;
                }

                var otherItemId = other.GetContentsItemId();

                //ignore tools that don't match tool type
                var otherTool = ToolDesc.Get(otherItemId);
                if (otherTool.All(a => a.ToolType != State.toolType))
                {
                    return false;
                }

                return other.type != UIPocketKey.Type.TradeSession && ToolDesc.IsTool(otherItemId);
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
                        if (!ToolDesc.IsTool(pocketItemId))
                        {
                            // Cannot swap a toolbelt item with a non-tool
                            return;
                        }
                    }
                }

                if (other.type == UIPocketKey.Type.Equipment)
                {
                    RequestManager.Shared.PlayerRemoveEquipment(EquipmentSlot.GetSlotType(other.index), pocket, (int)other.inventoryEntityId);
                }
                else
                {
                    var otherInventory = InventoryState.Get(other.inventoryEntityId);
                    var otherPocketContent = otherInventory.GetPocketContents(other.index);
                    var otherQuantity = otherInventory.Pockets[other.index].Contents.Quantity;
                    pocket.index = ToolDesc.ToolbeltPocketIndex(otherPocketContent.ItemId);

                    RequestManager.Shared.SwapPocketContents(other, pocket, otherQuantity);
                }
            }

            private void OnDropNowhere() => LocalPlayerAction.DropItems(PocketKey);

            private void Setup()
            {
                var toolType = SpacetimeService.conn.Db.ToolTypeDesc.SkillId.Find(Props.skillId)?.Id ?? 0;
                SetToolType(toolType);
                SetToolIndex(toolType - 1);

                SetToolbeltEntityId(InventoryState.GetByOwner(Props.playerEntityId, 1)?.EntityId ?? 0);
            }
        }

        [RishValueType]
        public struct PocketProps
        {
            public ulong playerEntityId;
            public int skillId;
        }

        [RishValueType]
        public struct PocketState
        {
            public ulong toolbeltEntityId;
            public int toolIndex;
            public int toolType;
        }
    }
}