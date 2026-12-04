using System;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TradeFinderModal
    {
        private class OrderState
        {
            private ClaimState Claim { get; set; }
            public ulong EntityId { get; private set; }

            public EntityData Data { get; private set; }

            private bool? _visible;
            public bool Visible
            {
                get => _visible ?? false;
                private set
                {
                    if (_visible == value) return;

                    _visible = value;

                    Claim?.OnChildVisibility();
                }
            }

            public void Create(ulong entityId, ClaimState claim)
            {
                EntityId = entityId;
                Claim = claim;

                Claim.OnDirty += ReFilter;

                InitialSetup();
            }

            public void Reset()
            {
                Claim.OnDirty -= ReFilter;

                SharedState.ResetOrder(EntityId);

                EntityId = 0;
                Claim = null;
                _visible = null;

                Data = default;
            }

            private void ReFilter() => SharedState.ReFilter(this);
            public bool Filter(ShopFilterData filter)
            {
                var locationSearchFilter = filter.locationSearch.ToLowerInvariant();
                var tierFilter = filter.tier;
                var typeFilter = filter.type;
                var tag = Data.isCargo ? CargoDesc.Get(Data.id)?.Tag : ItemDesc.Get(Data.id)?.Tag;
                var categoryPath = string.IsNullOrWhiteSpace(tag) ? "Other" : tag;

                var filtered =
                    Claim == null ||
                    (tierFilter > 0 &&
                     !Data.IsTier(tierFilter)) ||
                    (!typeFilter.IsAll &&
                     !Data.IsType(typeFilter)) ||
                    (!LocalizedSearch.Matches(Data.GetName(), filter.search) &&
                     !LocalizedSearch.Matches(categoryPath, filter.search)) ||
                    (!Claim.IsRegionalMarketplace && !string.IsNullOrWhiteSpace(locationSearchFilter) &&
                     Claim.LowerName != null &&
                     !Claim.LowerName.Contains(locationSearchFilter));

                var dirty = Visible == filtered;

                Visible = !filtered;

                return dirty;
            }

            private void InitialSetup()
            {
                var state = SharedState.GetBuyOrder(EntityId) ?? SharedState.GetSellOrder(EntityId);

                Data = new EntityData
                {
                    id = state.ItemId,
                    isCargo = (ItemType)state.ItemType == ItemType.Cargo
                };

                ReFilter();
            }
        }
    }
}
