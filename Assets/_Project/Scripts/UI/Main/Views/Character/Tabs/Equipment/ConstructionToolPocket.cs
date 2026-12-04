// using System.Linq;
// using BitCraft.Spacetime;
// using RishUI;
//
// namespace BitCraft.UI.Randy
// {
//     public partial class CharacterEquipmentTab
//     {
//         public partial class ConstructionToolPocket : RishElement<ConstructionToolPocketProps, ConstructionToolPocketState>, IPropsListener
//         {
//             private const int ToolIndex = 13;
//             private const int ToolType = 14;
//             private UIPocketKey PocketKey => new()
//             {
//                 inventoryEntityId = State.toolbeltEntityId,
//                 ownerId = Props.entityId,
//                 itemId = InventoryState.Get(State.toolbeltEntityId).Pockets[ToolIndex].Contents?.ItemId ?? 0,
//                 index = ToolIndex,
//                 type = UIPocketKey.Type.Toolbelt
//             };
//
//             void IPropsListener.PropsDidChange()
//             {
//                 Setup();
//             }
//             void IPropsListener.PropsWillChange() { }
//
//             protected override Element Render() => CharacterModal.Pocket.Create(
//                     pocketKey: PocketKey,
//                     canDrop: CanDrop,
//                     onDrop: OnDrop,
//                     onDropNowhere: OnDropNowhere,
//                     placeholderIcon: SimplifiedIcons.Construction,
//                     placeholderTooltipText: "Construction Tool");
//
//             private bool CanDrop(UIPocketKey other)
//             {
//                 var samePocket = RishUtils.SmartCompare(PocketKey, other);
//                 if (samePocket)
//                 {
//                     return false;
//                 }
//
//                 var otherItemId = other.GetContentsItemId();
//
//                 //ignore tools that don't match tool type
//                 var otherTool = ToolDesc.Get(otherItemId);
//                 if (otherTool.All(a => a.ToolType != ToolType))
//                 {
//                     return false;
//                 }
//
//                 return other.type != UIPocketKey.Type.TradeSession && ToolDesc.IsTool(otherItemId);
//             }
//
//             private void OnDrop(UIPocketKey other)
//             {
//                 var pocket = PocketKey;
//                 if (RishUtils.SmartCompare(pocket, other))
//                 {
//                     return;
//                 }
//
//                 if (other.type == UIPocketKey.Type.Toolbelt)
//                 {
//                     // Toolbelt needs to swap against a tool or equipment
//                     var inventory = InventoryState.Get(pocket.inventoryEntityId);
//                     var pocketContent = inventory.GetPocketContents(pocket.index);
//                     if (pocketContent?.ItemType == ItemType.Item)
//                     {
//                         var pocketItemId = pocketContent.ItemId;
//                         if (!ToolDesc.IsTool(pocketItemId))
//                         {
//                             // Cannot swap a toolbelt item with a non-tool
//                             return;
//                         }
//                     }
//                 }
//
//                 if (other.type == UIPocketKey.Type.Equipment)
//                 {
//                     RequestManager.Shared.PlayerRemoveEquipment((EquipmentSlotType)other.index, pocket);
//                 }
//                 else
//                 {
//                     var otherInventory = InventoryState.Get(other.inventoryEntityId);
//                     var otherPocketContent = otherInventory.GetPocketContents(other.index);
//                     var otherQuantity = otherInventory.Pockets[other.index].Contents.Quantity;
//                     pocket.index = ToolDesc.ToolbeltPocketIndex(otherPocketContent.ItemId);
//
//                     RequestManager.Shared.SwapPocketContents(other, pocket, otherQuantity);
//                 }
//             }
//
//             private void OnDropNowhere() => LocalPlayerAction.DropItems(PocketKey);
//
//             private void Setup()
//             {
//                 SetToolbeltEntityId(InventoryState.GetByOwner(Props.entityId, 1)?.EntityId ?? 0);
//             }
//         }
//
//         [RishValueType]
//         public struct ConstructionToolPocketProps
//         {
//             public ulong entityId;
//         }
//
//         [RishValueType]
//         public struct ConstructionToolPocketState
//         {
//             public ulong toolbeltEntityId;
//         }
//     }
// }