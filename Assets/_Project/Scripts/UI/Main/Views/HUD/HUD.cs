using BitCraft.Onboarding.New;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class HUD : RishElement<NoProps, HUDState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            CameraController.Instance.OnMap += UIState_OnMap;
            OnboardingFeatures.OnFeatureEnabled += OnboardingFeatures_OnFeatureEnabled;
        }

        void IMountingListener.ElementWillUnmount()
        {
            CameraController.Instance.OnMap -= UIState_OnMap;
            OnboardingFeatures.OnFeatureEnabled -= OnboardingFeatures_OnFeatureEnabled;
        }

        protected override Element Render()
        {
            if (State.isHidden) return Element.Null;

            return Div.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "m-3"
                },
                children: new Children
                {
                    VStack.Create(
                        key: 1,
                        className: new ClassName
                        {
                            "map-objective",
                            "top-0",
                            "right-0",
                            "position-absolute"
                        },
                        gap: 3,
                        children: new Children
                        {
                            MinimapArea.Create(),
                            State.mapOpen
                                ? Children.Null
                                : new Children
                                {
                                    Tracking.Create()
                                }
                        }),
                    State.mapOpen
                        ? CloseButton.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "top-0",
                                "right-0",
                            },
                            color: CloseButton.Color.Paper,
                            action: Sappy.Exit)
                        : XPNotifications.Create(position: XPNotifications.Position.HUD),
                    ChatArea.Create(),
                    HStack.Create(
                        key: 2,
                        className: new ClassName
                        {
                            "align-items-center",
                            "position-absolute",
                            "left-0",
                            "bottom-0",
                            "mx-n1"
                        },
                        children: new Children
                        {
                            ModalHUDButton.Create(key: 1, modal: ModalType.Chat, requiredOnboardingFeature: OnboardingFeatures.Feature.Chat),
                            ModalHUDButton.Create(key: 2, modal: ModalType.Social, requiredOnboardingFeature: OnboardingFeatures.Feature.Chat, showDivider: true),
                            ClaimButton.Create(),
                            BuildButton.Create(),
                            EmpireButton.Create(),
                            ModalHUDButton.Create(key: 3, modal: ModalType.TradeFinder, requiredOnboardingFeature: OnboardingFeatures.Feature.TradeFinderWindow),
                            NewsButton.Create()
                        }),
                    State.mapOpen
                        ? Element.Null
                        : VStack.Create(
                            key: 3,
                            gap: 3,
                            reversed: true,
                            className: new ClassName
                            {
                                "hud-bottom-center",
                                "position-absolute",
                                "bottom-0",
                                "left-50",
                                "translate-x",
                                "align-items-center"
                            },
                            children: new Children
                            {
                                PlayerStatusHUD.Create(),
                                ActionStatus.Create()
                            }),
                    HStack.Create(
                        key: 4,
                        className: new ClassName
                        {
                            "align-items-center",
                            "position-absolute",
                            "right-0",
                            "bottom-0",
                            "mx-n1"
                        },
                        children: new Children
                        {
                            ModalHUDButton.Create(key: 1, modal: ModalType.Abilities),
                            ModalHUDButton.Create(key: 2, modal: ModalType.Character, requiredOnboardingFeature: OnboardingFeatures.Feature.CharacterWindow),
                            ModalHUDButton.Create(key: 3, modal: ModalType.Inventory, requiredOnboardingFeature: OnboardingFeatures.Feature.Inventory),
                            ModalHUDButton.Create(key: 4, modal: ModalType.Vault, requiredOnboardingFeature: OnboardingFeatures.Feature.CompendiumWindow),
                            ModalHUDButton.Create(key: 5, modal: ModalType.TravelerTasks),
                            QuestLogButton.Create(),
                            AchievementsButton.Create(),
                            ModalHUDButton.Create(key: 6, modal: ModalType.Compendium, requiredOnboardingFeature: OnboardingFeatures.Feature.CompendiumWindow),
                            HexiteExchangeButton.Create(),
                            ModalHUDButton.Create(key: 8, modal: ModalType.Options, requiredOnboardingFeature: OnboardingFeatures.Feature.OptionsMenu),
                        }),
                    State.mapOpen
                        ? Element.Null
                        : TargetHUD.Create(),
                    State.mapOpen
                        ? MapKeys.Create()
                        : Element.Null,
                    State.mapOpen
                        ? MapOptions.Create()
                        : Element.Null,
                });
        }

        [SapTarget]
        private void Exit() => CameraController.Instance.ToggleMap();

        private void UIState_OnMap(bool value) => SetMapOpen(value);

        private void OnboardingFeatures_OnFeatureEnabled(OnboardingFeatures.Feature feature)
        {
            if (feature != OnboardingFeatures.Feature.MainHUD)
            {
                return;
            }

            SetIsHidden(false);
        }
    }

    [RishValueType]
    public struct HUDState
    {
        public bool isHidden;
        public bool mapOpen;

        [Default]
        private static HUDState Default => new()
        {
            isHidden = !OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.MainHUD),
            mapOpen = CameraController.Instance.ShowingMap
        };
    }
}