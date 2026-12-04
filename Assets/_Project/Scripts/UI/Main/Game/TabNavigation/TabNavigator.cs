using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TabNavigator : RishElement<TabNavigatorProps>
    {
        protected override Element Render() => Props.screens[Props.index < Props.screens.Count ? Props.index : 0]; /* Without this, IndexOutOfRange will be thrown when the selected tab is removed */

        internal void Navigate(int index) => Props.onNavigation?.Invoke(index);
    }

    [RishValueType]
    public struct TabNavigatorProps
    {
        public int index;
        public Children screens;

        [IgnoreComparison]
        public Action<int> onNavigation;
    }
}