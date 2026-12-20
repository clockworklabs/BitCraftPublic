using System;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class Shards : RishElement<ShardsProps, ShardsState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate += EmpireState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate -= EmpireState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Div.Create(
                className: "mt-3",
                children: new Children
                {
                    ComplexContainer.Create(
                        className: "p-4",
                        content: VStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                H1.Create(
                                    className: "mt-3",
                                    text: State.totalShards.ToString("N0")),
                                H5.Create(text: $"{{0}}'s Shards|~{I18N.DontLocalize(State.empireName)}"),
                                Props.localPlayerRank.HasValue
                                    ? SmallButton.Create(
                                        label: "Donate Shards",
                                        type: Global.EmpireRankState.IsEmperorRank(Props.localPlayerRank.Value) ? SmallButton.Type.Secondary : SmallButton.Type.Primary,
                                        action: OnDonateButtonClicked)
                                    : Element.Null
                            }),
                        borderDetails: RTLDetails.Complex()),
                    Image.Create(
                        className: new ClassName
                        {
                            "empire-shard-lg",
                            "position-absolute",
                            "top-0",
                            "left-50",
                            "translate-middle"
                        },
                        spriteAddress: "UI/hexite-shard")
                });

            private void InitState()
            {
                var empireState = SpacetimeService.global.Db.EmpireState.EntityId.Find(Props.empireEntityId);
                if (empireState == null)
                {
                    return;
                }

                SetEmpireName(empireState.CensoredName);
                SetTotalShards((int)empireState.ShardTreasury);
            }

            private void EmpireState_OnUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId == Props.empireEntityId)
                {
                    SetEmpireName(newValue.CensoredName);
                    SetTotalShards((int)newValue.ShardTreasury);
                }
            }

            private void OnDonateButtonClicked()
            {
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = DonateShardsOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                    });
                }
            }
        }

        [RishValueType]
        public struct ShardsProps
        {
            public ulong empireEntityId;
            public byte? localPlayerRank;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct ShardsState
        {
            public RishString empireName;
            public int totalShards;
        }
    }
}