using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class Pocket
    {
        public Pocket(Pocket other) : this()
        {
            Volume = other.Volume;
            Contents = other.Contents?.Clone();
        }

        public Pocket Clone()
        {
            return new Pocket(this);
        }

        public Pocket(int volume = 0)
        {
            Volume = volume;
            Contents = null;
        }

        public int AvailableSpace
        {
            get
            {
                if (Contents == null)
                {
                    return Volume;
                }

                return Volume - Contents.Volume;
            }
        }

        public int CanFitQuantity(int volume)
        {
            if (Volume == -1 || volume == 0)
            {
                return int.MaxValue;
            }

            return AvailableSpace / volume;
        }
    }

    public partial class InventoryState
    {
        public bool IsRegionalBank => OwnerEntityId == 0 && PlayerOwnerEntityId != 0;

        public static InventoryState Get(ulong entityId) =>
            SpacetimeService.conn.Db.InventoryState.EntityId.Find(entityId);

        public static bool TryGet(ulong entityId, out InventoryState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public static InventoryState GetByOwner(ulong ownerEntityId, int inventoryIndex = 0,
            ulong playerOwnerEntityId = 0)
        {
            foreach (var item in SpacetimeService.conn.Db.InventoryState.OwnerEntityId.Filter(ownerEntityId))
            {
                if (item.InventoryIndex == inventoryIndex &&
                    (playerOwnerEntityId == 0 || item.PlayerOwnerEntityId == playerOwnerEntityId))
                {
                    return item;
                }
            }

            return null;
        }

        public static List<InventoryState> GetAllByOwner(ulong ownerEntityId)
        {
            return SpacetimeService.conn.Db.InventoryState.OwnerEntityId.Filter(ownerEntityId).ToList();
        }

        private static readonly int PocketVolume = 6000;

        public InventoryState(InventoryState other) : this()
        {
            EntityId = other.EntityId;
            Pockets = other.Pockets.Select(item => item?.Clone()).ToList();
            InventoryIndex = other.InventoryIndex;
            CargoIndex = other.CargoIndex;
            OwnerEntityId = other.OwnerEntityId;
            PlayerOwnerEntityId = other.PlayerOwnerEntityId;
        }

        public InventoryState Clone()
        {
            return new InventoryState(this);
        }

        public InventoryState(int size)
        {
            for (var i = 0; i < size; i++)
            {
                Pockets.Add(new Pocket(PocketVolume));
            }
        }

        public InventoryState(Pocket[] pockets)
        {
            Pockets.AddRange(pockets);
        }

        public bool IsWallet => InventoryIndex == 2;
        public bool IsMainInventory => InventoryIndex == 0;

        public int Size
        {
            get => Pockets.Count;
            set
            {
                Pockets.Clear();
                for (var i = 0; i < value; i++)
                {
                    Pockets.Add(new Pocket(PocketVolume));
                }
            }
        }

        public bool IsEmpty => Pockets == null || Pockets.All(pocket => (pocket?.Contents?.Quantity ?? 0) == 0);

        public int ItemPocketCount => CargoIndex;

        public int CargoPocketCount => Pockets.Count - CargoIndex;

        public void Empty()
        {
            foreach (var pocket in Pockets)
            {
                pocket.Locked = false;
                pocket.Contents = null;
            }
        }

        public void AddPockets(int count)
        {
            for (var i = 0; i < count; i++)
            {
                Pockets.Add(new Pocket(PocketVolume));
            }
        }

        public void RemoveItem(int index)
        {
            if (!(index >= 0 && index < Size))
            {
                return;
            }

            Pockets[index].Contents = null;
        }

        public ItemStack GetPocketContents(int index)
        {
            if (!(index >= 0 && index < Size))
            {
                return null;
            }

            return Pockets[index].Contents;
        }

        public bool TryGetPocketContents(int index, out ItemStack result)
        {
            result = GetPocketContents(index);
            return result != null;
        }

        // Returns the number added
        public int Add(ItemStack itemStack, bool mustAllFit = false)
        {
            var itemStackCopy = itemStack.Clone();
            var oldPockets = Pockets.Select(item => item.Clone()).ToList();
            var origQuantity = itemStack.Quantity;

            // Fill pockets that contain item, but are not yet full;
            for (var i = 0; i < Pockets.Count && itemStackCopy.Quantity > 0; i++)
            {
                var pocket = Pockets[i];
                if (pocket.Contents != null && pocket.Contents.ItemId == itemStackCopy.ItemId)
                {
                    var remaining = itemStackCopy.Quantity;
                    var canFit = itemStackCopy.Item.Volume == 0
                        ? remaining
                        : pocket.AvailableSpace / itemStackCopy.Item.Volume;
                    if (canFit == 0)
                    {
                        continue;
                    }

                    var toAdd = Mathf.Min(canFit, remaining);
                    pocket.Contents.Quantity += toAdd;
                    itemStackCopy.Quantity -= toAdd;
                }
            }

            // Fill empty pockets
            for (var i = 0; i < Pockets.Count && itemStackCopy.Quantity > 0; i++)
            {
                var pocket = Pockets[i];
                if (pocket.Contents == null)
                {
                    var remaining = itemStackCopy.Quantity;
                    var canFit = itemStackCopy.Item.Volume == 0
                        ? remaining
                        : pocket.AvailableSpace / itemStackCopy.Item.Volume;
                    if (canFit == 0)
                    {
                        continue;
                    }

                    var toAdd = Mathf.Min(canFit, remaining);
                    pocket.Contents = new ItemStack();
                    pocket.Contents.Quantity = toAdd;
                    pocket.Contents.ItemId = itemStackCopy.ItemId;
                    itemStackCopy.Quantity -= toAdd;
                }
            }

            if (itemStackCopy.Quantity > 0 && mustAllFit)
            {
                // Failure, rollback
                Pockets.Clear();
                Pockets.AddRange(oldPockets);
                return 0;
            }

            return origQuantity - itemStackCopy.Quantity;
        }

        public bool Fits(ItemStack itemStack)
        {
            var itemStackCopy = itemStack.Clone();
            var origQuantity = itemStack.Quantity;
            var pockets = Pockets.Select(pocket => pocket.Clone()).ToList();
            var volume = itemStackCopy.ItemType == ItemType.Item
                ? ItemDesc.Get(itemStackCopy.ItemId).Volume
                : CargoDesc.Get(itemStackCopy.ItemId).Volume;

            // Fill pockets that contain item, but are not yet full;
            for (var i = 0; i < pockets.Count() && itemStackCopy.Quantity > 0; i++)
            {
                var pocket = pockets[i];
                if (pocket.Contents != null && pocket.Contents.ItemId == itemStackCopy.ItemId &&
                    pocket.Contents.ItemType == itemStackCopy.ItemType)
                {
                    var canFit = pocket.CanFitQuantity(volume);
                    if (canFit == 0)
                    {
                        continue;
                    }

                    var remaining = itemStackCopy.Quantity;
                    var toAdd = Mathf.Min(canFit, remaining);
                    pocket.Contents.Quantity += toAdd;
                    itemStackCopy.Quantity -= toAdd;
                }
            }

            // Fill empty pockets
            for (var i = 0; i < pockets.Count() && itemStackCopy.Quantity > 0; i++)
            {
                var pocket = pockets[i].Clone();
                if (pocket.Contents == null && IsPocketCargo(i) == (itemStackCopy.ItemType == ItemType.Cargo))
                {
                    var canFit = pocket.CanFitQuantity(volume);
                    if (canFit == 0)
                    {
                        continue;
                    }

                    var remaining = itemStackCopy.Quantity;
                    var toAdd = Mathf.Min(canFit, remaining);
                    pocket.Contents = new ItemStack();
                    pocket.Contents.ItemId = itemStackCopy.ItemId;
                    pocket.Contents.Quantity = toAdd;
                    itemStackCopy.Quantity -= toAdd;
                }
            }

            return itemStackCopy.Quantity == 0;
        }

        public int GetFirstEmptyPocketIndex(bool cargo)
        {
            for (var i = 0; i < Pockets.Count(); i++)
            {
                var pocket = Pockets[i];
                if (pocket.Contents == null && IsPocketCargo(i) == cargo)
                    return i;
            }

            return -1;
        }

        public bool IsOwnedByPlayerOrTheirDeployable(Player player)
        {
            if (OwnerEntityId == player.EntityId)
            {
                return true;
            }

            if (DeployableStateV2.TryGet(OwnerEntityId, out var deployable) &&
                deployable.OwnerId == Player.LocalEntityId)
            {
                return true;
            }

            return false;
        }

        public bool Has(IEnumerable<InputItemStack> itemStacks)
        {
            var available = new int[Pockets.Count];
            for (var i = 0; i != Pockets.Count; ++i)
            {
                available[i] = Pockets[i].Contents?.Quantity ?? 0;
            }

            var has = true;
            foreach (var stack in itemStacks)
            {
                if (!has)
                {
                    break;
                }

                var quantity = stack.Quantity;
                for (var i = 0; i != Pockets.Count; ++i)
                {
                    var pocket = Pockets[i];
                    if (pocket.Contents?.ItemId == stack.ItemId && available[i] > 0)
                    {
                        if (quantity <= available[i])
                        {
                            available[i] = available[i] - quantity;
                            quantity = 0;
                            break;
                        }

                        quantity = quantity - available[i];
                        available[i] = 0;
                    }
                }

                if (quantity > 0)
                {
                    has = false;
                }
            }

            return has;
        }

        public bool Has(IEnumerable<ItemStack> itemStacks)
        {
            var available = new int[Pockets.Count];
            for (var i = 0; i != Pockets.Count; ++i)
            {
                available[i] = Pockets[i].Contents?.Quantity ?? 0;
            }

            var has = true;
            foreach (var stack in itemStacks)
            {
                if (!has)
                {
                    break;
                }

                var quantity = stack.Quantity;
                for (var i = 0; i != Pockets.Count; ++i)
                {
                    var pocket = Pockets[i];
                    if (pocket.Contents?.ItemId == stack.ItemId && available[i] > 0)
                    {
                        if (quantity <= available[i])
                        {
                            available[i] = available[i] - quantity;
                            quantity = 0;
                            break;
                        }

                        quantity = quantity - available[i];
                        available[i] = 0;
                    }
                }

                if (quantity > 0)
                {
                    has = false;
                }
            }

            return has;
        }

        public static bool HasInInventoryOrNearbyDeployableInventories(Player player, IEnumerable<ItemStack> itemStacks)
        {
            var inventories = GetNearbyDeployableInventories(player)
                .Concat(new[] { player.Inventory, player.Wallet });

            return itemStacks.All(reqStack =>
                                      inventories.Sum(x => x.QuantityOf(reqStack.ItemType, reqStack.ItemId)) >= reqStack.Quantity);
        }

        public int ItemCount()
        {
            int count = 0;
            foreach (var pocket in Pockets)
            {
                count += pocket.Contents?.Quantity ?? 0;
            }

            return count;
        }

        public int ItemCount(int itemId, ItemType itemType)
        {
            //return Pockets.Where(p => p.Contents != null & p.Contents.ItemType == itemType && p.Contents.ItemId == itemId).Sum(p => p.Contents.Quantity);
            int count = 0;
            foreach (var pocket in Pockets)
            {
                if (pocket.Contents == null)
                {
                    continue;
                }

                if (pocket.Contents.ItemType != itemType || pocket.Contents.ItemId != itemId)
                {
                    continue;
                }

                count += pocket.Contents.Quantity;
            }

            return count;
        }

        //returns false if the inventory doesn't satisfy the list of items provided.
        public bool Remove(IEnumerable<ItemStack> itemStacks, bool force = false)
        {
            if (!force && !Has(itemStacks))
            {
                return false;
            }

            foreach (var stack in itemStacks)
            {
                if (stack == null)
                {
                    continue;
                }

                var quantity = stack.Quantity;
                for (var i = Pockets.Count - 1; i >= 0; --i)
                {
                    var pocket = Pockets[i];
                    if (pocket.Contents == null || pocket.Contents.Quantity == 0)
                    {
                        continue;
                    }

                    var contents = pocket.Contents;
                    if (contents.ItemId == stack.ItemId)
                    {
                        if (quantity < contents.Quantity)
                        {
                            contents.Quantity = contents.Quantity - quantity;
                            pocket.Contents = contents;
                            quantity = 0;
                        }
                        else
                        {
                            pocket.Contents = null;
                            quantity = quantity - contents.Quantity;
                        }

                        Pockets[i] = pocket;
                        if (quantity == 0)
                        {
                            break;
                        }
                    }
                }
            }

            return true;
        }

        public ItemStack RemoveQuantityInPocket(int pocketIndex, int quantity)
        {
            if (pocketIndex < 0 || pocketIndex >= Pockets.Count)
            {
                return null;
            }

            var contents = Pockets[pocketIndex].Contents;
            if (contents == null || quantity < 0 || quantity > contents.Quantity)
            {
                return null;
            }

            if (quantity == contents.Quantity)
            {
                return RemoveItemsInPocket(pocketIndex);
            }

            Pockets[pocketIndex].Contents.Quantity -= quantity;
            var removed = Pockets[pocketIndex].Contents.Clone();
            removed.Quantity = quantity;
            return removed;
        }

        public ItemStack RemoveItemsInPocket(int pocketIndex)
        {
            if (pocketIndex < 0 || pocketIndex >= Pockets.Count)
            {
                return null;
            }

            var contents = Pockets[pocketIndex].Contents;
            Pockets[pocketIndex].Contents = null;
            return contents;
        }

        public void SetItemsInPocket(int pocketIndex, ItemStack itemStack)
        {
            if (pocketIndex < 0 || pocketIndex >= Pockets.Count)
            {
                return;
            }

            Pockets[pocketIndex].Contents = itemStack;
        }

        public int QuantityOfItem(int id)
        {
            return Pockets
                .Where(pocket => pocket?.Contents?.ItemId == id && pocket?.Contents?.ItemType == ItemType.Item)
                .Select(pocket => pocket.Contents.Quantity).DefaultIfEmpty(0).Sum();
        }

        public int QuantityOfCargo(int id)
        {
            return Pockets
                .Where(pocket => pocket?.Contents?.ItemId == id && pocket?.Contents?.ItemType == ItemType.Cargo)
                .Select(pocket => pocket.Contents.Quantity).DefaultIfEmpty(0).Sum();
        }

        public int QuantityOf(ItemStack stack) => QuantityOf(stack.ItemType, stack.ItemId);

        public int QuantityOf(ItemType type, int id) =>
            type == ItemType.Item ? QuantityOfItem(id) : QuantityOfCargo(id);

        public List<PocketKey> ExtractPockets(IEnumerable<ItemStack> itemStacks, ulong entityId)
        {
            var extractedPockets = new List<PocketKey>();
            var tempInventory = Clone();

            foreach (var stack in itemStacks)
            {
                if (stack == null)
                {
                    continue;
                }

                var quantity = stack.Quantity;
                for (var i = tempInventory.Pockets.Count - 1; i >= 0; --i)
                {
                    var pocket = tempInventory.Pockets[i];
                    if (pocket.Contents == null || pocket.Contents.Quantity == 0)
                    {
                        continue;
                    }

                    var contents = pocket.Contents;
                    if (contents.ItemId == stack.ItemId && contents.ItemType == stack.ItemType)
                    {
                        extractedPockets.Add(new PocketKey
                        {
                            InventoryEntityId = EntityId,
                            PocketIndex = i,
                        });

                        if (quantity < contents.Quantity)
                        {
                            contents.Quantity = contents.Quantity - quantity;
                            pocket.Contents = contents;
                            quantity = 0;
                        }
                        else
                        {
                            pocket.Contents = null;
                            quantity = quantity - contents.Quantity;
                        }

                        tempInventory.Pockets[i] = pocket;
                        if (quantity == 0)
                        {
                            break;
                        }
                    }
                }
            }

            return extractedPockets;
        }

        public List<ItemStack> GetItemStacks()
        {
            var stacks = new List<ItemStack>();
            GetItemStacks(ref stacks);
            return stacks;
        }

        public void GetItemStacks(ref List<ItemStack> items)
        {
            foreach (var pocket in Pockets)
            {
                var stack = pocket.Contents;
                if (stack != null)
                {
                    items.Add(stack);
                }
            }
        }

        public bool IsPocketCargo(int pocketIndex)
        {
            return pocketIndex >= CargoIndex;
        }

        // Cargo pockets are always the last in the list - an inventory with no cargo slots will have a cargo index equal to the pocket count (i.e. out of range)
        public bool HoldsCargo => CargoIndex < Pockets.Count && CargoIndex >= 0;
        public bool HoldsItems => CargoIndex != 0;

        // TODO: This is creating unnecessary garbage by calling new ItemStack. We could implement this without creating garbage.
        public static void Added(InventoryState oldState, InventoryState newState, ref List<ItemStack> added)
        {
            added.Clear();
            if (newState.IsEmpty)
            {
                return;
            }

            var stacks = newState.GetItemStacks();
            stacks.Sort((a, b) =>
            {
                var aId = a.ItemId;
                var bId = b.ItemId;
                return aId != bId ? aId.CompareTo(bId) : a.ItemType.CompareTo(b.ItemType);
            });

            var currentCount = stacks[0].Quantity;
            var currentItemId = stacks[0].ItemId;
            var currentItemType = stacks[0].ItemType;
            int oldQty;
            for (var i = 1; i != stacks.Count; ++i)
            {
                var stack = stacks[i];
                if (stack.ItemId != currentItemId || stack.ItemType != currentItemType)
                {
                    oldQty = oldState.QuantityOf(currentItemType, currentItemId);
                    if (currentCount > oldQty)
                    {
                        added.Add(new ItemStack
                        {
                            ItemId = currentItemId,
                            Quantity = currentCount - oldQty,
                            ItemType = currentItemType,
                        });
                    }

                    currentItemId = stack.ItemId;
                    currentCount = stack.Quantity;
                    currentItemType = stack.ItemType;
                }
                else
                {
                    currentCount += stack.Quantity;
                }
            }

            oldQty = oldState.QuantityOf(currentItemType, currentItemId);
            if (currentCount > oldQty)
            {
                added.Add(new ItemStack
                {
                    ItemId = currentItemId,
                    Quantity = currentCount - oldQty,
                    ItemType = currentItemType,
                });
            }
        }

        public List<Pocket> GetCargoPockets()
        {
            return Pockets.Skip(CargoIndex).ToList();
        }

        public List<Pocket> GetItemPockets()
        {
            return Pockets.SkipLast(Pockets.Count - CargoIndex).ToList();
        }

        public bool HasCargoChanged(InventoryState previousState)
        {
            if (GetCargoPockets().Count > 0)
            {
                var oldCargo = previousState.GetCargoPockets()[0].Contents;
                var newCargo = GetCargoPockets()[0].Contents;
                if (oldCargo?.Quantity != newCargo?.Quantity || oldCargo?.ItemId != newCargo?.ItemId)
                {
                    return true;
                }
            }

            return false;
        }

        public static int QuantityOfItem_Player(ulong playerEntityId, int itemId) => SpacetimeService.conn.Db
            .InventoryState.OwnerEntityId.Filter(playerEntityId).Sum(a => a.QuantityOfItem(itemId));

        public static int QuantityOfCargo_Player(ulong playerEntityId, int cargoId) => SpacetimeService.conn.Db
            .InventoryState.OwnerEntityId.Filter(playerEntityId).Sum(a => a.QuantityOfCargo(cargoId));

        public static int QuantityOf_Player(ulong playerEntityId, ItemType type, int id) => type == ItemType.Item
            ? QuantityOfItem_Player(playerEntityId, id)
            : QuantityOfCargo_Player(playerEntityId, id);

        public static IEnumerable<InventoryState>
            GetNearbyDeployableInventories(Player player) =>
            GetNearbyDeployableInventories(player, new List<(SmallHexTile, FootprintType)> { (MobileEntityState.Get(Player.LocalEntityId).Location.ParentSmallTile, FootprintType.Hitbox) });

        public static IEnumerable<InventoryState>
            GetNearbyDeployableInventories(Player player, BuildingState buildingState) =>
            GetNearbyDeployableInventories(player,
                                           buildingState.Footprint(LocationState.Get(buildingState.EntityId).SmallHexTileCoordinates));

        public static IEnumerable<InventoryState>
            GetNearbyDeployableInventories(Player player, DeployableStateV2 deployable) => GetNearbyDeployableInventories(
            player,
            new List<(SmallHexTile, FootprintType)> { (MobileEntityState.Get(deployable.EntityId).Location.ParentSmallTile, FootprintType.Hitbox) });

        public static IEnumerable<InventoryState> GetNearbyDeployableInventories(Player player, SmallHexTile tile) =>
            GetNearbyDeployableInventories(player,
                                           new List<(SmallHexTile, FootprintType)> { (tile, FootprintType.Hitbox) });

        public static IEnumerable<InventoryState> GetNearbyDeployableInventories(Player player,
            ProjectSiteState projectSiteState) => GetNearbyDeployableInventories(player, projectSiteState.Footprint);

        public static IEnumerable<InventoryState> GetNearbyDeployableInventories(Player player,
            List<(SmallHexTile, FootprintType)> footprint)
        {
            foreach (var nearbyDeployable in DeployableStateV2.GetNearbyDeployables(player.EntityId, GetDistance,
                                                                                  ParametersDesc.Values.WithdrawFromDeployablesRange))
            {
                var inventoryState = GetByOwner(nearbyDeployable.EntityId);
                if (inventoryState != null)
                {
                    yield return inventoryState;
                }
            }

            yield break;

            int GetDistance(SmallHexTile location)
            {
                return location.DistanceTo(footprint);
            }
        }

        public static IEnumerable<InventoryState>
            GetNearbyPlayerInventories(Player player) =>
            GetNearbyPlayerInventories(player, GetNearbyDeployableInventories(player));

        public static IEnumerable<InventoryState>
            GetNearbyPlayerInventories(Player player, BuildingState buildingState) =>
            GetNearbyPlayerInventories(player, GetNearbyDeployableInventories(player, buildingState));

        public static IEnumerable<InventoryState>
            GetNearbyPlayerInventories(Player player, DeployableStateV2 deployable) =>
            GetNearbyPlayerInventories(player, GetNearbyDeployableInventories(player, deployable));

        public static IEnumerable<InventoryState>
            GetNearbyPlayerInventories(Player player, ProjectSiteState projectSiteState) =>
            GetNearbyPlayerInventories(player, GetNearbyDeployableInventories(player, projectSiteState));

        public static IEnumerable<InventoryState> GetNearbyPlayerInventories(Player player,
            IEnumerable<InventoryState> nearbyDeployableInventories)
        {
            var wallet = player.Wallet;
            if (wallet != null)
            {
                yield return wallet;
            }

            var playerInventory = player.Inventory;
            if (playerInventory != null)
            {
                yield return playerInventory;
            }

            foreach (var nearbyDeployableInventory in nearbyDeployableInventories)
            {
                yield return nearbyDeployableInventory;
            }
        }

        public int FirstCargoId()
        {
            if (CargoIndex < 0 || CargoIndex >= Pockets.Count)
            {
                return 0;
            }

            return Pockets[CargoIndex].Contents?.ItemId ?? 0;
        }

        public int PocketIndexOf(ItemStack item)
        {
            for (var i = 0; i != Pockets.Count; ++i)
            {
                if (item.ItemId == Pockets[i].Contents?.ItemId && item.ItemType == Pockets[i].Contents?.ItemType &&
                    item.Quantity <= Pockets[i].Contents?.Quantity)
                {
                    return i;
                }
            }

            return -1;
        }

        public static int GetSkillToolPocketIndex(SkillType skillType) => (SpacetimeService.conn.Db.ToolTypeDesc.SkillId.Find((int)skillType)?.Id ?? 0) - 1;

        private static int? _huntingToolPocketIndex;
        public static int HuntingToolPocketIndex => _huntingToolPocketIndex ??= GetSkillToolPocketIndex(SkillType.Hunting);
        public static int WeaponPocketIndex => GetSkillToolPocketIndex(SkillType.Slayer);

        public static void TransferAll(InventoryState sourceInventory, ulong targetInventoryEntityId)
        {
            if (sourceInventory == null || targetInventoryEntityId == 0)
            {
                return;
            }

            var pocketsToTransfer = new Dictionary<int, int>();
            for (var i = 0; i < sourceInventory.Pockets.Count; i++)
            {
                var pocket = sourceInventory.Pockets[i];
                var contents = pocket.Contents;
                if (!pocket.Locked && contents != null && contents.Quantity > 0)
                {
                    pocketsToTransfer.TryAdd(contents.ItemId, i);
                }
            }

            foreach (var pocketIndex in pocketsToTransfer.Values)
            {
                RequestManager.Shared.ItemStackMoveAll(
                    new PocketKey
                    {
                        PocketIndex = pocketIndex,
                        InventoryEntityId = sourceInventory.EntityId
                    }, new PocketKey { InventoryEntityId = targetInventoryEntityId });
            }
        }
    }
}