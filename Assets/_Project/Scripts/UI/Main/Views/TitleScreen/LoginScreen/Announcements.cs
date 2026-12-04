using System;
using System.Linq;
using BitCraft.Internationalization;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class Announcements : RishElement<NoProps, AnnouncementsState>, IPropsListener, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                TitleScreenAnnouncementService.OnAnnouncementsChanged += OnAnnouncementsChanged;
                UserPrefs.Language.ValueSaved += UserPrefLanguage_ValueSaved;
                Config.OnActiveServerChanged += Config_OnActiveServerChanged;
                RefreshAnnouncementsAsync();
            }

            void IMountingListener.ElementWillUnmount()
            {
                TitleScreenAnnouncementService.OnAnnouncementsChanged -= OnAnnouncementsChanged;
                UserPrefs.Language.ValueSaved -= UserPrefLanguage_ValueSaved;
                Config.OnActiveServerChanged -= Config_OnActiveServerChanged;
                TitleScreenAnnouncementService.Disconnect();
            }

            void IPropsListener.PropsDidChange()
            {
                SetupItems();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                gap: 4,
                children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            H5.Create(
                                className: "text-sand",
                                text: "Announcements"),
                            FlexibleRTL.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "tint-white--10"
                                },
                                customColor: true)
                        }),
                    VScrollView.Create(
                        className: "title-screen-login-screen-announcements-list",
                        context: UIContext.HUD,
                        gap: 4,
                        children: State.items)
                });

            private void Config_OnActiveServerChanged() => RefreshAnnouncementsAsync(reload: true);

            private async void RefreshAnnouncementsAsync(bool reload = false)
            {
                try
                {
                    var loaded = reload
                        ? await TitleScreenAnnouncementService.ReloadAsync()
                        : await TitleScreenAnnouncementService.EnsureLoadedAsync();
                    if (!loaded)
                    {
                        SetConnectionErrorItems();
                        return;
                    }

                    SetupItems();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetConnectionErrorItems();
                }
            }

            private void SetupItems()
            {
                try
                {
                    var languageCode = UserPrefs.Language.Value?.Code ?? "en";
                    var announcements = TitleScreenAnnouncementService.GetAnnouncements(languageCode, false)
                        .Select(entry => new AnnouncementItem
                        {
                            type = entry.Kind == TitleScreenAnnouncementService.AnnouncementKind.Critical
                                ? AnnouncementsType.Critical
                                : AnnouncementsType.Info,
                            title = entry.Title,
                            description = entry.Description
                        }).ToArray();

                    using (ManagedContext.New())
                    {
                        var items = new Children();
                        foreach (var announcementItem in announcements)
                        {
                            items.Add(VStack.Create(
                                gap: 3,
                                children: new Children
                                {
                                    H6.Create(
                                        className: "text-paper",
                                        text: announcementItem.title),
                                    P.Create(className: "text-paper",
                                        text: announcementItem.description,
                                        enableRichText: true)
                                }));
                        }

                        SetItems(items);
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetConnectionErrorItems();
                }
            }

            private void SetConnectionErrorItems()
            {
                using (ManagedContext.New())
                {
                    SetItems(new Children
                    {
                        VStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                H4.Create(className: "text-white", text: "Connection error"),
                                H6.Create(className: "text-paper", text: "Unable to retrieve announcement data")
                            })
                    });
                }
            }

            private void OnAnnouncementsChanged()
            {
                SetupItems();
            }

            private void UserPrefLanguage_ValueSaved(Language _)
            {
                SetupItems();
            }
        }

        [RishValueType]
        public struct AnnouncementsState
        {
            public Children items;
        }

        public class AnnouncementItem
        {
            public AnnouncementsType type;
            public string title;
            public string description;
        }

        public enum AnnouncementsType
        {
            Info,
            Critical,
        }
    }
}