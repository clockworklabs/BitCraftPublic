using BitCraft.Global;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange : RishElement<HexiteExchangeProps, HexiteExchangeState>, IMountingListener, IPropsListener
    {
        public enum Tab { PremiumItems, Services, HexiteShards, Count }
        
        public static bool IsOpen { get; set; }
        
        void IMountingListener.ElementDidMount()
        {
            IsOpen = true;
            
            SpacetimeService.global.Db.PlayerShardState.OnUpdate += PlayerShardState_OnUpdate;
            Setup(SpacetimeService.global.Db.PlayerShardState.EntityId.Find(Player.LocalEntityId));
        }
        void IMountingListener.ElementWillUnmount()
        {
            IsOpen = false;
            
            SpacetimeService.global.Db.PlayerShardState.OnUpdate -= PlayerShardState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetIndex((int)Props.initialTab);
        }
        void IPropsListener.PropsWillChange() { }
        
        protected override Element Render()
        {
            if (State.selected.HasValue)
            {
                return Screen.Create(
                    tab: (Tab)State.index,
                    shards: State.shards,
                    content: Details.Create(listing: State.selected.Value, shards: State.shards, backAction: Sappy.ClearSelection),
                    canGoBack: true,
                    backAction: Sappy.ClearSelection);
            }
            
            var tabs = new RishList<LargeTab>();
            for (int i = 0, n = (int)Tab.Count; i < n; i++)
            {
                var tab = (Tab)i;
                tabs.Add(new LargeTab
                {
                    icon = GetIcon(tab),
                    label = GetTitle(tab),
                    content = tab switch
                    {
                        Tab.PremiumItems => PremiumItems.Create(shards: State.shards, selectionAction: Sappy.SetSelected),
                        Tab.Services => Services.Create(shards: State.shards, selectionAction: Sappy.SetSelected),
                        Tab.HexiteShards => HexiteShards.Create(shards: State.shards),
                    }
                });
            }
            
            return LargeTabsNavigator.Create(
                className: "flex-grow-1",
                tabs: tabs,
                centeredTabs: true,
                index: State.index,
                onNavigation: SappyState.SetIndex);
        }

        [SapTarget]
        private void SetSelected(ListingInfo value)
        {
            SetSelected((ListingInfo?)value);
        }
        [SapTarget]
        private void ClearSelection() => SetSelected((ListingInfo?)null);

        private static string GetIcon(Tab tab) => tab switch
        {
            Tab.PremiumItems => SimplifiedIcons.PremiumItem,
            Tab.Services => SimplifiedIcons.Tool,
            Tab.HexiteShards => SimplifiedIcons.HexiteShardStore,
        };
        private static string GetTitle(Tab tab) => tab switch
        {
            Tab.PremiumItems => "Premium Items",
            Tab.Services => "Services",
            Tab.HexiteShards => "Hexite Shards",
        };

        private void PlayerShardState_OnUpdate(EventContext context, PlayerShardState oldRow, PlayerShardState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId) return;
            Setup(newRow);
        }
            
        private void Setup(PlayerShardState playerShardState) => SetShards(playerShardState?.Shards ?? 0);
    }

    [RishValueType]
    public struct HexiteExchangeProps
    {
        public HexiteExchange.Tab initialTab;
    }

    [RishValueType]
    public struct HexiteExchangeState
    {
        public uint shards;
        public int index;
        public HexiteExchange.ListingInfo? selected;
    }
}