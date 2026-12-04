using Motion;
using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class App : IApp
    {
        private static CountdownId CounterResetCountdown { get; set; }
        private static int RestartCount { get; set; }

        Element IApp.GetRoot(bool recovered)
        {
            CounterResetCountdown.Stop();
            if (recovered)
            {
                RestartCount++;
                if (RestartCount > 4)
                {
                    GameInitializer.Shared.RestartApp();
                    return Element.Null;
                }
                CounterResetCountdown = DoMotion.Countdown(5, ResetRestartCount);
            }

            return Rish.Create<Root>();
        }

        public static void ResetRestartCount() => RestartCount = 0;

        public partial class Root : RishElement<NoProps, RootState>, IMountingListener
        {
            private static float LastLoadingProgress { get; set; }

            void IMountingListener.ElementDidMount()
            {
                GameInitializer.onLoadingProgress += OnLoadingProgress;

                OnLoadingProgress(LastLoadingProgress, null);
            }

            void IMountingListener.ElementWillUnmount()
            {
                GameInitializer.onLoadingProgress -= OnLoadingProgress;
            }

            protected override Element Render() => State.loaded
                ? AppContent.Create()
                : Element.Null;

            private void OnLoadingProgress(float progress, string _)
            {
                SetLoaded(progress >= 1);

                LastLoadingProgress = progress;
            }
        }

        [RishValueType]
        public struct RootState
        {
            public bool loaded;
        }
    }
}