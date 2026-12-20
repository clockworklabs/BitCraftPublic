using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;
using EmpireOwnerType = BitCraft.Global.EmpireOwnerType;

namespace BitCraft.UI.Randy
{
    public partial class EmpireCallToAction : RishElement<CallToActionProps, CallToActionState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerDataStateUpdate;
            SpacetimeService.global.Db.EmpireRankState.OnUpdate += OnEmpireRankUpdate;

            SetPlayerRank(Global.EmpirePlayerDataState.Get(Player.LocalEntityId)?.Rank ?? 0);
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataStateUpdate;
            SpacetimeService.global.Db.EmpireRankState.OnUpdate -= OnEmpireRankUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetSiegable(Global.EmpireNodeState.TryGet(Props.entityId, out _));
            SetupCanMarkForSiege(Global.EmpireRankState.Get(Props.playerEmpireEntityId, State.playerRank));
            SetIsNpcEmpire(Global.EmpireState.Get(Props.empireEntityId)?.OwnerType == EmpireOwnerType.Npc);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var isMember = Props.empireEntityId == Props.playerEmpireEntityId;
            if (isMember)
            {
                return Element.Null;
            }

            var isUnaligned = Props.playerEmpireEntityId <= 0;
            var inSiege = Props.playerSiegeEntityId > 0;

            if (!isUnaligned && !State.siegable)
            {
                return Element.Null;
            }

            return Div.Create(
                children: new Children
                {
                    SimpleContainer.Create(
                        key: isUnaligned
                            ? (ulong) 0
                            : inSiege
                                ? (ulong) 1
                                : (ulong) 2,
                        content: VStack.Create(
                        className: new ClassName
                        {
                            "p-4",
                            "text-center"
                        },
                        gap: 3,
                        children: new Children
                        {
                            inSiege ? H6.Create(text: Props.empireName, skipI18N: true) : Element.Null,
                            H4.Create(text: isUnaligned ? "Align" : inSiege ? "Marked For Siege" : "Mark For Siege"),
                            inSiege ? FlexibleRTL.Create() : Element.Null,
                            P.Create(
                                text: isUnaligned
                                    ? $"Join {{0}} to become a Citizen. You can then deliver <style=highlight>Hexite Capsules</style> to watchtowers to maintain the empire’s influence.|~{I18N.DontLocalize(Props.empireName)}"
                                    : inSiege
                                        ? "Your empire marked this Watchtower for siege. You can deliver <style=highlight>Hexite Capsules</style> here to begin a siege. <b>This will alert the empire that owns this Watchtower.</b>"
                                        : "By marking this Watchtower, members of your empire can deliver a <style=highlight>Hexite Capsule</style> here and begin a siege. The opposing empire will not be alerted if you mark this watchtower, however they will be alerted once the siege begins.",
                                enableRichText: true),
                            Props.allowAlignment || !isUnaligned
                                ? LargeButton.Create(
                                    action: isUnaligned
                                        ? Align
                                        : inSiege
                                            ? StartSiege
                                            : Mark,
                                    icon: isUnaligned
                                        ? null
                                        : BasicIcons.Weapon,
                                    label: isUnaligned
                                        ? "Join Empire"
                                        : inSiege
                                            ? "Begin Siege"
                                            : "Mark For Siege",
                                    disabled: !isUnaligned && !inSiege && !State.canMarkForSiege)
                                : Element.Null,
                            inSiege ? SmallButton.Create(action: RemoveMark, label: "Remove Mark", type: SmallButton.Type.Secondary, disabled: !State.canMarkForSiege) : Element.Null
                        })),
                    inSiege
                        ? Square.Create(
                            className: new ClassName
                            {
                                "siege-cta-badge",
                                "position-absolute",
                                "left-50",
                                "translate-middle",
                                "text-white",
                                "tint-red",
                                "justify-content-center",
                                "align-items-center"
                            },
                            radius: 2,
                            children: Icon.Create(size: 3, symbol: BasicIcons.CrossSwords))
                        : Element.Null
                });
        }

        private void Mark()
        {
            var ability = new AbilityWatchtowerMarkForSiege(Props.entityId);
            if (!ability.TryExecute(out var error))
            {
                UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
            }
        }

        private void Align() => RequestManager.Shared.EmpirePlayerJoin(Props.empireEntityId);
        private void RemoveMark() => Mark();

        private void StartSiege()
        {
            var ability = new AbilityWatchtowerStartSiege(Props.entityId);
            if (!ability.TryExecute(out var error))
            {
                UIState.ShowBannerNotification(error, NotificationSeverity.ActionDenied);
            }
        }

        private void OnEmpirePlayerDataStateUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetPlayerRank(newValue.Rank);
            if (oldValue.Rank != newValue.Rank)
            {
                SetupCanMarkForSiege(Global.EmpireRankState.Get(Props.playerEmpireEntityId, newValue.Rank));
            }
        }

        private void OnEmpireRankUpdate(Global.EventContext dbEvent, Global.EmpireRankState oldValue, Global.EmpireRankState newValue)
        {
            if (newValue.EntityId != Props.playerEmpireEntityId || newValue.Rank != State.playerRank)
            {
                return;
            }

            SetupCanMarkForSiege(newValue);
        }

        private void SetupCanMarkForSiege(Global.EmpireRankState state) => SetCanMarkForSiege(state?.HasPermission(Global.EmpirePermission.FlagWatchtowerToSiege) ?? false);
    }

    [RishValueType]
    public struct CallToActionProps
    {
        public ulong entityId;
        public ulong empireEntityId;
        public RishString empireName;
        public ulong playerEmpireEntityId;
        public ulong playerSiegeEntityId;
        public bool allowAlignment;
    }

    [RishValueType]
    public struct CallToActionState
    {
        public bool siegable;
        public byte playerRank;
        public bool canMarkForSiege;
        public bool isNpcEmpire;
    }
}