using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        public partial class PurchaseSupplies : RishElement<PurchaseSuppliesProps, PurchaseSuppliesState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                if (ClaimState.TryGet(Props.claimEntityId, out var claim))
                {
                    var local = claim.LocalState;
                    SetSuppliesThreshold((int)local.SuppliesPurchaseThreshold);
                    SetSuppliesPrice(local.SuppliesPurchasePrice);
                    SetMaxSupplies(claim.MaxSupplies);
                    SetBuildingEntityId(claim.OwnerBuildingEntityId);
                    var protectionThresholdState = SpacetimeService.conn.Db.ClaimLocalSupplySecurityThresholdState.EntityId.Find(Props.claimEntityId);
                    SetProtectionThreshold(protectionThresholdState?.SupplySecurityThresholdHours ?? ParametersDesc.Values.CoOwnerTakeOwnershipSupplyTime / 3600);
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                gap: 2,
                children: new Children
                {
                    HStack.Create(
                        key: 1,
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            H5.Create(text: "Buy Supplies When Below"),
                            NumericInput.Create(
                                className: "w-25",
                                value: State.suppliesThreshold,
                                step: 1,
                                range: new Vector2Int(0, State.maxSupplies),
                                onChange: SetSuppliesThresholdValue),
                        }),
                    HStack.Create(
                        key: 2,
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            H5.Create(text: "Coins Per Supply"),
                            NumericFloatInput.Create(
                                className: "w-25",
                                value: State.suppliesPrice,
                                range: new Vector2(0, float.MaxValue),
                                onChange: SetSuppliesPriceValue),
                        }),
                    HStack.Create(
                        key: 2,
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            H5.Create(text: "Supply Protection Threshold (hours)"),
                            NumericInput.Create(
                                className: "w-25",
                                value: State.protectionThreshold,
                                range: new Vector2Int(0, 2400),  // max 100 days should be plenty
                                onChange: SetProtectionThresholdValue),
                        }),
                });

            private void SetSuppliesThresholdValue(int amount)
            {
                SetSuppliesThreshold(amount);
                SpacetimeService.conn.Reducers.ClaimSetPurchaseSupplyThreshold(new ClaimSetPurchaseSupplyThresholdRequest
                {
                    BuildingEntityId = State.buildingEntityId,
                    Threshold = (uint)amount
                });
            }

            private void SetSuppliesPriceValue(float amount)
            {
                SetSuppliesPrice(amount);
                SpacetimeService.conn.Reducers.ClaimSetPurchaseSupplyPrice(new ClaimSetPurchaseSupplyPriceRequest
                {
                    BuildingEntityId = State.buildingEntityId,
                    PurchasePrice = amount
                });
            }

            private void SubmitProtectionThreshold(int amount)
            {
                SetProtectionThreshold(amount);
                SpacetimeService.conn.Reducers.ClaimSetProtectionThreshold(State.buildingEntityId, (uint)amount);
            }

            private void SetProtectionThresholdValue(int amount)
            {
                var safeTime = ParametersDesc.Values.CoOwnerTakeOwnershipSupplyTime / 3600;
                if (amount < safeTime)
                {
                    using (ManagedContext.New())
                    {
                        UIState.ShowTakeover(new SimpleTakeover
                        {
                            title = "Warning",
                            message = $"Setting the threshold below {{0}} will allow other members to take ownership of the settlement when spending supplies.|~{safeTime}",
                            submitText = "Ok",
                            showCancel = true,
                            critical = true,
                            submitAction = () => SubmitProtectionThreshold(amount),
                        });
                    }
                }
                else
                {
                    SubmitProtectionThreshold(amount);
                }
            }

            //private void OnClaimDescriptionUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            //{
            //    if (newValue.EntityId != Props.claimEntityId) return;
            //    SetSuppliesThreshold((int)newValue.SuppliesPurchaseThreshold);
            //    SetSuppliesPrice(newValue.SuppliesPurchasePrice);
            //}
        }

        [RishValueType]
        public struct PurchaseSuppliesProps
        {
            public ulong claimEntityId;
        }

        [RishValueType]
        public struct PurchaseSuppliesState
        {
            public int suppliesThreshold;
            public float suppliesPrice;
            public int protectionThreshold;
            public int maxSupplies;
            public ulong buildingEntityId;
        }
    }
}