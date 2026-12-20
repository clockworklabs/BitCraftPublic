using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD
    {
        public partial class StatTooltip : RishElement<StatTooltipProps, StatTooltipState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnCharacterStatsUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                switch (Props.maxStat)
                {
                    case CharacterStatType.MaxHealth:
                        SetTitle("Health");
                        SetDescription("When your health empties, you are knocked out.");
                        SetActiveRegenStat(CharacterStatType.ActiveHealthRegenRate);
                        SetRegenTick(ParametersDesc.Values.PlayerRegenTickMillis / 1000);
                        SetPassiveRegenStat(CharacterStatType.PassiveHealthRegenRate);
                        SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthUpdate;
                        Setup(HealthState.Get(Player.LocalEntityId));
                        break;
                    case CharacterStatType.MaxStamina:
                        SetTitle("Stamina");
                        SetDescription("Used for gather, crafting, or running.");
                        SetActiveRegenStat(CharacterStatType.ActiveStaminaRegenRate);
                        SetRegenTick(ParametersDesc.Values.PlayerRegenTickMillis / 1000);
                        SetPassiveRegenStat(CharacterStatType.PassiveStaminaRegenRate);
                        SpacetimeService.conn.Db.StaminaState.OnUpdate += OnStaminaUpdate;
                        Setup(StaminaState.Get(Player.LocalEntityId));
                        break;
                    case CharacterStatType.MaxSatiation:
                        SetTitle("Hunger");
                        SetDescription("When hunger is empty, you will starve and take health damage.");
                        SetPassiveRegenStat(CharacterStatType.SatiationRegenRate);
                        SetRegenTick(ParametersDesc.Values.StarvingTickMillis / 1000);
                        SetActiveRegenStat(null);
                        SpacetimeService.conn.Db.SatiationState.OnUpdate += OnSatiationUpdate;
                        Setup(SatiationState.Get(Player.LocalEntityId));
                        break;
                    case CharacterStatType.MaxTeleportationEnergy:
                        SetTitle("Teleportation Energy");
                        SetDescription("Used for teleportation at Waystones.");
                        SetPassiveRegenStat(CharacterStatType.TeleportationEnergyRegenRate);
                        SetRegenTick(ParametersDesc.Values.TeleportationEnergyRegenTickMillis / 1000);
                        SetActiveRegenStat(null);
                        SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate += OnTeleportationEnergyUpdate;
                        Setup(TeleportationEnergyState.Get(Player.LocalEntityId));
                        break;
                }

                Setup(CharacterStatsState.Get(Player.LocalEntityId));
            }
            void IPropsListener.PropsWillChange()
            {
                switch (Props.maxStat)
                {
                    case CharacterStatType.MaxHealth:
                        SpacetimeService.conn.Db.HealthState.OnUpdate -= OnHealthUpdate;
                        break;
                    case CharacterStatType.MaxStamina:
                        SpacetimeService.conn.Db.StaminaState.OnUpdate -= OnStaminaUpdate;
                        break;
                    case CharacterStatType.MaxSatiation:
                        SpacetimeService.conn.Db.SatiationState.OnUpdate -= OnSatiationUpdate;
                        break;
                    case CharacterStatType.MaxTeleportationEnergy:
                        SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate -= OnTeleportationEnergyUpdate;
                        break;
                }
            }

            protected override Element Render() => VStack.Create(
                className: "text-center",
                gap: 3,
                children: new Children
                {
                    VStack.Create(
                        key: 1,
                        gap: 2,
                        children: new Children
                        {
                            H5.Create(key: 1, text: State.title),
                            H5.Create(key: 2, text: $"{{0}} / {{1}}|~{State.value}|~{State.maxValue}")
                        }),
                    P.Create(text: State.description),
                    VStack.Create(
                        key: 2,
                        gap: 1,
                        children: new Children
                        {
                            State.activeRegenRate > 0
                                ? StatRegen.Create(title: State.activeRegenTitle, rate: State.activeRegenRate, tick: State.regenTick)
                                : Element.Null,
                            StatRegen.Create(title: State.passiveRegenTitle, rate: State.passiveRegenRate, tick: State.regenTick),
                            State is { activeRegenStat: not null, activeRegenRate: > 0 }
                                ? StatRegen.Create(title: State.totalRegenTitle, rate: State.totalRegenRate, tick: State.regenTick)
                                : Element.Null
                        })
                });

            private void Setup(CharacterStatsState state)
            {
                SetMaxValue(Mathf.CeilToInt(state?.GetStat(Props.maxStat) ?? 0));
                SetActiveRegenRate(State.activeRegenStat.HasValue ? (state?.GetStat(State.activeRegenStat.Value) ?? 0) : 0);
                SetPassiveRegenRate(state?.GetStat(State.passiveRegenStat) ?? 0);
            }

            private void OnCharacterStatsUpdate(EventContext ctx, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void OnHealthUpdate(EventContext ctx, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }
            private void Setup(HealthState state) => SetValue(Mathf.RoundToInt(state?.Health ?? 0));
            private void OnStaminaUpdate(EventContext ctx, StaminaState oldValue, StaminaState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }
            private void Setup(StaminaState state) => SetValue(Mathf.RoundToInt(state?.Stamina ?? 0));
            private void OnSatiationUpdate(EventContext ctx, SatiationState oldValue, SatiationState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }
            private void Setup(SatiationState state) => SetValue(Mathf.RoundToInt(state?.Satiation ?? 0));
            private void OnTeleportationEnergyUpdate(EventContext ctx, TeleportationEnergyState oldValue, TeleportationEnergyState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }
            private void Setup(TeleportationEnergyState state) => SetValue(Mathf.RoundToInt(state?.Energy ?? 0));
        }

        [RishValueType]
        public struct StatTooltipProps
        {
            public CharacterStatType maxStat;
            public Element content;
        }

        [RishValueType]
        public struct StatTooltipState
        {
            public RishString title;
            public RishString description;
            public int maxValue;

            public CharacterStatType? activeRegenStat;
            public RishString activeRegenTitle => activeRegenStat?.GetTitle();
            public float activeRegenRate;
            public CharacterStatType passiveRegenStat;
            public RishString passiveRegenTitle => passiveRegenStat.GetTitle();
            public float passiveRegenRate;
            public RishString totalRegenTitle => passiveRegenTitle.value.Replace("Passive", "Total");
            public float totalRegenRate => activeRegenRate + passiveRegenRate;
            public float regenTick;

            public int value;
        }
    }
}