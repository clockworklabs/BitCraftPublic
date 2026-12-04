using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace BitCraft.UI.Randy
{
    internal static class NewsService
    {
        public const string Url = "https://bitcraftonline.com/news";
        private const string ReadKey = "News.LastReadArticle";

        public static event Action Changed;
        public static IReadOnlyList<NewsArticle> Articles { get; private set; } = Array.Empty<NewsArticle>();
        public static bool Loading { get; private set; }
        public static string Error { get; private set; }
        public static int UnreadCount => Articles.Count(IsUnread);
        public static bool HasUnread => UnreadCount > 0;
        public static bool IsUnread(NewsArticle article) =>
            PlayerPrefs.GetInt("News.Read." + article.Id, 0) == 0 && PlayerPrefs.GetString(ReadKey) != article.Id;

        public static async void Refresh(bool force = false)
        {
            if (Loading || (!force && Articles.Count > 0)) return;
            Loading = true;
            Error = null;
            Changed?.Invoke();
            try
            {
                Articles = ParseFeed(await Download(Url));

            }
            catch (Exception)
            {
                Error = "News could not be loaded. Please try again.";
            }
            finally
            {
                Loading = false;
                Changed?.Invoke();
            }
        }

        public static void MarkRead(NewsArticle article)
        {
            if (!Articles.Any(a => a.Id == article.Id)) return;
            MarkArticlesRead(new[] { article });
        }

        public static void MarkAllRead() => MarkArticlesRead(Articles);

        private static void MarkArticlesRead(IEnumerable<NewsArticle> articles)
        {
            var changed = false;
            foreach (var article in articles)
            {
                if (!IsUnread(article)) continue;
                PlayerPrefs.SetInt("News.Read." + article.Id, 1);
                changed = true;
            }

            if (!changed) return;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        internal static JObject PageData(string html)
        {
            var match = Regex.Match(html, "<script\\b[^>]*\\bid=[\"']__NEXT_DATA__[\"'][^>]*>(.*?)</script>",
                RegexOptions.Singleline, TimeSpan.FromSeconds(2));
            if (!match.Success) throw new FormatException("Missing news data.");
            return JObject.Parse(match.Groups[1].Value)["props"]?["pageProps"] as JObject
                ?? throw new FormatException("Missing page data.");
        }

        internal static List<NewsArticle> ParseFeed(string html)
        {
            var posts = PageData(html)["posts"] as JArray ?? throw new FormatException("Missing posts.");
            var articles = new List<NewsArticle>();
            foreach (var post in posts)
            {
                var slug = (string)post["slug"]?["current"];
                var id = (string)post["_id"];
                var title = (string)post["title"];
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title) ||
                    string.IsNullOrWhiteSpace(slug) || !Regex.IsMatch(slug, "^[a-zA-Z0-9_-]+$")) continue;
                if (!DateTimeOffset.TryParse((string)post["publishedAt"], CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out var date)) continue;
                articles.Add(new NewsArticle
                {
                    Id = id,
                    Title = title,
                    Url = Url + "/" + slug,
                    Date = date,
                    Author = (string)post["author"]?["name"] ?? "Clockwork Labs",
                    Image = (string)post["mainImage"]
                });
            }
            if (articles.Count == 0) throw new FormatException("No news articles.");
            return articles.OrderByDescending(a => a.Date).GroupBy(a => a.Id).Select(g => g.First()).Take(10).ToList();
        }

        public static async Task<JArray> LoadArticle(NewsArticle article)
        {
            if (article.Body != null) return article.Body;
            var post = PageData(await Download(article.Url))["post"];
            if ((string)post?["_id"] != article.Id || post?["body"] is not JArray body ||
                !body.OfType<JObject>().Any(block => (string)block["_type"] switch
                {
                    "block" => true,
                    "image" => TryGetImageUri(BodyImageUrl(block, article.Image), out _),
                    _ => false
                })) throw new FormatException("Missing article body.");
            article.Body = body;
            return body;
        }

        private static async Task<string> Download(string url)
        {
            using var request = UnityWebRequest.Get(url);
            request.timeout = 20;
            await Send(request);
            if (request.result != UnityWebRequest.Result.Success) throw new InvalidOperationException("News request failed.");
            return request.downloadHandler.text;
        }

        internal static string ImageUrl(string source, int width)
        {
            if (!TryGetImageUri(source, out var uri)) return null;
            return uri.GetLeftPart(UriPartial.Path) + "?w=" + Math.Max(1, Math.Min(width, 1600)) + "&fit=max&fm=jpg&q=85";
        }

        private static bool TryGetImageUri(string source, out Uri uri) =>
            Uri.TryCreate(source, UriKind.Absolute, out uri) && uri.Scheme == "https" && uri.Host == "cdn.sanity.io";

        internal static string BodyImageUrl(JToken block, string mainImage)
        {
            var asset = block["asset"] as JObject;
            var reference = (string)asset?["_ref"];
            if (reference == null) return (string)asset?["url"];
            var match = Regex.Match(reference, "^image-([a-f0-9]+)-(\\d+x\\d+)-(png|jpg|jpeg|webp|gif)$");
            if (!match.Success || !TryGetImageUri(mainImage, out var uri)) return null;
            var slash = uri.AbsolutePath.LastIndexOf('/');
            return uri.GetLeftPart(UriPartial.Authority) + uri.AbsolutePath.Substring(0, slash + 1) +
                match.Groups[1].Value + "-" + match.Groups[2].Value + "." + match.Groups[3].Value;
        }
        internal static Task Send(UnityWebRequest request)
        {
            var completion = new TaskCompletionSource<bool>();
            var operation = request.SendWebRequest();
            if (operation.isDone) completion.TrySetResult(true);
            else operation.completed += _ => completion.TrySetResult(true);
            return completion.Task;
        }
    }

    internal sealed class NewsArticle
    {
        public string Id, Title, Author, Url, Image;
        public DateTimeOffset Date;
        public JArray Body;
        public ulong Key
        {
            get
            {
                ulong hash = 14695981039346656037UL;
                foreach (var c in Id) hash = unchecked((hash ^ c) * 1099511628211UL);
                return hash;
            }
        }
    }
}