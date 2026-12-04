using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ProfessionEmblem : RishElement<ProfessionEmblemProps, ProfessionEmblemState>, IPropsListener<ProfessionEmblemProps>
    {
        public enum Size { Small, Medium, Large }

        void IPropsListener<ProfessionEmblemProps>.PropsDidChange(ProfessionEmblemProps? prev)
        {
            if (prev.HasValue && prev.Value.id == Props.id) return;

            Setup(SkillDesc.Get(Props.id));
        }
        void IPropsListener<ProfessionEmblemProps>.PropsWillChange() { }

        protected override Element Render() => Image.Create(
            className: new ClassName
            {
                Props.size switch
                {
                    Size.Small => "profession-emblem-sm",
                    Size.Medium => "profession-emblem-md",
                    Size.Large => "profession-emblem-lg",
                },
                $"tint-{State.color}"
            },
            spriteAddress: "UI/emblem-profession-background",
            children: Image.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "tint-wine--30"
                },
                spriteAddress: "UI/emblem-profession-pattern",
                children: Image.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "align-items-center"
                    },
                    spriteAddress: "UI/emblem-profession-gold",
                    children: Icon.Create(
                        className: "text-paper",
                        symbol: State.icon,
                        size: Props.size switch
                        {
                            Size.Small => 1,
                            Size.Medium => 3,
                            Size.Large => 5,
                        }))));

        private void Setup(SkillDesc desc)
        {
            SetIcon(desc?.IconAssetName);
            SetColor(desc?.ColorName);
        }
    }

    [RishValueType]
    public struct ProfessionEmblemProps
    {
        public int id;
        public ProfessionEmblem.Size size;
    }

    [RishValueType]
    public struct ProfessionEmblemState
    {
        public RishString icon;
        public RishString color;
    }
}