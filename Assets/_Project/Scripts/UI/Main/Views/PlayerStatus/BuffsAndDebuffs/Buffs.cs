using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    [RishValueType]
    public struct BuffsState
    {
        public Children buffs;
        public bool isNearbyFlame;
    }

    public partial class Buffs : RishElement<NoProps, BuffsState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += ActiveBuffState_OnUpdate;
            NearbyFlameFakeBuff.OnIsNearbyFlameChanged += NearbyFlameFakeBuff_OnIsNearbyFlameChanged;

            LoadBuffs();
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate -= ActiveBuffState_OnUpdate;
            NearbyFlameFakeBuff.OnIsNearbyFlameChanged -= NearbyFlameFakeBuff_OnIsNearbyFlameChanged;
        }

        protected override Element Render()
        {
            var buffs = new Children { State.buffs };

            // We do not add it to State.buffs because it's hard to remove this fake buff (created locally) from RishUI.Children.
            if (State.isNearbyFlame)
            {
                AddToBuff(ref buffs, NearbyFlameFakeBuff.NearbyFlameBuff, null);
            }

            return HStack.Create(
                className: new ClassName
                {
                    "buffs-and-debuffs",
                    "flex-wrap-reverse",
                },
                gap: 1,
                reversed: true,
                children: buffs);
        }

        private void NearbyFlameFakeBuff_OnIsNearbyFlameChanged(bool value)
        {
            SetIsNearbyFlame(value);
        }

        private void ActiveBuffState_OnUpdate(EventContext dbEvent, ActiveBuffState oldValue, ActiveBuffState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId || !PlayerState.TryGet(Player.LocalEntityId, out var playerState))
            {
                return;
            }

            using (ManagedContext.New())
            {
                SetBuffs(GetBuffs(newValue, playerState));
            }
        }

        private void LoadBuffs()
        {
            SetIsNearbyFlame(NearbyFlameFakeBuff.IsNearbyFlame);

            if (!ActiveBuffState.TryGet(Player.LocalEntityId, out var activeBuffState) || !PlayerState.TryGet(Player.LocalEntityId, out var playerState))
            {
                return;
            }

            using (ManagedContext.New())
            {
                SetBuffs(GetBuffs(activeBuffState, playerState));
            }
        }

        [RequiresManagedContext]
        private Children GetBuffs(ActiveBuffState activeBuffState, PlayerState playerState)
        {
            var buffs = new Children();

            foreach (var activeBuff in activeBuffState.ActiveBuffs)
            {
                AddToBuff(ref buffs, activeBuff, playerState);
            }

            return buffs;
        }

        [RequiresManagedContext]
        private void AddToBuff(ref Children buffs, ActiveBuff activeBuff, PlayerState playerState)
        {
            var remainingTime = ActiveBuffState.BuffRemainingTime(activeBuff);

            if (remainingTime == 0f)
            {
                return;
            }

            var buffDesc = BuffDesc.Get(activeBuff.BuffId);

            if (!buffDesc.Beneficial)
            {
                return;
            }

            buffs.Add(Buff.Create(
                key: (ulong)(buffs.Count + 1),
                context: UIContext.HUD,
                name: buffDesc.Description,
                description: BuffDesc.GetDescription(playerState, buffDesc),
                iconName: buffDesc.IconAssetName,
                startTime: activeBuff.BuffStartTimestamp.Value,
                duration: activeBuff.BuffDuration,
                expiredAction: LoadBuffs));
        }
    }
}