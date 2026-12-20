using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        public partial class EvictOverlay : RishElement<EvictOverlayProps, EvictOverlayState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.RentState.OnUpdate += OnRentUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.RentState.OnUpdate -= OnRentUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupRentState(RentState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return VStack.Create(
                    className: new ClassName
                    {
                        "align-items-center",
                        "text-center"
                    },
                    gap: 3,
                    children: new Children
                    {
                        H4.Create(text: "Are you sure?"),
                        P.Create(text:$"Do you want to evict {{0}}|~{State.renterUsername}"),
                        H6.Create(text: "They will have 24 hours to vacate their items and buildings before they are cleared."),
                        HStack.Create(
                            gap: 2,
                            className:"w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className:"flex-fill",
                                    irreversible: true,
                                    type: SmallButton.Type.Primary,
                                    label: $"Evict",
                                    action: Confirm),
                                SmallButton.Create(
                                    className:"flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: "Cancel",
                                    action: CloseOverlay)
                            })
                    });
            }

            private void Confirm()
            {
                RequestManager.Shared.RentEvict(Props.entityId);
                CloseOverlay();
            }

            private void CloseOverlay() => Props.closeOverlayAction?.Invoke();

            private void OnRentUpdate(EventContext dbEvent, RentState oldValue, RentState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupRentState(newValue);
            }

            private void SetupRentState(RentState state)
            {
                if (state != null)
                {
                    var renterId = state.Active && state.WhiteList.Count > 0 ? state.WhiteList[0] : 0;
                    SetupRenterUsername(renterId);
                }
                else
                {
                    SetRenterUsername(string.Empty);
                }
            }

            private void SetupRenterUsername(ulong entityId) =>
                SetRenterUsername(ClaimState.Get(Props.claimEntityId)?.GetMemberEntry(entityId)?.UserName);
        }

        [RishValueType]
        public struct EvictOverlayProps
        {
            public ulong claimEntityId;
            public ulong entityId;

            [IgnoreComparison]
            public Action closeOverlayAction;
        }

        [RishValueType]
        public struct EvictOverlayState
        {
            public RishString renterUsername;
        }
    }
}