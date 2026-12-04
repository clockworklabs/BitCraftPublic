using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilityCustomInfo : RishElement<AbilityCustomInfoProps, AbilityCustomInfoState>, IPropsListener<AbilityCustomInfoProps>
    {
        void IPropsListener<AbilityCustomInfoProps>.PropsDidChange(AbilityCustomInfoProps? prev)
        {
            if (prev.HasValue && prev.Value.id == Props.id) return;

            Setup(AbilityCustomDesc.Get(Props.id));
        }
        void IPropsListener<AbilityCustomInfoProps>.PropsWillChange() { }

        protected override Element Render()
        {
            if (!AbilityCustomDesc.TryGet(Props.id, out var desc))
            {
                return Element.Null;
            }

            return EntityInfo.Create(
                showHeader: Props.showHeader,
                frame: Element.Null,
                title: desc.AbilityName,
                compendiumButton: Props.hideButtons || !Props.showHeader
                    ? Element.Null
                    : SmallButton.Create(
                        action: Sappy.OpenInCompendium,
                        icon: BasicIcons.Branch),
                hyperlinkButton: Props.hideButtons || !Props.showHeader
                    ? Element.Null
                    : SmallButton.Create(
                        action: Sappy.CopyHyperlink,
                        icon: BasicIcons.Link),
                hideOpenInCompendium: Props.hideOpenInCompendium,
                showActions: Props.showActions,
                primaryAction: Props.primaryAction,
                children: new Children
                {
                    string.IsNullOrEmpty(desc.Description)
                        ? Element.Null
                        : EntityDescription.Create(description: desc.Description),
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
                });
        }

        private void Setup(AbilityCustomDesc desc)
        {
            if (desc == null)
            {
                ResetState();
                return;
            }

            SetCooldown(desc.Cooldown);
            SetGlobalCooldown(desc.GlobalCooldown);
            SetStaminaRequirement(desc.StaminaCost);
            SetHealthRequirement(desc.HealthCost);
            using (ManagedContext.New())
            {
                SetBuffIds(desc.Buffs.Select(x => x.BuffId).ToArray());
            }
        }

        [SapTarget]
        private void OpenInCompendium() { }

        [SapTarget]
        private void CopyHyperlink() => Hyperlinks.CopyAbilityCustomHyperlink(Props.id);
    }

    [RishValueType]
    public struct AbilityCustomInfoProps
    {
        public int id;
        public bool showHeader;
        public bool showActions;
        public bool hideButtons;
        public RishString primaryAction;
        public bool hideOpenInCompendium;
    }

    [RishValueType]
    public struct AbilityCustomInfoState
    {
        public float cooldown;
        public float globalCooldown;
        public float staminaRequirement;
        public float healthRequirement;
        public RishList<int> buffIds;
    }
}
