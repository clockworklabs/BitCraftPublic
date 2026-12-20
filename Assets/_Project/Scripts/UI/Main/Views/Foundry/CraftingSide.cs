using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class FoundryModal
    {
        public partial class CraftingSide : RishElement<CraftingSideProps, CraftingSideState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate += OnEmpireStateUpdate;
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += OnClaimDescriptionUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate -= OnEmpireStateUpdate;
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= OnClaimDescriptionUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupShardsCount(Global.EmpireState.Get(Props.empireEntityId));
                SetupSuppliesCount(ClaimLocalState.Get(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var empireCurrencyCost = (int)ParametersDesc.Values.HexiteCapsuleCurrencyCost;
                var suppliesCost = ParametersDesc.Values.HexiteCapsuleSupplyCost;
                var timeCost = ParametersDesc.Values.HexiteCapsuleCraftTimeSeconds;

                var empireCurrencyRequired = State.multiplier * empireCurrencyCost;
                var suppliesRequired = State.multiplier * suppliesCost;
                var timeRequired = State.multiplier * timeCost;

                var maxCount = Mathf.Min(Mathf.FloorToInt(State.empireCurrency / (float)empireCurrencyCost), Mathf.FloorToInt(State.safeSuppliesCount / (float)suppliesCost));

                var range = new Vector2Int(1, maxCount);

                var disabled = maxCount <= 0;

                var multiplier = Mathf.Max(Mathf.Min(State.multiplier, maxCount), 1);

                return VStack.Create(
                    className: "flex-basis-50",
                    gap: 2,
                    children: new Children
                    {
                        H4.Create(
                            className: new ClassName
                            {
                                "text-middle-left",
                                "foundry-header"
                            },
                            text: "Crafting"),
                        ComplexContainer.Create(
                            className: "flex-grow-1",
                            borderDetails: 3,
                            content: VStack.Create(
                                className: "p-5",
                                gap: 2,
                                children: new Children
                                {
                                    EmpireCurrencyRequirement.Create(
                                        count: State.empireCurrency,
                                        required: empireCurrencyRequired),
                                    SuppliesRequirement.Create(
                                        claimEntityId: Props.claimEntityId,
                                        count: State.suppliesCount,
                                        required: suppliesRequired),
                                    HStack.Create(
                                        className: "align-items-center",
                                        gap: 2,
                                        children: new Children
                                        {
                                            BadgeLabel.Create(badge: BasicIcons.Timer, label: "Time to Craft"),
                                            FlexibleRTL.Create(className: "flex-grow-1"),
                                            H6.Create(text: TimeFormat.Short(timeRequired))
                                        }),
                                    VStack.Create(
                                        gap: 3,
                                        children: new Children
                                        {
                                            NumericInput.Create(
                                                value: multiplier,
                                                range: range,
                                                step: 1,
                                                disabled: disabled,
                                                showSlider: true,
                                                showMax: true,
                                                onChange: SappyState.SetMultiplier),
                                            LargeButton.Create(action: QueueCrafts, type: LargeButton.Type.Secondary, disabled: empireCurrencyRequired > State.empireCurrency || suppliesRequired > State.safeSuppliesCount, label: $"Craft X{{0}}|~{multiplier}")
                                        })
                                }))
                    });
            }

            private void QueueCrafts()
            {
                for (int i = 0, n = State.multiplier; i < n; i++)
                {
                    RequestManager.Shared.EmpireQueueCraft(Props.entityId);
                }
            }

            private void OnEmpireStateUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId != Props.empireEntityId)
                {
                    return;
                }

                SetupShardsCount(newValue);
            }

            private void OnClaimDescriptionUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId)
                {
                    return;
                }

                SetupSuppliesCount(newValue);
            }

            private void SetupShardsCount(Global.EmpireState empireState) => SetEmpireCurrency((int)(empireState?.EmpireCurrencyTreasury ?? 0));
            private void SetupSuppliesCount(ClaimLocalState claimDescription)
            {
                var supplies = claimDescription?.Supplies ?? 0;
                SetSuppliesCount(supplies);
                if (supplies > 0)
                {
                    var thresholdHours = SpacetimeService.conn.Db.ClaimLocalSupplySecurityThresholdState.EntityId.Find(Props.claimEntityId)?.SupplySecurityThresholdHours ?? (ParametersDesc.Values.CoOwnerTakeOwnershipSupplyTime / 3600);
                    var threshold = (int)(claimDescription.Maintenance * thresholdHours);
                    supplies -= threshold;
                }
                SetSafeSuppliesCount(Mathf.FloorToInt(supplies));
            }

            private void OnMultiplier(int value)
            {

            }
        }

        [RishValueType]
        public struct CraftingSideProps
        {
            public ulong entityId;
            public ulong empireEntityId;
            public ulong claimEntityId;
        }

        [RishValueType]
        public struct CraftingSideState
        {
            public int multiplier;
            public int empireCurrency;
            public int suppliesCount;
            public int safeSuppliesCount;

            [Default]
            private static CraftingSideState Default => new()
            {
                multiplier = 1
            };
        }
    }
}