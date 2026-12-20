using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Details
        {
            public partial class Overview
            {
                private partial class Materials : RishElement<CraftingOverviewProps>, IMountingListener
                {
                    void IMountingListener.ElementDidMount()
                    {
                        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                    }
                    void IMountingListener.ElementWillUnmount()
                    {
                        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                    }

                    protected override Element Render()
                    {
                        var started = Props.status != Status.Unstarted;

                        var recipe = CraftingRecipeDesc.Get(Props.recipeId);

                        var materials = new Children();
                        foreach (var stack in recipe.ConsumedItemStacks)
                        {
                            var id = stack.ItemId;
                            var isCargo = stack.ItemType == ItemType.Cargo;

                            var required = stack.Quantity * Props.multiplier;
                            int count;
                            if (started)
                            {
                                count = 0;
                            }
                            else
                            {
                                // TODO: Quick fix before EA release to not make any drastic/risky changes. We should NOT access Game State in the Render function.
                                var inventories = InventoryState.GetNearbyPlayerInventories(Player.Local, BuildingState.Get(Props.entityId))?.ToArray();
                                count = inventories?.Sum(x => x.QuantityOf(stack.ItemType, stack.ItemId)) ?? 0;
                            }

                            var badges = started || count >= required ? EntityBadges.Sufficient : EntityBadges.None;
                            var frame = isCargo
                                ? CargoConcept.Create(id: id, badges: (CargoBadges)badges)
                                : ItemConcept.Create(id: id, badges: (ItemBadges)badges);

                            materials.Add(VStack.Create(
                                className: "align-items-center",
                                gap: 2,
                                children: new Children
                                {
                                    frame,
                                    H6.Create(text: started ? $"{required}" : $"{{0}}/{{1}}|~{count}|~{required}")
                                }));
                        }

                        return VStack.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "justify-content-center",
                                "align-items-center"
                            },
                            gap: 5,
                            children: new Children
                            {
                                H5.Create(text: "Materials Required"),
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "justify-content-center",
                                        "align-items-center"
                                    },
                                    gap: 1,
                                    children: materials)
                            });
                    }

                    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
                    {
                        if (Props.status != Status.Unstarted || newValue.OwnerEntityId != Player.LocalEntityId)
                        {
                            return;
                        }

                        Dirty();
                    }
                }
            }
        }
    }
}