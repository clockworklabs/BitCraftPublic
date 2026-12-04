using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AutoTabNavigator : RishElement<AutoTabNavigatorProps, AutoTabNavigatorState>, IPropsListener, IManualState
    {
        private bool AlreadyMounted { get; set; }

        void IPropsListener.PropsDidChange()
        {
            if (AlreadyMounted)
            {
                return;
            }

            AlreadyMounted = true;

            SetIndex(Props.initialIndex);
        }
        void IPropsListener.PropsWillChange() { }

        void IManualState.Restart()
        {
            AlreadyMounted = false;
        }

        protected override Element Render() => TabNavigator.Create(
            index: State.index,
            screens: Props.screens,
            onNavigation: SetIndex);
    }

    [RishValueType]
    public struct AutoTabNavigatorProps
    {
        public int initialIndex;
        public Children screens;
    }

    [RishValueType]
    public struct AutoTabNavigatorState
    {
        public int index;
    }
}