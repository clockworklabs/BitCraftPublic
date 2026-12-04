using System;
using System.Collections.Generic;
using BitCraft.Onboarding.New;
using UnityEngine.InputSystem;

namespace BitCraft.UI.Randy
{
    public static class ModalTypeExtensions
    {
        private static Dictionary<ModalType, List<Action>> Listeners { get; } = new();

        static ModalTypeExtensions()
        {
            OnboardingFeatures.OnFeatureEnabled += OnboardingFeatureEnabled;
        }

        public static string GetTitle(this ModalType type) => type switch
        {
            ModalType.Vault => "Vault",
            ModalType.Character => "Character",
            ModalType.Build => "Build",
            ModalType.Inventory => "Inventory",
            ModalType.Compendium => "Compendium",
            ModalType.Options => "Options",
            ModalType.Claims or ModalType.ArbitraryClaim => "Claim Totem",
            ModalType.Chat => "Chat",
            ModalType.PlayerVote => PlayerVoteWindow.GetTitle(),
            ModalType.CheatModal => "Cheats",
            ModalType.UserModeration => "UserModeration",
            ModalType.Achievements => "Achievements",
            ModalType.Empire => "Empire",
            ModalType.TradeFinder => "Market Search",
            ModalType.EmblemEditor => "Emblem Editor",
            ModalType.TravelerTasks => "Traveler Tasks",
            ModalType.Social => "Social",
            ModalType.Abilities => "Abilities",
            ModalType.QuestLog => "Quest Log",
            ModalType.News => "News",
        };

        public static string GetIcon(this ModalType type) => type switch
        {
            ModalType.Achievements => SimplifiedIcons.Award,
            ModalType.Build => SimplifiedIcons.Construction,
            ModalType.Character => SimplifiedIcons.Head,
            ModalType.Chat => SimplifiedIcons.Chat,
            ModalType.Compendium => SimplifiedIcons.Compendium,
            ModalType.Inventory => SimplifiedIcons.Inventory,
            ModalType.Vault => SimplifiedIcons.Vault,
            ModalType.Options => SimplifiedIcons.Gear,
            ModalType.Claims or ModalType.ArbitraryClaim => SimplifiedIcons.Flag,
            ModalType.Empire => SimplifiedIcons.Empire,
            ModalType.TradeFinder => SimplifiedIcons.Shakehands,
            ModalType.SetPlayerNickname => null,
            ModalType.EmblemEditor => null,
            ModalType.TravelerTasks => SimplifiedIcons.Tutorials,
            ModalType.Social => SimplifiedIcons.Citizen,
            ModalType.Abilities => SimplifiedIcons.Ability,
            ModalType.QuestLog => BasicIcons.Book,
            ModalType.News => SimplifiedIcons.News,
            ModalType.SkillRecoveryModal => null,
            _ => SimplifiedIcons.Placeholder
        };

        public static bool AvailableInMap(this ModalType type) => type switch
        {
            ModalType.Chat or ModalType.TradeFinder or ModalType.ArbitraryClaim => true,
            _ => false
        };

        public static InputAction GetModalInputAction(this ModalType type) => type switch
        {
            ModalType.Vault => HotkeysActions.Hotkeys.Vault,
            ModalType.Character => HotkeysActions.Hotkeys.Character,
            ModalType.Build => HotkeysActions.Hotkeys.Build,
            ModalType.Inventory => HotkeysActions.Hotkeys.Inventory,
            ModalType.Compendium => HotkeysActions.Hotkeys.Compendium,
            ModalType.Options => HotkeysActions.Hotkeys.ToggleSettings,
            ModalType.Claims => HotkeysActions.Hotkeys.Claim,
            ModalType.Chat => HotkeysActions.Hotkeys.ChatExpanded,
            ModalType.Achievements => HotkeysActions.Hotkeys.Achievements,
            ModalType.Empire => HotkeysActions.Hotkeys.Empire,
            ModalType.TradeFinder => HotkeysActions.Hotkeys.MarketSearch,
            ModalType.TravelerTasks => HotkeysActions.Hotkeys.TravelerTasks,
            ModalType.Social => HotkeysActions.Hotkeys.Social,
            ModalType.Abilities => HotkeysActions.Hotkeys.Abilities,
            ModalType.QuestLog => HotkeysActions.Hotkeys.QuestLog,
            ModalType.News => null,
        };

        public static bool CanOpen(this ModalType type) => type switch
        {
            ModalType.None => false,
            ModalType.Vault => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.CompendiumWindow),
            ModalType.Character => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.CharacterWindow),
            ModalType.Build => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Build),
            ModalType.Inventory => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Inventory),
            ModalType.Compendium => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.CompendiumWindow),
            ModalType.Options => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.OptionsMenu),
            ModalType.Claims => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Claims),
            ModalType.Chat => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Chat),
            ModalType.Social => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Chat),
            ModalType.TradeFinder => OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.TradeFinderWindow),
            _ => true
        };

        public static void RegisterOnboardingListener(this ModalType type, Action callback)
        {
            if (callback == null)
            {
                return;
            }

            if (type.CanOpen())
            {
                callback();
            }
            else
            {
                if (!Listeners.TryGetValue(type, out var listeners))
                {
                    listeners = new List<Action>();
                    Listeners[type] = listeners;
                }

                listeners.Add(callback);
            }
        }

        public static void UnregisterOnboardingListener(this ModalType type, Action callback)
        {
            if (callback == null)
            {
                return;
            }

            if (!Listeners.TryGetValue(type, out var listeners))
            {
                return;
            }

            listeners.Remove(callback);

            if (listeners.Count <= 0)
            {
                Listeners.Remove(type);
            }
        }

        private static void OnboardingFeatureEnabled(OnboardingFeatures.Feature feature)
        {
            for (int i = 0, n = (int)ModalType.Count; i < n; i++)
            {
                var windowType = (ModalType)i;
                if (!windowType.CanOpen())
                {
                    continue;
                }

                if (!Listeners.TryGetValue(windowType, out var listeners))
                {
                    continue;
                }

                foreach (var listener in listeners)
                {
                    listener?.Invoke();
                }

                listeners.Clear();
                Listeners.Remove(windowType);
            }
        }
    }
}