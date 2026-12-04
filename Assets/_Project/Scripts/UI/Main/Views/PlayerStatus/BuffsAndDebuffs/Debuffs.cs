using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class Debuffs : RishElement<NoProps, DebuffsState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += ActiveBuffState_OnUpdate;

            LoadDebuffs();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate -= ActiveBuffState_OnUpdate;
        }

        protected override Element Render() => HStack.Create(
            className: new ClassName
            {
                "buffs-and-debuffs",
                "flex-wrap-reverse",
            },
            gap: 1,
            children: State.debuffs);

        private void ActiveBuffState_OnUpdate(EventContext dbEvent, ActiveBuffState oldValue, ActiveBuffState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId || !PlayerState.TryGet(Player.LocalEntityId, out var playerState))
            {
                return;
            }

            using (ManagedContext.New())
            {
                SetDebuffs(GetDebuffs(newValue, playerState));
            }
        }

        private void LoadDebuffs()
        {
            if (!ActiveBuffState.TryGet(Player.LocalEntityId, out var activeBuffState) || !PlayerState.TryGet(Player.LocalEntityId, out var playerState))
            {
                return;
            }

            using (ManagedContext.New())
            {
                SetDebuffs(GetDebuffs(activeBuffState, playerState));
            }
        }

        [RequiresManagedContext]
        private Children GetDebuffs(ActiveBuffState activeBuffState, PlayerState playerState)
        {
            var debuffs = new Children();

            foreach (var activeBuff in activeBuffState.ActiveBuffs)
            {
                var remainingTime = ActiveBuffState.BuffRemainingTime(activeBuff);

                if (remainingTime == 0f)
                {
                    continue;
                }

                var buffDesc = BuffDesc.Get(activeBuff.BuffId);

                if (buffDesc.Beneficial)
                {
                    continue;
                }

                debuffs.Add(Debuff.Create(
                    key: (ulong)(debuffs.Count + 1),
                    context: UIContext.HUD,
                    name: buffDesc.Description,
                    description: BuffDesc.GetDescription(playerState, buffDesc),
                    iconName: buffDesc.IconAssetName,
                    startTime: activeBuff.BuffStartTimestamp.Value,
                    duration: activeBuff.BuffDuration,
                    expiredAction: LoadDebuffs));
            }

            return debuffs;
        }
    }

    [RishValueType]
    public struct DebuffsState
    {
        public Children debuffs;
    }
}