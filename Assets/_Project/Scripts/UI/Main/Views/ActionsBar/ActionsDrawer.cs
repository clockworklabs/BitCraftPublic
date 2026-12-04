using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class ActionsDrawer : RishElement<ActionsDrawerProps>
        {
            protected override Element Render() => Div.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "top-100",
                            "left-0",
                            "right-0",
                            "mt-2",
                            "justify-content-around"
                        },
                        children: new Children
                        {
                            H6.Create(text: "1"),
                            H6.Create(text: "2"),
                            H6.Create(text: "3"),
                            H6.Create(text: "4"),
                            H6.Create(text: "5"),
                            H6.Create(text: "6"),
                            H6.Create(text: "7"),
                            H6.Create(text: "8"),
                            H6.Create(text: "9"),
                            H6.Create(text: "0"),
                            H6.Create(text: "-"),
                            H6.Create(text: "="),
                        }),
                    ActionsRow.Create(locked: Props.locked, prevIndex: Props.prevIndex, index: Props.index)
                });
        }

        [RishValueType]
        public struct ActionsDrawerProps
        {
            public int prevIndex;
            public int index;
            public bool locked;
        }
    }
}