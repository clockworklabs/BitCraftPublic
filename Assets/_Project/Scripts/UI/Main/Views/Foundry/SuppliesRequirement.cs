using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class FoundryModal
    {
        public partial class SuppliesRequirement : RishElement<SuppliesRequirementProps, SuppliesRequirementState>, IMountingListener, IPropsListener
        {
            private const int SecondsInADay = 24 * 60 * 60;
            private static readonly float DecayTime = ParametersDesc.Values.BuildingDecayTickMillis * 0.001f;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += OnClaimDescriptionUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= OnClaimDescriptionUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupMaintenance(ClaimLocalState.Get(Props.claimEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var timeLeft = (Props.count - Props.required) / State.maintenance;

                return TileStat.Create(
                    iconSpriteAddress: "GeneratedIcons/Cargo/Supplies/SupplyPack",
                    largeIcon: true,
                    name: "Supplies",
                    count: Props.count,
                    required: Props.required,
                    body: Props.count >= Props.required
                        ? P.Create(
                            className: timeLeft < SecondsInADay
                                ? "text-red"
                                : new ClassName
                                {
                                    "themed",
                                    "text-azure--60"
                                },
                            text: $"{{0}} protected time remaining|~{TimeFormat.Short(timeLeft)}")
                        : Element.Null);
            }

            private void OnClaimDescriptionUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId)
                {
                    return;
                }

                SetupMaintenance(newValue);
            }

            private void SetupMaintenance(ClaimLocalState claimDescription) => SetMaintenance(claimDescription.Maintenance / DecayTime);
        }

        [RishValueType]
        public struct SuppliesRequirementProps
        {
            public ulong claimEntityId;

            public int count;
            public int required;
        }

        [RishValueType]
        public struct SuppliesRequirementState
        {
            public float maintenance;
        }
    }
}