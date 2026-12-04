using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireEmblem : RishElement<EmpireEmblemProps, EmpireEmblemState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.global.Db.EmpireEmblemState.OnUpdate += OnEmblemUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.global.Db.EmpireEmblemState.OnUpdate -= OnEmblemUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            Setup(Global.EmpireEmblemState.Get(Props.empireEntityId));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => AbstractEmpireEmblem.Create(
            containerName: Props.containerAttributes.name,
            containerClassName: Props.containerAttributes.className,
            containerStyle: Props.containerAttributes.style,
            emblemName: Props.emblemAttributes.name,
            emblemClassName: Props.emblemAttributes.className,
            emblemStyle: Props.emblemAttributes.style,
            solidBackground: Props.solidBackground,
            containerSpriteAddress: Props.containerSpriteAddress,
            iconId: State.iconId,
            shapeId: State.shapeId,
            primaryColorId: State.primaryColorId,
            secondaryColorId: State.secondaryColorId);

        private void OnEmblemUpdate(Global.EventContext ctx, Global.EmpireEmblemState oldValue, Global.EmpireEmblemState newValue)
        {
            if (newValue.EntityId != Props.empireEntityId) return;

            Setup(newValue);
        }

        private void Setup(Global.EmpireEmblemState state)
        {
            SetIconId(state.IconId);
            SetShapeId(state.ShapeId);
            SetPrimaryColorId(state.Color1Id);
            SetSecondaryColorId(state.Color2Id);
        }
    }

    [RishValueType]
    public struct EmpireEmblemProps
    {
        public ulong empireEntityId;

        [Expand]
        public VisualAttributes containerAttributes;
        [Expand]
        public VisualAttributes emblemAttributes;

        public bool solidBackground;
        public RishString containerSpriteAddress;
    }

    [RishValueType]
    public struct EmpireEmblemState
    {
        public int iconId;
        public int shapeId;
        public int primaryColorId;
        public int secondaryColorId;
    }
}