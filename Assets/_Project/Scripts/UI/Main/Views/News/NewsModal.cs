using System;
using System.Linq;
using BitCraft.Internationalization;
using Newtonsoft.Json.Linq;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class NewsModal : RishElement
    {
        protected override Element Render() => UniqueModal.Create(
            type: ModalType.News, size: Modal.Size.XXXXL, content: NewsContent.Create());
    }

    public partial class NewsContent : RishElement<NoProps, NewsContentState>, IMountingListener
    {
        private NewsArticle selected;
        private JArray body;
        private bool mounted;
        private int selectionVersion;

        void IMountingListener.ElementDidMount()
        {
            mounted = true;
            NewsService.Changed += Refresh;
            Refresh();
            NewsService.Refresh();
        }

        void IMountingListener.ElementWillUnmount()
        {
            mounted = false;
            selectionVersion++;
            NewsService.Changed -= Refresh;
        }

        private void Refresh()
        {
            Dirty();
            if (selected == null && NewsService.Articles.Count > 0) Select(NewsService.Articles[0]);
        }

        protected override Element Render()
        {
            var entries = new Children();
            var currentWeek = StartOfWeek(DateTime.Today);
            var groups = NewsService.Articles
                .GroupBy(article => GroupDate(article.Date, currentWeek))
                .OrderByDescending(group => group.Key);
            foreach (var group in groups)
            {
                entries.Add(H6.Create(className: "news-date-heading", skipI18N: true,
                                      text: DateHeading(group.Key, currentWeek).ToUpper()));

                foreach (var article in group)
                {
                    entries.Add(AbstractButton.Create(
                                    key: article.Key,
                                    action: () => Select(article),
                                    normal: Entry(article, selected?.Id == article.Id ? 1f : 0.2f),
                                    hovered: Entry(article, selected?.Id == article.Id ? 1f : 0.5f),
                                    pressed: Entry(article, 1f)));
                }
            }

            var entriesFooter = NewsService.Articles.Count > 0
                ? Div.Create(
                    children: SmallButton.Create(
                        label: "Mark All As Read",
                        type: SmallButton.Type.Secondary,
                        disabled: !NewsService.HasUnread,
                        action: NewsService.MarkAllRead))
                : Element.Null;

            var content = new Children();
            if (selected != null)
            {
                content.Add(ArticleText(selected.Title, 60, true, true));
                content.Add(ArticleText(FormatPublicationDate(selected.Date.LocalDateTime), 30, true, true, "text-sea"));
            }

            if (State.loading)
                content.Add(P.Create(className: new ClassName { "themed", "text-azure" }, text: "Loading article…"));
            else if (!State.error.IsEmpty)
            {
                content.Add(P.Create(className: new ClassName { "themed", "text-azure" }, text: State.error));
                content.Add(SmallButton.Create(label: "Retry article", action: RetryArticle));
            }
            else if (body != null)
            {
                var number = 0;
                foreach (var block in body)
                {
                    if ((string)block["_type"] == "image")
                    {
                        var url = NewsService.BodyImageUrl(block, selected.Image);
                        if (url != null) content.Add(NewsImage.Create(url: url, width: 1340));
                        var caption = (string)block["caption"];
                        if (!string.IsNullOrWhiteSpace(caption)) content.Add(ArticleText(caption, 28, false, true));
                        continue;
                    }

                    if ((string)block["_type"] != "block") continue;
                    var spans = block["children"] as JArray;
                    var text = spans == null ? "" : string.Concat(spans.Select(s => (string)s["text"])).Trim();
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    var list = (string)block["listItem"];
                    number = list == "number" ? number + 1 : 0;
                    var prefix = ListPrefix(list, number);
                    var heading = ((string)block["style"])?.StartsWith("h", StringComparison.Ordinal) == true;
                    content.Add(heading
                                    ? ArticleText(text, 44, true)
                                    : ArticleText(prefix + text, 36));
                }
            }

            if (selected != null)
                content.Add(SmallButton.Create(label: "Read on website", action: OpenArticle));

            return VStack.Create(className: "flex-grow-1", gap: 3, children: new Children
            {
                NewsService.Error != null ? P.Create(text: NewsService.Error) : Element.Null,
                NewsService.Loading ? P.Create(text: "Loading news…") : Element.Null,
                HStack.Create(
                    className: "flex-grow-1",
                    gap: 4,
                    children: new Children
                    {
                        VStack.Create(gap: 2, style: new Style
                        {
                            width = 942,
                            minWidth = 942,
                            flexShrink = 0
                        }, children: new Children
                        {
                            VScrollView.Create(
                                className: "flex-grow-1",
                                style: new Style { minHeight = 0, flexShrink = 1 },
                                children: entries),
                            entriesFooter
                        }),
                        ComplexContainer.Create(
                            className: "flex-grow-1",
                            content: VScrollView.Create(
                                key: selected?.Key ?? 0,
                                className: "flex-grow-1",
                                style: new Style
                                {
                                    minHeight = 0,
                                    marginTop = 24,
                                    marginBottom = 24
                                },
                                children: VStack.Create(
                                    gap: 3, style: new Style
                                    {
                                        width = 1500,
                                        alignSelf = UnityEngine.UIElements.Align.Center,
                                        paddingLeft = 80,
                                        paddingRight = 80,
                                        paddingTop = 40,
                                        paddingBottom = 40
                                    }, children: content)))
                    })
            });
        }

        private static DateTime StartOfWeek(DateTime date)
        {
            var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
            return date.AddDays(-daysSinceMonday);
        }

        private static DateTime GroupDate(DateTimeOffset publishedAt, DateTime currentWeek)
        {
            var date = publishedAt.LocalDateTime.Date;
            return date < currentWeek ? StartOfWeek(date) : date;
        }

        private static string DateHeading(DateTime groupDate, DateTime currentWeek)
        {
            var daysFromCurrentWeek = (groupDate - currentWeek).Days;
            return daysFromCurrentWeek switch
            {
                < -7 => I18N.Get($"{{0}} weeks ago|~{-daysFromCurrentWeek / 7}"),
                -7 => I18N.Get("1 week ago"),
                < 7 => groupDate.ToString("dddd"),
                _ => FormatPublicationDate(groupDate)
            };
        }

        private static string FormatPublicationDate(DateTime date) => date.ToString("MMMM d, yyyy");

        [SkipI18n]
        private static string ListPrefix(string list, int number) => list switch
        {
            "bullet" => "• ",
            "number" => $"{number}. ",
            _ => string.Empty
        };

        [RequiresManagedContext]
        private Element Entry(NewsArticle article, float outlineOpacity)
        {
            var unread = NewsService.IsUnread(article);
            return Div.Create(
                className: "mb-2",
                children: new Children
                {
                    HStack.Create(className: "p-3", gap: 3, children: new Children
                    {
                        NewsImage.Create(url: article.Image, width: 300, thumbnail: true),
                        VStack.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "justify-content-center",
                                unread ? "pt-3" : string.Empty
                            },
                            gap: 2,
                            children: new Children
                            {
                                H6.Create(text: SafeText(article.Title), skipI18N: true),
                                P.Create(
                                    className: new ClassName { "themed", "text-sea" },
                                    text: FormatPublicationDate(article.Date.LocalDateTime)),
                            })
                    }),
                    Square.Create(radius: 2, outline: true, style: new Style { opacity = outlineOpacity },
                                  className: new ClassName
                                  {
                                      "absolute-fill",
                                      "pointer-none",
                                      "news-post-outline"
                                  }),
                    unread
                        ? BadgeLabel.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "right-0",
                                "pointer-none"
                            },
                            style: new Style { marginRight = 10, top = -10 },
                            label: "New",
                            backgroundFill: true,
                            badge: SmallBadgeProps.Alert)
                        : Element.Null
                });
        }

        [RequiresManagedContext]
        [SkipI18n]
        private Element ArticleText(string text, int size, bool heading = false, bool centered = false, string colorClass = "text-azure") => Label.Create(
            className: new ClassName { "themed", colorClass },
            style: new Style
            {
                marginTop = heading ? 25 : 0,
                marginBottom = 18,
                unityTextAlign = centered ? UnityEngine.TextAnchor.UpperCenter : UnityEngine.TextAnchor.UpperLeft
            },
            text: $"<size={size}><line-height=145%><font-weight={(heading ? 700 : 400)}>{SafeText(text)}</font-weight></line-height></size>");

        [SkipI18n]
        private static string SafeText(string text) => (text ?? "").Replace("<", "‹").Replace(">", "›");

        private async void Select(NewsArticle article)
        {
            var version = ++selectionVersion;
            selected = article;
            body = null;
            SetLoading(true);
            SetError((RishString)null);
            try
            {
                var loaded = await NewsService.LoadArticle(article);
                if (!mounted || version != selectionVersion) return;
                body = loaded;
                SetLoading(false);
            }
            catch (Exception)
            {
                if (!mounted || version != selectionVersion) return;
                SetLoading(false);
                SetError((RishString)"This article could not be loaded. Please try again.");
            }

            NewsService.MarkRead(article);
        }

        private void RetryArticle()
        {
            if (selected != null) Select(selected);
        }

        private void OpenArticle()
        {
            if (selected != null) Application.OpenURL(selected.Url);
        }
    }

    [RishValueType]
    public struct NewsContentState
    {
        public bool loading;
        public RishString error;
    }
}