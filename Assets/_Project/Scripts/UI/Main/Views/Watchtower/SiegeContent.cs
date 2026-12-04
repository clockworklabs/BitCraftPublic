using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using EmpireOwnerType = BitCraft.Global.EmpireOwnerType;

namespace BitCraft.UI.Randy
{
    public partial class WatchtowerModal
    {
        public enum SiegeSide { Defender, Attacker }

        public partial class SiegeContent : RishElement<SiegeContentProps, SiegeContentState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<int> BattleCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate += OnEmpireUpdate;
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate += OnEmpireNodeUpdate;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate += OnEmpireNodeSiegeUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate -= OnEmpireUpdate;
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= OnEmpireNodeUpdate;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate -= OnEmpireNodeSiegeUpdate;

                BattleCountdown.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                var attackerSiege = Global.EmpireNodeSiegeState.Get(Props.attackerSiegeEntityId);
                SetAttackerEmpireEntityId(attackerSiege?.EmpireEntityId ?? 0);
                SetAttackCharge(attackerSiege?.Energy ?? 0);

                SetAttackerEmpireName(Global.EmpireState.Get(State.attackerEmpireEntityId)?.CensoredName);

                var defenderSiege = Global.EmpireNodeSiegeState.Get(Props.defenderSiegeEntityId);
                SetSiegeStartTimestamp(defenderSiege?.StartTimestamp != null ? (ulong)defenderSiege?.StartTimestamp.Value.MicrosecondsSinceUnixEpoch : 0);
                SetTowerHealth(Global.EmpireNodeState.Get(Props.entityId)?.Energy ?? 0);
                SetShieldCharge(defenderSiege?.Energy ?? 0);

                var secondsSinceStart = (ServerTime.CurrentTime - (long)(State.siegeStartTimestamp / 1000)) / 1000;
                SetSiegeTotalSeconds(secondsSinceStart);

                SetupDefenderSecondsLeft();
                SetupAttackerSecondsLeft();

                SetupBattle();
                SetIsNpcEmpire(Global.EmpireState.Get(Props.defenderEmpireEntityId)?.OwnerType == EmpireOwnerType.Npc);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var isUnaligned = Props.playerEmpireEntityId <= 0;

                var isAttacker = Props.attackerSiegeEntityId == Props.playerSiegeEntityId;
                var isDefender = Props.defenderSiegeEntityId == Props.playerSiegeEntityId;

                var attackerEnergy = State.attackCharge;
                var defenderEnergy = State.towerHealth + State.shieldCharge;

                return VStack.Create(
                    className: "p-4",
                    gap: 3,
                    children: new Children
                    {
                        Props.side == SiegeSide.Defender
                            ? Div.Create(className: "align-items-center", children: BadgeLabel.Create(badge: BasicIcons.Pause, label: "Energy drain paused during siege."))
                            : Element.Null,
                        BattleInfo.Create(
                            side: Props.side,
                            defenderEmpireName: Props.defenderEmpireName,
                            attackerEmpireName: State.attackerEmpireName,
                            shieldCharge: State.shieldCharge,
                            towerHealth: State.towerHealth,
                            attackCharge: State.attackCharge,
                            siegeTotalSeconds: State.siegeTotalSeconds,
                            nextBattleInSeconds: State.nextBattleInSeconds,
                            nextBattleEnergy: State.nextBattleEnergy,
                            attackerSecondsLeft: State.attackerSecondsLeft,
                            defenderSecondsLeft: State.defenderSecondsLeft),
                        Props.side == SiegeSide.Defender && !isUnaligned && !isAttacker
                            ? SiegeCallToAction.Create(
                                entityId: Props.entityId,
                                side: SiegeSide.Defender,
                                state: defenderEnergy <= State.nextBattleEnergy && attackerEnergy > State.nextBattleEnergy
                                    ? SiegeCallToAction.State.AboutToLose
                                    : attackerEnergy <= State.nextBattleEnergy
                                        ? SiegeCallToAction.State.AboutToWin
                                        : SiegeCallToAction.State.Clashing,
                                playerEmpireEntityId: Props.playerEmpireEntityId,
                                empireEntityId: Props.defenderEmpireEntityId,
                                empireName: Props.defenderEmpireName)
                            : Element.Null,
                        Props.side == SiegeSide.Attacker && !isUnaligned && !isDefender
                            ? SiegeCallToAction.Create(
                                entityId: Props.entityId,
                                side: SiegeSide.Attacker,
                                state: attackerEnergy <= State.nextBattleEnergy
                                    ? SiegeCallToAction.State.AboutToLose
                                    : defenderEnergy <= State.nextBattleEnergy
                                        ? SiegeCallToAction.State.AboutToWin
                                        : SiegeCallToAction.State.Clashing,
                                playerEmpireEntityId: Props.playerEmpireEntityId,
                                empireEntityId: State.attackerEmpireEntityId,
                                empireName: State.attackerEmpireName)
                            : Element.Null,
                        isUnaligned
                            ? EmpireCallToAction.Create(
                                entityId: Props.entityId,
                                empireEntityId: Props.defenderEmpireEntityId,
                                empireName: Props.defenderEmpireName,
                                playerEmpireEntityId: Props.playerEmpireEntityId,
                                playerSiegeEntityId: Props.playerSiegeEntityId,
                                allowAlignment: Props.side == SiegeSide.Defender)
                            : Element.Null,
                        !State.isNpcEmpire ? SmallButton.Create(action: ViewEmpire, label: "View Empire", type: SmallButton.Type.Secondary) : Element.Null,
#if !BITCRAFT_PRODUCTION
                        CheatModes.IsGameMaster ? SmallButton.Create(action: () => SpacetimeService.global.Reducers.CheatEmpireSiegeCancel(Props.attackerSiegeEntityId), label: "Cheat Cancel Siege") : Element.Null,
                        CheatModes.IsGameMaster ? HStack.Create(gap: 3, children: new Children {
                            SmallButton.Create(action: () => SpacetimeService.global.Reducers.CheatEmpireSiegeAddSupplies(Props.attackerSiegeEntityId, -100), label: "Cheat Att -100 Energy"),
                            SmallButton.Create(action: () => SpacetimeService.global.Reducers.CheatEmpireSiegeAddSupplies(Props.attackerSiegeEntityId, 100), label: "Cheat Att +100 Energy"),
                        }) : Element.Null,
                        CheatModes.IsGameMaster ? HStack.Create(gap: 3, children: new Children {
                            SmallButton.Create(action: () => SpacetimeService.global.Reducers.CheatEmpireSiegeAddSupplies(Props.defenderSiegeEntityId, -100), label: "Cheat Def -100 Energy"),
                            SmallButton.Create(action: () => SpacetimeService.global.Reducers.CheatEmpireSiegeAddSupplies(Props.defenderSiegeEntityId, 100), label: "Cheat Def +100 Energy"),
                        }) : Element.Null,
#endif
                    });
            }

            private void ViewEmpire()
            {
                switch (Props.side)
                {
                    case SiegeSide.Defender:
                        OnEmpireInspection?.Invoke(Props.entityId, Props.defenderEmpireEntityId);
                        break;
                    case SiegeSide.Attacker:
                        OnEmpireInspection?.Invoke(Props.entityId, State.attackerEmpireEntityId);
                        break;
                }
            }

            private void OnEmpireUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId != State.attackerEmpireEntityId)
                {
                    return;
                }

                SetAttackerEmpireName(newValue.CensoredName);
            }

            private void OnEmpireNodeUpdate(Global.EventContext dbEvent, Global.EmpireNodeState oldValue, Global.EmpireNodeState newValue)
            {
                if (newValue.EntityId != Props.entityId || newValue.EmpireEntityId != Props.defenderEmpireEntityId)
                {
                    return;
                }

                SetTowerHealth(newValue.Energy);
                SetupDefenderSecondsLeft();
            }

            private void OnEmpireNodeSiegeUpdate(Global.EventContext dbEvent, Global.EmpireNodeSiegeState oldValue, Global.EmpireNodeSiegeState newValue)
            {
                if (newValue.EntityId == Props.attackerSiegeEntityId)
                {
                    SetAttackCharge(newValue.Energy);
                    SetupAttackerSecondsLeft();
                }
                else if (newValue.EntityId == Props.defenderSiegeEntityId)
                {
                    SetShieldCharge(newValue.Energy);
                    SetupDefenderSecondsLeft();
                }
            }

            private void SetupBattleCountdown(int seconds)
            {
                BattleCountdown.Stop();

                SetNextBattleInSeconds(seconds);

                BattleCountdown = DoMotion.Tween(GetNextBattleInSeconds, Tick, 0, seconds, Ease.Linear).OnComplete(SetupBattle);
            }

            private int GetNextBattleInSeconds() => State.nextBattleInSeconds;

            private void Tick(int value)
            {
                var delta = State.nextBattleInSeconds - value;
                if (delta <= 0)
                {
                    return;
                }

                SetNextBattleInSeconds(value);

                SetSiegeTotalSeconds(State.siegeTotalSeconds + delta);

                SetDefenderSecondsLeft(State.defenderSecondsLeft - delta);
                SetAttackerSecondsLeft(State.attackerSecondsLeft - delta);
            }

            private void SetupDefenderSecondsLeft()
            {
                var durationMillis = Global.EmpireNodeSiegeState.GetEnergyDuration(State.shieldCharge + State.towerHealth, State.siegeStartTimestamp);
                var seconds = (int)((durationMillis + 999) / 1000);
                SetDefenderSecondsLeft(seconds);
            }
            private void SetupAttackerSecondsLeft()
            {
                var durationMillis = Global.EmpireNodeSiegeState.GetEnergyDuration(State.attackCharge, State.siegeStartTimestamp);
                var seconds = (int)((durationMillis + 999) / 1000);
                SetAttackerSecondsLeft(seconds);
            }

            private void SetupBattle()
            {
                var now = ServerTime.CurrentTime;
                var nextBattleTimestamp = Global.EmpireNodeSiegeState.GetNextChargeTimestampMillis(State.siegeStartTimestamp, now);

                SetNextBattleEnergy(Global.EmpireNodeSiegeState.GetBattleCost(Global.EmpireNodeSiegeState.GetBattlesCountAt(State.siegeStartTimestamp, nextBattleTimestamp)));

                SetupBattleCountdown((int)((nextBattleTimestamp - now + 999) / 1000));
            }
        }

        [RishValueType]
        public struct SiegeContentProps
        {
            public ulong entityId;
            public SiegeSide side;

            public ulong defenderEmpireEntityId;
            public RishString defenderEmpireName;

            public ulong playerEmpireEntityId;
            public ulong playerSiegeEntityId;

            public ulong defenderSiegeEntityId;
            public ulong attackerSiegeEntityId;
        }

        [RishValueType]
        public struct SiegeContentState
        {
            public ulong siegeStartTimestamp;

            public ulong attackerEmpireEntityId;
            public RishString attackerEmpireName;

            public int shieldCharge;
            public int towerHealth;
            public int attackCharge;

            public long siegeTotalSeconds;

            public int nextBattleInSeconds;
            public int nextBattleEnergy;

            public long attackerSecondsLeft;
            public long defenderSecondsLeft;
            public bool isNpcEmpire;
        }
    }
}