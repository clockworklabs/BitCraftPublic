using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class CombatTooltip : RishElement<CombatTooltipProps, CombatTooltipState>, IMountingListener, IPropsListener<CombatTooltipProps>
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
        }

        void IPropsListener<CombatTooltipProps>.PropsDidChange(CombatTooltipProps? prev)
        {
            if (prev.HasValue && prev.Value.id == Props.id) return;

            SetupStaticData(CombatActionDesc.Get(Props.id));
            Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.ToolbeltInventoryIndex));
        }
        void IPropsListener<CombatTooltipProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var cooldown = State.weaponEquipped && Props.showFinalValues
                ? State.cooldown * State.weaponCooldown
                : State.cooldown;
            var globalCooldown = State.weaponEquipped && Props.showFinalValues
                ? State.globalCooldown * State.weaponCooldown
                : State.globalCooldown;
            var staminaRequirement = Mathf.CeilToInt(State.weaponEquipped && Props.showFinalValues
                ? State.staminaRequirement * State.weaponStaminaMultiplier
                : State.staminaRequirement);
            int minDamage;
            int maxDamage;
            if (State.weaponEquipped && Props.showFinalValues)
            {
                var bonusDamage = CombatActionDesc.GetBonusDamage(State.strengthMultiplier, State.weaponCooldown, State.isHunting); // TODO: It could be hunting once we add auto attack game action
                minDamage = State.weaponMinDamage + bonusDamage;
                maxDamage = State.weaponMaxDamage + bonusDamage;
            }
            else
            {
                minDamage = 0;
                maxDamage = 0;
            }

            return EntityTooltip.Create(
                anchor: Props.anchor,
                content: Props.content,
                tooltip: Props.id > 0
                    ? VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H4.Create(className: "text-center", text: State.name),
                            VStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    State.description.IsEmpty
                                        ? Element.Null
                                        : P.Create(
                                            className: "text-center",
                                            text: State.description,
                                            enableRichText: true,
                                            parseEscapeSequences: true),
                                    RTL.Create(size: RTL.Size.S400, details: RTLDetails.Complex()),
                                    EntityStats.Create(stats: new RishList<EntityStat>
                                    {
                                        cooldown > 0 ? EntityStat.Cooldown(cooldown) : default,
                                        globalCooldown > 0 ? EntityStat.GlobalCooldown(globalCooldown) : default,
                                        staminaRequirement > 0 ? EntityStat.StaminaRequirement(staminaRequirement) : default,
                                        Props.showFinalValues || Mathf.Approximately(State.strengthMultiplier, 0) ? default : EntityStat.WeaponStrengthMultiplier(State.strengthMultiplier),
                                        Mathf.Approximately(State.accuracyMultiplier, 0) ? default : EntityStat.WeaponAccuracyMultiplier(State.accuracyMultiplier),
                                        State.range > 0 ? EntityStat.Range(State.range) : default,
                                        minDamage > 0 || maxDamage > 0 ? EntityStat.Damage(minDamage, maxDamage) : default,
                                    }),
                                    State.selfBuffs.Count > 0
                                        ? VStack.Create(
                                            gap: 1,
                                            children: new Children
                                            {
                                                HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 1,
                                                    children: new Children
                                                    {
                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                        H6.Create(text: "Effects on Self"),
                                                        FlexibleRTL.Create(className: "flex-grow-1")
                                                    }),
                                                State.selfBuffs
                                            })
                                        : Element.Null,
                                    State.targetBuffs.Count > 0
                                        ? VStack.Create(
                                            gap: 1,
                                            children: new Children
                                            {
                                                HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 1,
                                                    children: new Children
                                                    {
                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                        H6.Create(text: "Effects on Target"),
                                                        FlexibleRTL.Create(className: "flex-grow-1")
                                                    }),
                                                State.targetBuffs
                                            })
                                        : Element.Null,
                                })
                        })
                    : Element.Null);
        }

        private void SetupStaticData(CombatActionDesc desc)
        {
            SetName(desc.Name);
            SetDescription(desc.Description);
            var weaponTypeRequirement = desc.WeaponTypeRequirements.FirstOrDefault();
            SetWeaponTypeRequirement(weaponTypeRequirement);
            SetIsHunting(WeaponTypeDesc.Get(weaponTypeRequirement)?.Hunting ?? false);
            SetCooldown(desc.Cooldown);
            SetGlobalCooldown(desc.GlobalCooldown);
            SetStaminaRequirement(desc.StaminaUse);
            SetStrengthMultiplier(desc.StrengthMultiplier);
            SetAccuracyMultiplier(desc.AccuracyMultiplier);
            SetRange(desc.IsRangedAttack && desc.Range > 0 ? desc.Range : 0);
            using (ManagedContext.New())
            {
                var selfBuffs = new Children();
                foreach (var buffEffect in desc.SelfBuffs)
                {
                    var duration = buffEffect.Duration ?? BuffDesc.Get(buffEffect.BuffId)?.Duration;
                    selfBuffs.Add(HStack.Create(
                        className: new ClassName { "justify-content-between", "align-items-center" },
                        children: new Children
                        {
                            BuffDebuffLabel.Create(buffEffect.BuffId),
                            duration.HasValue
                                ? P.Create(text: TimeFormat.Numeric(duration.Value))
                                : Icon.Create(size: 2, symbol: BasicIcons.Infinite)
                        }));
                }
                SetSelfBuffs(selfBuffs);
                var targetBuffs = new Children();
                foreach (var buffEffect in desc.TargetBuffs)
                {
                    var duration = buffEffect.Duration ?? BuffDesc.Get(buffEffect.BuffId)?.Duration;
                    targetBuffs.Add(HStack.Create(
                        className: new ClassName { "justify-content-between", "align-items-center" },
                        children: new Children
                        {
                            BuffDebuffLabel.Create(buffEffect.BuffId),
                            duration.HasValue
                                ? P.Create(text: TimeFormat.Numeric(duration.Value))
                                : Icon.Create(size: 2, symbol: BasicIcons.Infinite)
                        }));
                }
                SetTargetBuffs(targetBuffs);
            }
        }

        private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
        {
            if (newRow.OwnerEntityId != Player.LocalEntityId || newRow.InventoryIndex != Player.ToolbeltInventoryIndex) return;

            Setup(newRow);
        }

        private void Setup(InventoryState state)
        {
            var pocketContents = state?.GetPocketContents(State.isHunting ? InventoryState.HuntingToolPocketIndex : InventoryState.WeaponPocketIndex);
            bool weaponEquipped;
            int weaponMinDamage;
            int weaponMaxDamage;
            float weaponCooldown;
            float weaponStaminaMultiplier;
            if (pocketContents != null && pocketContents.ItemType == ItemType.Item)
            {
                if (WeaponDesc.TryGet(pocketContents.ItemId, out var weaponDesc) &&
                    weaponDesc.WeaponType == State.weaponTypeRequirement)
                {
                    weaponEquipped = true;
                    weaponMinDamage = weaponDesc.MinDamage;
                    weaponMaxDamage = weaponDesc.MaxDamage;
                    weaponCooldown = weaponDesc.Cooldown;
                    weaponStaminaMultiplier = weaponDesc.StaminaUseMultiplier;
                }
                else
                {
                    weaponEquipped = false;
                    weaponMinDamage = 0;
                    weaponMaxDamage = 0;
                    weaponCooldown = 0;
                    weaponStaminaMultiplier = 0;
                }
            }
            else
            {
                weaponEquipped = false;
                weaponMinDamage = 0;
                weaponMaxDamage = 0;
                weaponCooldown = 0;
                weaponStaminaMultiplier = 0;
            }

            SetWeaponEquipped(weaponEquipped);
            SetWeaponMinDamage(weaponMinDamage);
            SetWeaponMaxDamage(weaponMaxDamage);
            SetWeaponCooldown(weaponCooldown);
            SetWeaponStaminaMultiplier(weaponStaminaMultiplier);
        }
    }

    [RishValueType]
    public struct CombatTooltipProps
    {
        public int id;
        public Element content;
        public TooltipAnchor? anchor;
        public bool showFinalValues;
    }

    [RishValueType]
    public struct CombatTooltipState
    {
        public RishString name;
        public RishString description;
        public int weaponTypeRequirement;
        public bool isHunting;
        public float cooldown;
        public float globalCooldown;
        public float staminaRequirement;
        public float strengthMultiplier;
        public float accuracyMultiplier;
        public uint range;
        public Children selfBuffs;
        public Children targetBuffs;
        public bool weaponEquipped;
        public int weaponMinDamage;
        public int weaponMaxDamage;
        public float weaponStaminaMultiplier;
        public float weaponCooldown;
    }
}