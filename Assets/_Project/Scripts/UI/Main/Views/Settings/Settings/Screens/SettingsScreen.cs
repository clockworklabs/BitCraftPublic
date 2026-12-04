using System;
using System.Collections.Generic;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class SettingsScreen : RishElement<SettingsScreenProps, SettingsScreenState>, IPropsListener
        {
            private List<IUserPref> Prefs { get; } = new();

            void IPropsListener.PropsDidChange()
            {
                SetupPrefs();

                foreach (var pref in Prefs)
                {
                    pref.OnDirty += Setup;
                }

                Setup();
            }

            void IPropsListener.PropsWillChange()
            {
                foreach (var pref in Prefs)
                {
                    pref.OnDirty -= Setup;
                }

                RevertChanges();
            }

            protected override Element Render()
            {
                var categories = new Children();
                foreach (var category in Props.categories)
                {
                    categories.Add(VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(text: category.name),
                            SettingsControls.Create(
                                autoSave: Props.autoSave,
                                userPrefs: category.userPrefNames)
                        }));
                }

                return VStack.Create(
                    className: new ClassName { "flex-grow-1", "justify-content-between" },
                    gap: 4,
                    children: new Children
                    {
                        VScrollView.Create(
                            className: "flex-grow-1",
                            gap: 4,
                            children: categories
                        ),
                        HStack.Create(
                            className: "justify-content-between",
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(
                                    type: SmallButton.Type.Secondary,
                                    label: "Reset To Defaults",
                                    disabled: State.isDefault,
                                    action: OnResetToDefaultsButtonClicked),
                                !Props.autoSave
                                    ? SmallButton.Create(
                                        label: "Apply",
                                        disabled: !State.hasUnsavedChanges,
                                        action: OnApplyButtonClicked)
                                    : Element.Null,
                            })
                    });
            }

            private void SetupPrefs()
            {
                Prefs.Clear();
                foreach (var category in Props.categories)
                {
                    foreach (var userPrefName in category.userPrefNames)
                    {
                        if (string.IsNullOrWhiteSpace(userPrefName)) continue;
                        var userPref = UserPrefs.Get(userPrefName);
                        if (userPref == null)
                        {
                            Debug.LogError($"Failed to get UserPref '{userPrefName}'");
                            continue;
                        }

                        Prefs.Add(userPref);
                    }
                }
            }

            private void Setup()
            {
                SetIsDefault(Prefs.All(x => x.IsDefault));
                SetHasUnsavedChanges(Prefs.Any(x => x.HasUnsavedChanges));
            }

            private void OnResetToDefaultsButtonClicked()
            {
                Prefs.ForEach(x => x.Reset());

                using (ManagedContext.New())
                {
                    Props.onOverlay?.Invoke(new ModalOverlay
                    {
                        content = TimedConfirmOverlay.Create(
                            title: "Reset to Defaults",
                            screenName: Props.screenName,
                            confirmAction: SaveChanges,
                            cancelAction: RevertChanges,
                            expiredAction: RevertChanges),
                        border = RTLDetails.Balanced()
                    });
                }
            }

            private void OnApplyButtonClicked()
            {
                Prefs.ForEach(x => x.Apply());

                using (ManagedContext.New())
                {
                    Props.onOverlay?.Invoke(new ModalOverlay
                    {
                        content = TimedConfirmOverlay.Create(
                            title: "Confirm changes",
                            screenName: Props.screenName,
                            confirmAction: SaveChanges,
                            cancelAction: RevertChanges,
                            expiredAction: RevertChanges),
                        border = RTLDetails.Balanced()
                    });
                }
            }

            private void SaveChanges()
            {
                Prefs.ForEach(x => x.Save());
                PlayerPrefs.Save();

                HideOverlay();
            }

            private void RevertChanges()
            {
                Prefs.ForEach(x => x.Revert());

                HideOverlay();
            }

            private void HideOverlay() => Props.onOverlay?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct SettingsScreenProps
        {
            public RishString screenName;
            public RishList<Category> categories;
            public bool autoSave;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct SettingsScreenState
        {
            public bool isDefault;
            public bool hasUnsavedChanges;
        }

        public struct Category
        {
            public RishString name;
            public RishList<RishString> userPrefNames;
        }
    }
}