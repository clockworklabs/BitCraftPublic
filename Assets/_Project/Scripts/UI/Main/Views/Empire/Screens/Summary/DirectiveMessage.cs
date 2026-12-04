using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class DirectiveMessage : RishElement<DirectiveMessageProps, DirectiveMessageState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireDirectiveState.OnUpdate += EmpireState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireDirectiveState.OnUpdate -= EmpireState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(Global.EmpireDirectiveState.Get(Props.empireEntityId));
            }
            void IPropsListener.PropsWillChange() { }


            protected override Element Render() => DirectiveMessageContent.Create(
                localPlayerRank: Props.localPlayerRank,
                message: State.message,
                messageTimestamp: State.messageTimestamp,
                saveAction: OnContentSaved);

            private void EmpireState_OnUpdate(Global.EventContext dbEvent, Global.EmpireDirectiveState oldValue, Global.EmpireDirectiveState newValue)
            {
                if (newValue.EntityId != Props.empireEntityId) return;

                Setup(newValue);
            }

            private void OnContentSaved(RishString message)
            {
                RequestManager.Shared.EmpireSetDirectiveMessage(Props.empireEntityId, message);
            }

            private void Setup(Global.EmpireDirectiveState state)
            {
                SetMessage(state?.CensoredDirectiveMessage);
                SetMessageTimestamp((ulong?)state?.DirectiveMessageTimestamp?.MicrosecondsSinceUnixEpoch);
            }
        }

        [RishValueType]
        public struct DirectiveMessageProps
        {
            public ulong empireEntityId;
            public byte? localPlayerRank;
        }

        [RishValueType]
        public struct DirectiveMessageState
        {
            public RishString message;
            public ulong? messageTimestamp;
        }
    }
}