using System;
using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();

                ContributionsState.Load(Props.entityId);
            }

            void IPropsListener.PropsWillChange()
            {
                ContributionsState.Dispose();
            }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
                PopupEvents.RaiseModalEvent(ModalType.Empire, true);
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
                PopupEvents.RaiseModalEvent(ModalType.Empire, false);
            }

            protected override Element Render() => AutoTabNavigator.Create(
                screens: new Children
                {
                    SummaryScreen.Create(empireEntityId: Props.entityId, localPlayerRank: State.localPlayerRank, overlayChangedAction: SappyProps.OverlayChangedAction),
                    AuthoritiesScreen.Create(empireEntityId: Props.entityId, localPlayerRank: State.localPlayerRank, overlayChangedAction: SappyProps.OverlayChangedAction),
                    ContributionsScreen.Create(new ContributionsScreenProps { entityId = Props.entityId }),
                    NodesScreen.Create(empireEntityId: Props.entityId, onOverlay: SappyProps.OverlayChangedAction),
                    BlacklistScreen.Create(empireEntityId: Props.entityId, overlayChangedAction: SappyProps.OverlayChangedAction)
                });

            private void InitState()
            {
                var empirePlayerDataState = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
                if (empirePlayerDataState?.EmpireEntityId == Props.entityId)
                {
                    SetLocalPlayerRank(empirePlayerDataState.Rank);
                }
            }

            private void EmpirePlayerDataState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (oldValue.EntityId == Player.LocalEntityId || newValue.EmpireEntityId == Player.LocalEntityId)
                {
                    SetLocalPlayerRank(newValue.Rank);
                }
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong entityId;

            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct ContentState
        {
            public byte? localPlayerRank;
        }
    }
}