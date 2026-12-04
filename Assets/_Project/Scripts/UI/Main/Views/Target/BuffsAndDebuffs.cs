using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class BuffsAndDebuffs : RishElement<BuffsAndDebuffsProps, BuffsAndDebuffsState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += OnActiveBuffsUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ActiveBuffState.OnUpdate -= OnActiveBuffsUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (Props.entityId <= 0 || State.children.Count <= 0) return Element.Null;

                return HStack.Create(className: "justify-content-center", gap: 1, children: State.children);
            }

            private void OnActiveBuffsUpdate(EventContext ctx, ActiveBuffState oldValue, ActiveBuffState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup() => Setup(ActiveBuffState.Get(Props.entityId));
            private void Setup(ActiveBuffState activeBuffState)
            {
                using (ManagedContext.New())
                {
                    var children = new Children();
                    if (activeBuffState != null && PlayerState.TryGet(Player.LocalEntityId, out var playerState))
                    {
                        foreach (var activeBuff in activeBuffState.ActiveBuffs)
                        {
                            var remainingTime = ActiveBuffState.BuffRemainingTime(activeBuff);

                            if (remainingTime == 0f) continue;

                            var buffDesc = BuffDesc.Get(activeBuff.BuffId);

                            if (buffDesc.Beneficial)
                            {
                                children.Add(Buff.Create(
                                    key: (ulong)(children.Count + 1),
                                    name: buffDesc.Description,
                                    description: BuffDesc.GetDescription(playerState, buffDesc),
                                    iconName: buffDesc.IconAssetName,
                                    startTime: activeBuff.BuffStartTimestamp.Value,
                                    duration: activeBuff.BuffDuration,
                                    expiredAction: Setup));
                            }
                            else
                            {
                                children.Add(Debuff.Create(
                                    key: (ulong)(children.Count + 1),
                                    name: buffDesc.Description,
                                    description: BuffDesc.GetDescription(playerState, buffDesc),
                                    iconName: buffDesc.IconAssetName,
                                    startTime: activeBuff.BuffStartTimestamp.Value,
                                    duration: activeBuff.BuffDuration,
                                    expiredAction: Setup));
                            }
                        }
                    }

                    SetChildren(children);
                }
            }
        }

        [RishValueType]
        public struct BuffsAndDebuffsProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct BuffsAndDebuffsState
        {
            public Children children; // TODO (NearbyFlameFakeBuff is for local player only, so we don't show the flame protection here yet)
        }
    }
}