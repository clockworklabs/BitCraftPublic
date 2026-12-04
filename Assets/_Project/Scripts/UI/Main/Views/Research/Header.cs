using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Research
    {
        public partial class Header : RishElement<HeaderProps, ResearchState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate += ClaimTechState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= ClaimState_OnUpdate;
                SpacetimeService.conn.Db.ClaimTechState.OnUpdate -= ClaimTechState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(ClaimState.Get(Props.entityId));
                Setup(ClaimTechState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => HStack.Create(
                className: new ClassName
                {
                    "px-4",
                    "align-items-center"
                },
                gap: 5,
                children: new Children
                {
                    Image.Create(
                        className: new ClassName
                        {
                            "research-claim-node",
                            "tint-gold",
                            "text-gold",
                            "justify-content-center",
                            "align-items-center",
                        },
                        spriteAddress: "UI/research-claim-stroke-outer-rtl",
                        children: Icon.Create(size: 8, symbol: State.tier.GetIcon())),
                    VStack.Create(
                        className: "flex-grow-1",
                        gap: 4,
                        children: new Children
                        {
                            H5.Create(text: "Claim Research"),
                            H1.Create(className: "text-ellipsis", text: State.name, skipI18N: true),
#if !BITCRAFT_PRODUCTION
                            CheatModes.IsGameMaster ? HStack.Create(gap: 3, children: new Children {
                                SmallButton.Create(irreversible: true, action: () => SpacetimeService.conn.Reducers.CheatClaimTotemResearchAll(Props.claimEntityId), label: "Cheat Research All")
                            }) : Element.Null
#endif
                        }),
                    AvailableSupplies.Create(value: Props.availableSupplies)
                });

            private void ClaimState_OnUpdate(EventContext context, ClaimState oldRow, ClaimState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
                Setup(ClaimTechState.Get(Props.entityId));
            }
            private void ClaimTechState_OnUpdate(EventContext dbEvent, ClaimTechState oldValue, ClaimTechState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(ClaimState state) => SetName(state?.CensoredName);

            private void Setup(ClaimTechState state) => SetTier(Mathf.Max(1, state?.DisplayTier ?? 1));
        }

        [RishValueType]
        public struct HeaderProps
        {
            public ulong entityId;
            public int availableSupplies;
            public ulong claimEntityId;
        }

        [RishValueType]
        public struct ResearchState
        {
            public RishString name;
            public Tier tier;
        }
    }
}