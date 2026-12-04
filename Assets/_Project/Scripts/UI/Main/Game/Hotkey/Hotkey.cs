using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Hotkey : RishElement<HotkeyProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            foreach (var hotkey in Props.hotkeys)
            {
                if (children.Count > 0)
                {
                    children.Add(Icon.Create(size: Props.size, symbol: BasicIcons.Plus));
                }
                children.Add(Icon.Create(size: Props.size, symbol: BasicIcons.FromHotkey(hotkey)));
            }

            return HStack.Create(
                className: "align-items-center",
                gap: 1,
                children: children);
        }
    }

    [RishValueType]
    public struct HotkeyProps
    {
        public int size;
        public RishList<RishString> hotkeys;
    }
}