using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using Steamworks;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class HexiteShards : RishElement<HexiteShardsProps, HexiteShardsState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                using (ManagedContext.New())
                {
                    var listings = new RishList<ListingInfo>();
                    string eventName = null;
                    foreach (var entry in SpacetimeService.conn.Db.HexiteExchangeEntryDesc.Iter().OrderBy(x => x.Price))
                    {
                        if (eventName == null && !string.IsNullOrWhiteSpace(entry.EventName))
                        {
                            eventName = entry.EventName;
                        }
                        listings.Add(entry);
                    }

                    SetListings(listings);
                    if (eventName != null)
                    {
                        SetEventBanner(EventBanner.Create(name: "Bonus Shards", description: "Get <b>bonus shards</b> with all purchases.", badge: eventName));
                    }
                }
                
                SteamUser.OnMicroTxnAuthorizationResponse += SteamUser_OnMicroTxnAuthorizationResponse;
            }
            void IMountingListener.ElementWillUnmount() {
                SteamUser.OnMicroTxnAuthorizationResponse -= SteamUser_OnMicroTxnAuthorizationResponse;
            }

            protected override Element Render()
            {
                var listings = new RishList<ColData>();
                foreach (var info in State.listings)
                {
                    listings.Add(ListingTile.Create(
                        key: (ulong)info.id,
                        className: "absolute-fill",
#if !BITCRAFT_PRODUCTION
                        // isDisabled: true,
#endif
                        // selected: State.selectedId.HasValue && State.selectedId.Value == info.id,
                        info: info,
                        rarity: listings.Count + 1,
                        action: Sappy.OnItemSelected));
                }
                
                return Screen.Create(
                    tab: Tab.HexiteShards,
                    shards: Props.shards,
                    content: VStack.Create(
                        className: "flex-grow-1",
                        gap: 5,
                        children: new Children
                        {
                            State.eventBanner,
                            Roots.Grid.Create(
                                className: "flex-grow-1",
                                xs: listings.Count,
                                xsGutter: Spacer.V3().GetSizeInPixels(),
                                cols: listings),
                        }));
            }
            
            [SapTarget]
            private async void OnItemSelected(ListingInfo info)
            {
                // Purchase approval happens in the Steam overlay
                if (!SteamManager.IsOverlayEnabled())
                {
                    ShowOverlay(ProcessingPaymentOverlay.Status.OverlayDisabled);
                    return;
                }

                SetSelectedId(info.id);
                ShowOverlay(ProcessingPaymentOverlay.Status.InProgress);

                try
                {
                    var response = await ApiServerManager.ItemPurchaseStart(UserPrefs.AuthToken, info.id, SteamManager.GetGameLanguageCode());
                    if (response.HasError)
                    {
                        UnityEngine.Debug.LogError($"Error when calling {nameof(ApiServerManager.ItemPurchaseStart)}: {response.ErrorMessage}");
                        ShowErrorOverlay();
                    }
                }
                catch (Exception exception)
                {
                    UnityEngine.Debug.LogException(exception);
                    ShowErrorOverlay();
                }
            }

            private void ShowOverlay(ProcessingPaymentOverlay.Status status)
            {
                var context = GetFirstAncestorOfType<OverlayContext>();
                if(context == null) return;

                HideOverlay(context);

                using (ManagedContext.New())
                {
                    SetOverlayKey(context.PushOverlay(new Overlay
                    {
                        content = ProcessingPaymentOverlay.Create(status: status, hideAction: Sappy.HideOverlay)
                    }));
                }
            }

            [SapTarget]
            private void HideOverlay() => HideOverlay(GetFirstAncestorOfType<OverlayContext>());
            private void HideOverlay(OverlayContext context)
            {
                context?.RemoveOverlay(State.overlayKey);
                SetOverlayKey(0);
            }

            private void ShowErrorOverlay()
            {
                SetSelectedId(null);
                ShowOverlay(ProcessingPaymentOverlay.Status.Error);
            }
            
            private async void SteamUser_OnMicroTxnAuthorizationResponse(AppId appId, ulong orderId, bool authorized)
            {
                try
                {
                    var response = await ApiServerManager.ItemPurchaseFinish(orderId, authorized);
                    if (response.HasError)
                    {
                        UnityEngine.Debug.LogError($"Error when calling {nameof(ApiServerManager.ItemPurchaseFinish)}: {response.ErrorMessage}");
                        ShowErrorOverlay();
                        return;
                    }

                    SetSelectedId(null);
                    ShowOverlay(authorized
                        ? ProcessingPaymentOverlay.Status.Completed
                        : ProcessingPaymentOverlay.Status.Cancelled);
                }
                catch (Exception exception)
                {
                    UnityEngine.Debug.LogException(exception);
                    ShowErrorOverlay();
                }
            }
        }

        [RishValueType]
        public struct HexiteShardsProps
        {
            public uint shards;
        }

        [RishValueType]
        public struct HexiteShardsState
        {
            public Element eventBanner;
            public RishList<ListingInfo> listings;
            public int? selectedId;

            [IgnoreComparison]
            public ulong overlayKey;
        }
    }
}