using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class Find : RishElement<FindProps, FindState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render()
            {
                if (!State.canBeFound)
                {
                    return Element.Null;
                }

                return EntityDetailPanel.Create(
                    title: "Find",
                    children: P.Create(
                        className: new ClassName
                        {
                            "themed",
                            "azure",
                            "text-center"
                        },
                        text: $"May be found in <style=highlight><style=inline-icon-2>{SimplifiedIcons.Inventory}</style> Ruins Chests</style>",
                        enableRichText: true));
            }

            private void InitState()
            {
                foreach (var lootChestDesc in SpacetimeService.conn.Db.LootChestDesc.Iter())
                {
                    foreach (var lootTableId in lootChestDesc.LootTables)
                    {
                        var lootTableDesc = SpacetimeService.conn.Db.LootTableDesc.Id.Find(lootTableId);

                        foreach (var lootItemStack in lootTableDesc.LootItemStacks)
                        {
                            if (lootItemStack.ItemStack.ItemId == Props.entityId)
                            {
                                SetCanBeFound(true);
                                return;
                            }
                        }
                    }
                }
            }
        }

        [RishValueType]
        public struct FindProps
        {
            public int entityId;
        }

        [RishValueType]
        public struct FindState
        {
            public bool canBeFound;
        }
    }
}