using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ContainersTab => new Tab { title = "Containers", modalContent = ContainersPlayground.Create(), hudContent = ContainersPlayground.Create(context: UIContext.HUD) };

        public partial class ContainersPlayground : RishElement<ContainersPlaygroundProps>
        {
            protected override Element Render() => VStack.Create(gap: 4, children: new Children
            {
                SimpleContainer.Create(
                    className: "p-2",
                    context: Props.context,
                    content: P.Create(text: LoremIpsum)),
                SimpleContainer.Create(
                    className: "p-2",
                    context: Props.context,
                    color: SimpleContainer.Color.Green,
                    content: P.Create(text: LoremIpsum)),
                SimpleContainer.Create(
                    className: "p-2",
                    context: Props.context,
                    color: SimpleContainer.Color.Blue,
                    content: P.Create(text: LoremIpsum)),
                SimpleContainer.Create(
                    className: "p-2",
                    context: Props.context,
                    color: SimpleContainer.Color.Red,
                    content: P.Create(text: LoremIpsum)),
                SimpleContainer.Create(
                    className: "p-2",
                    context: Props.context,
                    color: SimpleContainer.Color.Yellow,
                    content: P.Create(text: LoremIpsum)),
                ComplexContainer.Create(
                    borderDetails: 2,
                    content: P.Create(className: "p-7", text: LoremIpsum)),
                ComplexContainer.Create(
                    borderDetails: 4,
                    title: "Title",
                    content: P.Create(className: new ClassName
                    {
                        "pb-7",
                        "px-7"
                    }, text: LoremIpsum))
            });
        }

        [RishValueType]
        public struct ContainersPlaygroundProps
        {
            public UIContext context;
        }
    }
}