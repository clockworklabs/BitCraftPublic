using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class GameplayScreen : RishElement<GameplayScreenProps>
        {
            protected override Element Render() => SettingsScreen.Create(
                screenName: "Gameplay",
                categories: new RishList<Category>
                {
                    new()
                    {
                        name = "General",
                        userPrefNames = new RishList<RishString>
                        {
                            Internationalization.I18N.ENABLED ? UserPrefs.Language.Name : null,
                            UserPrefs.EmoteAtCursor.Name,
                            UserPrefs.CameraObjectCollision.Name,
                            UserPrefs.ProfanityFilter.Name,
                            UserPrefs.ShowDeployableRangeRadius.Name,
                            UserPrefs.AutoOpenStoragesInRange.Name,
                            UserPrefs.ShowExperienceBarOnCharacter.Name,
                            UserPrefs.ShowQuickClimbHint.Name,
                            UserPrefs.ShowLootNotifications.Name,
                            UserPrefs.EnableDebugKeys.Name,
                            UserPrefs.HideUnusedDeployables.Name,
                            UserPrefs.TooltipAlwaysInteractable.Name,
                            UserPrefs.MilitaryTime.Name,
                            UserPrefs.RetaliateWhenAttacked.Name
                        }
                    },
                    new()
                    {
                        name = "Accessibility",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.ReduceMotion.Name,
                        }
                    },
                    new()
                    {
                        name = "Crafting",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.AutoCloseCraftModal.Name,
                            UserPrefs.AlwaysEnableAcceptHelpForNewCrafts.Name,
                            UserPrefs.NewCraftFilter.Name,
                        }
                    },
                    new()
                    {
                        name = "Delays",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.ContextMenuDelay.Name,
                            UserPrefs.TooltipDelay.Name,
                        }
                    },
                    new()
                    {
                        name = "Entity Labels",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.ShowItemPileLabels.Name,
                            UserPrefs.ShowBuildingLabels.Name,
                            UserPrefs.OnlyShowLabelsForPersonalCrafts.Name,
                            UserPrefs.ShowCraftsRequiringHelp.Name,
                            UserPrefs.ShowDeployableLabels.Name,
                            UserPrefs.ShowPlaceableLabels.Name,
                            UserPrefs.ShowTravelerLabels.Name,
                            UserPrefs.ShowProjectSiteLabels.Name,
                            UserPrefs.ShowSignpostLabels.Name,
                            UserPrefs.ShowTimedResourceLabels.Name,
                            UserPrefs.ShowLabelsOnHover.Name,
                        }
                    },
                    new()
                    {
                        name = "Player Name Tags",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.ShowNameTags.Name,
                            UserPrefs.NameTagsDepth.Name,
                            UserPrefs.NameTagsMaxDistance.Name,
                            UserPrefs.CheapNameTags.Name
                        }
                    }
                },
                onOverlay: Props.onOverlay);
        }

        [RishValueType]
        public struct GameplayScreenProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}