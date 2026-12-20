using RishUI;
using Motion;
using Roots;
using Sappy;
using UnityEngine;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class StoryIntro : RishElement, IMountingListener
    {
        private const float FadeToBlackSeconds = 2.6f;
        private const float HoldBlackSeconds = 0.5f;
        private const float FadeFromBlackSeconds = 2.6f;

        private static readonly Page[] Pages =
        {
            new()
            {
                title = "The Gift",
                body = "Long ago, the people of this world lived apart, each tribe content with its own small corner of it. Then a star fell from the sky. Where it struck, six-sided crystals rose from the earth, radiant and warm with power. Mills turned with no wind and ovens burned with no fire. The people named it Hexite, and they called it a gift.",
                artAddress = "UI/StoryIntro/story-intro-1"
            },
            new()
            {
                title = "The Civilization",
                body = "Word of the wonder spread, and scattered tribes became one people. Around every outcrop they raised temples of light, where they studied, sang, and built wonders without number. In time they even shaped new minds, made to learn and create beside them.",
                artAddress = "UI/StoryIntro/story-intro-2"
            },
            new()
            {
                title = "The Silence",
                body = "But no power comes without a price. The light that lifted them was slowly unmaking them, and the civilization they had built began to crumble. So while the others argued, a quiet few shaped one last hope, and laid it down to sleep.",
                artAddress = "UI/StoryIntro/story-intro-3"
            },
            new()
            {
                title = "The End",
                body = "Another star was coming, and the last of them could not agree on how to survive it. Some sought to flee to the heavens. Others believed salvation was in hexite destroying them. War wore on, until even its echoes faded into nothing.\nSilence fell over the world as nature slowly reclaimed what remained.",
                artAddress = "UI/StoryIntro/story-intro-4"
            },
            new()
            {
                title = "The Awakening",
                body = "Long years have passed. The temples lie in ruins and the old world is all but forgotten. Now new stars are falling once again on Starfell. Their light has stirred the wisps from their nests, and the sleepers are waking at last.\nYou are one of them. The world is yours to build anew. Will you do better?",
                artAddress = "UI/title-screen-background-05"
            }
        };

        private static SapStem OnChangedStem { get; } = new();
        private static SapTargets OnChanged => OnChangedStem.Targets;

        public static bool Showing { get; private set; }
        public static bool Fading => CurrentFade != Fade.None;
        private static Fade CurrentFade { get; set; }
        private static CountdownId FadeCountdown { get; set; }
        private static int PageIndex { get; set; }

        void IMountingListener.ElementDidMount()
        {
            OnChanged.Add(Sappy.MakeDirty);
            UserPrefs.UITheme.ValueChanged += UITheme_OnValueChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            OnChanged.Remove(Sappy.MakeDirty);
            UserPrefs.UITheme.ValueChanged -= UITheme_OnValueChanged;
        }

        protected override Element Render()
        {
            if (!Showing && !Fading) return Element.Null;

            var page = Pages[PageIndex];
            var isFirst = PageIndex <= 0;
            var isLast = PageIndex >= Pages.Length - 1;
            var isDarkMode = UserPrefs.UITheme == UserPrefs.UIThemeOption.Dark;

            var dots = new Children();
            for (var i = 0; i < Pages.Length; i++)
            {
                dots.Add(Div.Create(
                    className: new ClassName
                    {
                        "story-intro-dot",
                        "themed",
                        i == PageIndex ? "bg-azure" : "bg-wine--20",
                        i == PageIndex ? "dm-bg-paper" : "dm-bg-jasmine--20"
                    }));
            }

            return Div.Create(
                className: "absolute-fill",
                children: new Children
                {
                    Div.Create(
                        className: new ClassName
                        {
                            "story-intro",
                            "absolute-fill",
                            Showing ? "pointer-detection" : "display-none",
                            "themed",
                            "bg-paper",
                            "text-azure",
                            "align-items-center",
                            "justify-content-center"
                        },
                        children: new Children
                        {
                            HStack.Create(
                                className: "align-items-center",
                                gap: 7,
                                children: new Children
                                {
                                    Image.Create(className: "story-intro-art", spriteAddress: page.artAddress, scaleMode: ScaleMode.ScaleAndCrop),
                                    VStack.Create(
                                        className: new ClassName
                                        {
                                            "story-intro-text",
                                            "align-items-center",
                                            "text-center"
                                        },
                                        gap: 4,
                                        children: new Children
                                        {
                                            H3.Create(text: page.title),
                                            RTL.Create(
                                                className: new ClassName
                                                {
                                                    "themed",
                                                    "tint-azure"
                                                },
                                                details: 4,
                                                customColor: true,
                                                size: RTL.Size.S400),
                                            P.Create(
                                                style: new Style
                                                {
                                                    unityParagraphSpacing = Spacer.V3().GetSizeInPixels()
                                                },
                                                text: page.body),
                                            isLast
                                                ? LargeButton.Create(className: "align-self-stretch", label: "Wake Up", action: Finish)
                                                : Element.Null
                                        })
                                }),
                            HStack.Create(
                                className: new ClassName
                                {
                                    "story-intro-nav",
                                    "align-items-center"
                                },
                                gap: 5,
                                children: new Children
                                {
                                    SmallButton.Create(action: GoToPrevious, disabled: isFirst, icon: BasicIcons.ArrowLeft, soundType: ButtonType.StoryIntroPage),
                                    HStack.Create(className: "align-items-center", gap: 3, children: dots),
                                    H5.Create(text: $"{{0}} / {{1}}|~{PageIndex + 1}|~{Pages.Length}"),
                                    SmallButton.Create(action: GoToNext, disabled: isLast, icon: BasicIcons.ArrowRight, soundType: ButtonType.StoryIntroPage)
                                }),
                            HStack.Create(
                                className: new ClassName
                                {
                                    "story-intro-actions",
                                    "align-items-center"
                                },
                                children: new Children
                                {
                                    SimpleTooltip.Create(
                                        text: isDarkMode ? "Light Mode" : "Dark Mode",
                                        anchor: TooltipAnchor.Bottom,
                                        content: SmallButton.Create(
                                            action: ThemedContainer.SwapTheme,
                                            icon: isDarkMode ? BasicIcons.Sun : BasicIcons.Moon,
                                            type: SmallButton.Type.Secondary))
                                }),
                            RTLSquare.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "themed",
                                    "tint-wine--20",
                                    "dm-tint-jasmine--10",
                                    "m-4",
                                    "pointer-none"
                                },
                                details: 3)
                        }),
                    Div.Create(
                        className: new ClassName
                        {
                            "story-intro-fade",
                            "absolute-fill",
                            Fading ? "pointer-detection" : "pointer-none",
                            CurrentFade == Fade.ToBlack ? "story-intro-fade--opaque" : null
                        })
                });
        }

        [SapTarget]
        private void GoToPrevious() => GoTo(PageIndex - 1);

        [SapTarget]
        private void GoToNext() => GoTo(PageIndex + 1);

        [SapTarget]
        private void Finish()
        {
            if (Fading) return;

            SetFade(Fade.ToBlack);
            FadeCountdown = DoMotion.Countdown(FadeToBlackSeconds, OnFadedToBlack);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        private void UITheme_OnValueChanged(UserPrefs.UIThemeOption _) => Dirty();

        private static void OnFadedToBlack()
        {
            Showing = false;
            OnChangedStem.Send();
            FadeCountdown = DoMotion.Countdown(HoldBlackSeconds, FadeFromBlack);
        }

        private static void FadeFromBlack()
        {
            SetFade(Fade.FromBlack);
            FadeCountdown = DoMotion.Countdown(FadeFromBlackSeconds, () => SetFade(Fade.None));
        }

        private static void SetFade(Fade fade)
        {
            CurrentFade = fade;
            OnChangedStem.Send();
        }

        private static void GoTo(int index)
        {
            if (index < 0 || index >= Pages.Length) return;
            PageIndex = index;
            OnChangedStem.Send();
        }

        public static void Show()
        {
            if (Showing) return;

            Showing = true;
            PageIndex = 0;
            OnChangedStem.Send();
        }

        public static void Hide()
        {
            FadeCountdown.Stop();
            Showing = false;
            SetFade(Fade.None);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("BitCraft/Debug/Show Story Intro")]
        private static void DebugShow() => Show();

        [UnityEditor.MenuItem("BitCraft/Debug/Force Intro Cinematic")]
        private static void ToggleForceIntroCinematic()
        {
            var value = !UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.FORCE_INTRO_CINEMATIC, false);
            UnityEditor.EditorPrefs.SetBool(EditorPrefsKeys.FORCE_INTRO_CINEMATIC, value);
        }

        [UnityEditor.MenuItem("BitCraft/Debug/Force Intro Cinematic", true)]
        private static bool ValidateForceIntroCinematic()
        {
            UnityEditor.Menu.SetChecked("BitCraft/Debug/Force Intro Cinematic", UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.FORCE_INTRO_CINEMATIC, false));
            return true;
        }
#endif

        private enum Fade { None, ToBlack, FromBlack }

        private struct Page
        {
            public RishString title;
            public RishString body;
            public RishString artAddress;
        }
    }
}