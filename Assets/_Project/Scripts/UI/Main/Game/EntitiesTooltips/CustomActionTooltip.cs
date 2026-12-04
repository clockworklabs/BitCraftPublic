using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class CustomActionTooltip : RishElement<CustomActionTooltipProps, CustomActionTooltipState>, IPropsListener<CustomActionTooltipProps>
    {
        void IPropsListener<CustomActionTooltipProps>.PropsDidChange(CustomActionTooltipProps? prev)
        {
            if (prev.HasValue && prev.Value.id == Props.id) return;

            SetupStaticData(SpacetimeService.conn.Db.AbilityCustomDesc.Id.Find(Props.id));
        }
        void IPropsListener<CustomActionTooltipProps>.PropsWillChange() { }

        protected override Element Render()
        {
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
                                        State.cooldown > 0 ? EntityStat.Cooldown(State.cooldown) : default,
                                        State.globalCooldown > 0 ? EntityStat.GlobalCooldown(State.globalCooldown) : default,
                                        State.staminaRequirement > 0 ? EntityStat.StaminaRequirement(Mathf.CeilToInt(State.staminaRequirement)) : default,
                                        State.healthRequirement > 0 ? EntityStat.HealthRequirement(Mathf.CeilToInt(State.healthRequirement)) : default,
                                    }),
                                    State.buffIds.Count > 0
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
                                                EntityBuffsAndDebuffs.Create(State.buffIds),
                                            })
                                        : Element.Null,
                                })
                        })
                    : Element.Null);
        }

        private void SetupStaticData(AbilityCustomDesc desc)
        {
            SetName(desc.AbilityName);
            SetDescription(desc.Description);
            SetCooldown(desc.Cooldown);
            SetGlobalCooldown(desc.GlobalCooldown);
            SetStaminaRequirement(desc.StaminaCost);
            SetHealthRequirement(desc.HealthCost);
            using (ManagedContext.New())
            {
                SetBuffIds(desc.Buffs.Select(x => x.BuffId).ToArray());
            }
        }
    }

    [RishValueType]
    public struct CustomActionTooltipProps
    {
        public int id;
        public Element content;
        public TooltipAnchor? anchor;
    }

    [RishValueType]
    public struct CustomActionTooltipState
    {
        public RishString name;
        public RishString description;
        public float cooldown;
        public float globalCooldown;
        public float staminaRequirement;
        public float healthRequirement;
        public RishList<int> buffIds;
    }
}
