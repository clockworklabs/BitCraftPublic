using RishUI;
using RishUI.MemoryManagement;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab DragAreaTab => new Tab { title = "Drag Area", modalContent = DragAreaPlayground.Create() };

        public partial class DragAreaPlayground : RishElement
        {
            private const int GridSize = 21;

            protected override Element Render()
            {
                var icon = Icon.Create(size: 8, symbol: BasicIcons.Abstract3);
                var goldenIcon = Icon.Create(
                    className: new ClassName
                    {
                        "themed",
                        "text-gold"
                    },
                    size: 8,
                    symbol: BasicIcons.Abstract3);
                const int gridSize = GridSize % 2 == 0 ? GridSize + 1 : GridSize;
                const int centerIndex = gridSize / 2;
                const int lastIndex = gridSize - 1;
                var rows = new Children();
                for (var i = 0; i < gridSize; i++)
                {
                    var children = new Children();
                    for (var j = 0; j < gridSize; j++)
                    {
                        children.Add(i == 0 || j == 0 || i == lastIndex || j == lastIndex || i == centerIndex || j == centerIndex ? goldenIcon : icon);
                    }
                    rows.Add(HStack.Create(gap: 1, children: children));
                }

                var grid = VStack.Create(gap: 1, children: rows);

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            children: new Children
                            {
                                DragArea.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "themed",
                                        "bg-wine--20",
                                        "overflow-hidden"
                                    },
                                    content: icon),
                                DragArea.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "themed",
                                        "bg-wine--20",
                                        "overflow-hidden"
                                    },
                                    behavior: DragArea.VisualBehavior.Clamped,
                                    axisOfFreedom: DragArea.AxisOfFreedom.Horizontal,
                                    initialOffset: new Translate(Length.Percent(100), Length.Percent(100)),
                                    content: icon)
                            }),
                        HStack.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            children: new Children
                            {
                                DragArea.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "themed",
                                        "bg-wine--20",
                                        "overflow-hidden"
                                    },
                                    initialOffset: new Translate(-260, -130),
                                    content: grid),
                                DragArea.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "themed",
                                        "bg-wine--20",
                                        "overflow-hidden"
                                    },
                                    behavior: DragArea.VisualBehavior.Stretchy,
                                    initialOffset: new Translate(Length.Percent(50), Length.Percent(50)),
                                    content: grid)
                            })
                    });
            }
        }
    }
}