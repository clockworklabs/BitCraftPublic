using RishUI;

namespace BitCraft.UI.Randy
{
    public static partial class UIState
    {
        private static class ProgressiveActions
        {
            private static ActionProgress _current;
            public static ActionProgress Current
            {
                get => _current;
                private set
                {
                    _current = value;

                    OnActionProgress?.Invoke(value);
                }
            }

            public static void ShowProgress(ActionProgress actionProgress)
            {
                Current = actionProgress;
            }
            public static void HideProgress()
            {
                Current = default;
            }
        }
    }

    public struct ActionProgress
    {
        public int progress;
        public int total;
        public int toolPower;
        public int requiredLevel;
        public int playerLevel;
        public int skillId;
        public RishString name;
        public float time;
    }
}