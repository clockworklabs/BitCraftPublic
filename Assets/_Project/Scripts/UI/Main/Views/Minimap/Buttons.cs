using BitCraft.Onboarding.New;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        public partial class Buttons : RishElement<ButtonsProps, ButtonsState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                CameraController.Instance.OnMap += SappyState.SetShowingMap;
            }
            void IMountingListener.ElementWillUnmount()
            {
                CameraController.Instance.OnMap -= SappyState.SetShowingMap;
            }
            
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "justify-content-between"
                },
                children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-start"
                        },
                        children: new Children
                        {
                            VStack.Create(
                                className: "align-items-start",
                                gap: 1,
                                children: new Children
                                {
                                    HStack.Create(
                                        gap: 1,
                                        children: new Children
                                        {
                                            Button.Create(
                                                action: Sappy.QuickTeleport,
                                                tooltip: "Quick Teleport",
                                                icon: BasicIcons.Teleport,
                                                requiredOnboardingFeature: OnboardingFeatures.Feature.Teleport,
                                                tooltipAnchor: TooltipAnchor.RightMiddle),
                                            ClaimBordersToggleButton.Create(),
                                        }),
                                    LabelsToggleButton.Create()
                                }),
                            Clock.Create(),
                            VStack.Create(
                                className: "align-items-end",
                                gap: 1,
                                children: new Children
                                {
                                    HStack.Create(
                                        gap: 1,
                                        children: new Children
                                        {
                                            Button.Create(
                                                action: Sappy.ToggleMap,
                                                tooltip: "Open Map",
                                                icon: BasicIcons.Pin,
                                                requiredOnboardingFeature: OnboardingFeatures.Feature.Map,
                                                hidden: Props.inInterior || State.showingMap,
                                                tooltipAnchor: TooltipAnchor.LeftMiddle),
                                            Button.Create(action: MinimapRadius.SappyZoomIn, icon: BasicIcons.Plus, hidden: Props.inInterior || State.showingMap),
                                        }),
                                    Button.Create(action: MinimapRadius.SappyZoomOut, icon: BasicIcons.Minus, hidden: Props.inInterior || State.showingMap)
                                })
                        }),
                    HStack.Create(
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-end"
                        },
                        children: new Children
                        {
                            WindArrow.Create(hidden: Props.inInterior),
                            H5.Create(text: $"N {{0}}, E {{1}}|~{Props.n}|~{Props.e}"),
                            DayNightIndicator.Create()
                        }),
                });

            [SapTarget]
            private void QuickTeleport() => RequestManager.Shared.StartPlayerQuickTeleport();

            [SapTarget]
            private void ToggleMap() => CameraController.Instance.ToggleMap();
        }
    }

    [RishValueType]
    public struct ButtonsProps
    {
        public bool inInterior;
        public int n;
        public int e;
    }

    [RishValueType]
    public struct ButtonsState
    {
        public bool showingMap;
    }
}