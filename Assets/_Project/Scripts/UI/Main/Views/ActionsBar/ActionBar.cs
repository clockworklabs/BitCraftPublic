using Motion;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar : RishElement<ActionBarProps, ActionBarState>, IMountingListener
    {
        public const int DrawersCount = 4;
        public const int SlotsCount = 12;

        public static int CurrentIndex
        {
            get => UserPrefs.ActionBarIndex;
            private set
            {
                UserPrefs.ActionBarIndex.TargetValue = value;
                UserPrefs.ActionBarIndex.Apply();
                UserPrefs.ActionBarIndex.Save();
            }
        }

        void IMountingListener.ElementDidMount()
        {
            UserPrefs.LockActionBar.OnDirty += Sappy.OnLockChanged;
            UserPrefs.ActionBarIndex.OnDirty += Sappy.OnIndexChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.LockActionBar.OnDirty -= Sappy.OnLockChanged;
            UserPrefs.ActionBarIndex.OnDirty -= Sappy.OnIndexChanged;
        }

        protected override Element Render() => FadeDiv.Create(
            className: "action-bar",
            visible: Props.visible,
            keepChildrenWhenInvisible: true,
            children: new Children
            {
                HStack.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "justify-content-between"
                    },
                    children: new Children
                    {
                        ActionsDrawer.Create(locked: State.locked, prevIndex: State.prevIndex, index: State.index),
                        LockButton.Create(locked: State.locked, action: Sappy.ToggleLocked),
                        VStack.Create(
                            className: "ml-h1",
                            children: new Children
                            {
                                PageButton.Create(key: 1, action: SappyGroup.GoUp, direction: PageButton.Direction.Up),
                                PageButton.Create(key: 2, action: SappyGroup.GoDown, direction: PageButton.Direction.Down)
                            })
                    }),
                Pages.Create(index: State.index)
            });

        [SapTarget]
        private void ToggleLocked()
        {
            UserPrefs.LockActionBar.TargetValue = !State.locked;
            UserPrefs.LockActionBar.Apply();
            UserPrefs.LockActionBar.Save();
        }

        [SapTarget]
        public static void GoUp() => SetIndex((CurrentIndex - 1 + DrawersCount) % DrawersCount);

        [SapTarget]
        public static void GoDown() => SetIndex((CurrentIndex + 1) % DrawersCount);

        [SapTarget]
        private void OnLockChanged() => SetLocked(UserPrefs.LockActionBar);

        [SapTarget]
        private void OnIndexChanged()
        {
            SetPrevIndex(State.index);
            RishSetIndex(CurrentIndex);
        }

        public static void SetIndex(int value) => CurrentIndex = value;

        private static Spring Spring => new() { inverseMass = 5, damping = 5, stiffness = 200 };
    }

    [RishValueType]
    public struct ActionBarProps
    {
        public bool visible;
    }

    [RishValueType]
    public struct ActionBarState
    {
        public int prevIndex;
        public int index;
        public bool locked;

        [Default]
        private static ActionBarState Default => new()
        {
            prevIndex = ActionBar.CurrentIndex,
            index = ActionBar.CurrentIndex,
            locked = UserPrefs.LockActionBar
        };
    }
}