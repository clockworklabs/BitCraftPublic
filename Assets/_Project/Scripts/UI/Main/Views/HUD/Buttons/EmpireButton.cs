using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class EmpireButton : RishElement<NoProps, EmpireButtonState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
            }

            protected override Element Render() => State.isVisible
                ? ModalHUDButton.Create(modal: ModalType.Empire)
                : Element.Null;

            private void EmpirePlayerDataState_OnInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EntityId == Player.LocalEntityId)
                {
                    SetIsVisible(true);
                }
            }

            private void EmpirePlayerDataState_OnDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EntityId == Player.LocalEntityId)
                {
                    SetIsVisible(false);
                }
            }
        }

        [RishValueType]
        public struct EmpireButtonState
        {
            public bool isVisible;

            [Default]
            private static EmpireButtonState Default => new() { isVisible = Global.EmpirePlayerDataState.TryGet(Player.LocalEntityId, out _) };
        }
    }
}