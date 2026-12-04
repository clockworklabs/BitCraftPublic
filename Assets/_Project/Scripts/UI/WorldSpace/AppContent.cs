using BitCraft.Onboarding.New;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class AppContent : RishElement<NoProps, AppContentState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            CameraManager.OnCameraModeChanged += OnCameraModeChanged;
            if (!State.enabled)
            {
                OnboardingFeatures.OnFeatureEnabled += OnFeatureEnabled;
            }
            CameraController.Instance.OnShowMapChanged += SetInMapWithTransition;
        }

        void IMountingListener.ElementWillUnmount()
        {
            CameraManager.OnCameraModeChanged -= OnCameraModeChanged;
            if (!State.enabled)
            {
                OnboardingFeatures.OnFeatureEnabled -= OnFeatureEnabled;
            }
            CameraController.Instance.OnShowMapChanged -= SetInMapWithTransition;
        }

        protected override Element Render() => State.enabled && State.cameraMode == CameraManager.C_CameraMode.Game
            ? ThemedContainer.Create(
                name: "themed-container",
                className: "absolute-fill",
                children: TooltipsContext.Create(
                    name: "tooltips",
                    className: "absolute-fill",
                    children: TrackersContext.Create(
                        name: "tracker-menus",
                        className: "absolute-fill",
                        children: new Children
                        {
                            MainContext.Create(),
                            State.showingMap && !State.transitioning ? EmpireTooltip.Create() : Element.Null,
                            Minimap.Create()
                        })))
            : Element.Null;

        private void OnCameraModeChanged(CameraManager.C_CameraMode prev, CameraManager.C_CameraMode cameraMode) => SetCameraMode(cameraMode);

        private void OnFeatureEnabled(OnboardingFeatures.Feature feature)
        {
            if (feature != OnboardingFeatures.Feature.MainHUD) return;

            SetEnabled(true);

            OnboardingFeatures.OnFeatureEnabled -= OnFeatureEnabled;
        }

        private void SetInMapWithTransition(bool inMap, bool transitioning)
        {
            SetShowingMap(inMap);
            SetTransitioning(transitioning);
        }
    }

    [RishValueType]
    public struct AppContentState
    {
        public CameraManager.C_CameraMode cameraMode;
        public bool enabled;
        public bool showingMap;
        public bool transitioning;

        [Default]
        private static AppContentState Default => new()
        {
            cameraMode = CameraManager.Mode,
            enabled = OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.MainHUD),
            showingMap = CameraController.Instance.ShowingMap
        };
    }
}