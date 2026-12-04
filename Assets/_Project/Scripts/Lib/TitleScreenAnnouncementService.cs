using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BitCraft;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

public static class TitleScreenAnnouncementService
{
    private const int PollIntervalMilliseconds = 30_000;

    public enum AnnouncementKind
    {
        Info,
        Critical,
    }

    public struct AnnouncementEntry
    {
        public AnnouncementKind Kind;
        public string Title;
        public string Description;
        public long UpdatedAtMicroseconds;
    }

    private static AnnouncementRecord[] CachedAnnouncements { get; set; } = Array.Empty<AnnouncementRecord>();
    private static bool IsLoaded { get; set; }
    private static SemaphoreSlim RefreshLock { get; } = new(1, 1);
    private static CancellationTokenSource PollingCancellationTokenSource { get; set; }
    private static Task PollingTask { get; set; }
    private static event Action AnnouncementsChanged;

    public static event Action OnAnnouncementsChanged
    {
        add
        {
            AnnouncementsChanged += value;
        }
        remove
        {
            AnnouncementsChanged -= value;
            if (AnnouncementsChanged == null)
            {
                StopPolling();
            }
        }
    }

    public static async Task<bool> EnsureLoadedAsync()
    {
        EnsurePollingStarted();
        if (IsLoaded)
        {
            return true;
        }

        return await RefreshAnnouncementsAsync(forceRefresh: false, CancellationToken.None);
    }

    /// <summary>
    /// Drops the cached announcements and fetches them again from the current
    /// <see cref="Config.TitleScreenAnnouncementsUrl"/>. Used when the active server changes.
    /// </summary>
    public static async Task<bool> ReloadAsync()
    {
        IsLoaded = false;
        CachedAnnouncements = Array.Empty<AnnouncementRecord>();
        return await RefreshAnnouncementsAsync(forceRefresh: true, CancellationToken.None);
    }

    public static AnnouncementEntry[] GetAnnouncements(string languageCode, bool showCriticalOnly)
    {
        var normalizedLang = NormalizeLanguage(languageCode);
        return CachedAnnouncements
            .Where(announcement => !showCriticalOnly || announcement.Kind == AnnouncementKind.Critical)
            .Select(announcement =>
            {
                announcement.Translations.TryGetValue(normalizedLang, out var translation);
                return new AnnouncementEntry
                {
                    Kind = announcement.Kind,
                    Title = translation?.Title ?? announcement.TitleEn,
                    Description = translation?.Description ?? announcement.DescriptionEn,
                    UpdatedAtMicroseconds = announcement.UpdatedAtMicroseconds,
                };
            })
            .ToArray();
    }

    public static void Disconnect()
    {
        if (AnnouncementsChanged == null)
        {
            StopPolling();
        }
    }

    private static void EnsurePollingStarted()
    {
        var url = Config.TitleScreenAnnouncementsUrl?.Trim();
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        if (PollingTask != null && !PollingTask.IsCompleted)
        {
            return;
        }

        var cancellationTokenSource = new CancellationTokenSource();
        PollingCancellationTokenSource = cancellationTokenSource;
        PollingTask = PollAnnouncementsLoopAsync(cancellationTokenSource.Token);
    }

    private static void StopPolling()
    {
        var cancellationTokenSource = PollingCancellationTokenSource;
        PollingCancellationTokenSource = null;
        PollingTask = null;

        if (cancellationTokenSource == null)
        {
            return;
        }

        cancellationTokenSource.Cancel();
        cancellationTokenSource.Dispose();
    }

    private static async Task PollAnnouncementsLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(PollIntervalMilliseconds, cancellationToken);
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                await RefreshAnnouncementsAsync(forceRefresh: true, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static async Task<bool> RefreshAnnouncementsAsync(bool forceRefresh, CancellationToken cancellationToken)
    {
        await RefreshLock.WaitAsync(cancellationToken);
        try
        {
            if (!forceRefresh && IsLoaded)
            {
                return true;
            }

            var url = Config.TitleScreenAnnouncementsUrl?.Trim();
            if (string.IsNullOrWhiteSpace(url))
            {
                Debug.LogError("TitleScreenAnnouncementService: Config.TitleScreenAnnouncementsUrl is not set");
                return false;
            }

            using var request = UnityWebRequest.Get(url);
            await SendWebRequestAsync(request, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return false;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"TitleScreenAnnouncementService: {request.error}");
                return false;
            }

            var response = JsonConvert.DeserializeObject<TitleScreenAnnouncementsResponseDto>(request.downloadHandler.text);
            if (response == null)
            {
                Debug.LogError("TitleScreenAnnouncementService: Unable to parse announcement JSON");
                return false;
            }

            var nextAnnouncements = (response.Announcements ?? new List<TitleScreenAnnouncementDto>())
                .Select(NormalizeAnnouncement)
                .OrderBy(announcement => announcement.Kind == AnnouncementKind.Critical ? 0 : 1)
                .ThenByDescending(announcement => announcement.UpdatedAtMicroseconds)
                .ToArray();

            var shouldNotify = !IsLoaded || !AreAnnouncementsEqual(CachedAnnouncements, nextAnnouncements);
            CachedAnnouncements = nextAnnouncements;
            IsLoaded = true;
            if (shouldNotify)
            {
                AnnouncementsChanged?.Invoke();
            }
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            return false;
        }
        finally
        {
            RefreshLock.Release();
        }
    }

    private static async Task SendWebRequestAsync(UnityWebRequest request, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var operation = request.SendWebRequest();
        operation.completed += _ => completion.TrySetResult(true);
        if (operation.isDone)
        {
            completion.TrySetResult(true);
        }
        await completion.Task;
    }

    private static AnnouncementRecord NormalizeAnnouncement(TitleScreenAnnouncementDto announcement)
    {
        var translations = new Dictionary<string, AnnouncementTranslation>(StringComparer.Ordinal);
        foreach (var entry in announcement.Translations ?? new Dictionary<string, TitleScreenAnnouncementTranslationDto>())
        {
            var lang = NormalizeLanguage(string.IsNullOrWhiteSpace(entry.Value?.Lang) ? entry.Key : entry.Value.Lang);
            if (lang.Length == 0 || entry.Value == null)
            {
                continue;
            }

            translations[lang] = new AnnouncementTranslation
            {
                Title = (entry.Value.Title ?? string.Empty).Trim(),
                Description = (entry.Value.Description ?? string.Empty).Trim(),
            };
        }

        return new AnnouncementRecord
        {
            Kind = ParseKind(announcement.Kind),
            TitleEn = (announcement.TitleEn ?? string.Empty).Trim(),
            DescriptionEn = (announcement.DescriptionEn ?? string.Empty).Trim(),
            UpdatedAtMicroseconds = announcement.UpdatedAt,
            Translations = translations,
        };
    }

    private static AnnouncementKind ParseKind(string? rawKind)
    {
        return Enum.TryParse<AnnouncementKind>(rawKind, ignoreCase: true, out var kind)
            ? kind
            : AnnouncementKind.Info;
    }

    private static bool AreAnnouncementsEqual(
        IReadOnlyList<AnnouncementRecord> currentAnnouncements,
        IReadOnlyList<AnnouncementRecord> nextAnnouncements)
    {
        if (ReferenceEquals(currentAnnouncements, nextAnnouncements))
        {
            return true;
        }

        if (currentAnnouncements.Count != nextAnnouncements.Count)
        {
            return false;
        }

        for (var i = 0; i < currentAnnouncements.Count; i++)
        {
            if (!AreAnnouncementsEqual(currentAnnouncements[i], nextAnnouncements[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool AreAnnouncementsEqual(AnnouncementRecord current, AnnouncementRecord next)
    {
        if (current.Kind != next.Kind
            || current.UpdatedAtMicroseconds != next.UpdatedAtMicroseconds
            || !string.Equals(current.TitleEn, next.TitleEn, StringComparison.Ordinal)
            || !string.Equals(current.DescriptionEn, next.DescriptionEn, StringComparison.Ordinal)
            || current.Translations.Count != next.Translations.Count)
        {
            return false;
        }

        foreach (var entry in current.Translations)
        {
            if (!next.Translations.TryGetValue(entry.Key, out var nextTranslation))
            {
                return false;
            }

            if (!AreAnnouncementsEqual(entry.Value, nextTranslation))
            {
                return false;
            }
        }

        return true;
    }

    private static bool AreAnnouncementsEqual(AnnouncementTranslation current, AnnouncementTranslation next)
    {
        return string.Equals(current.Title, next.Title, StringComparison.Ordinal)
            && string.Equals(current.Description, next.Description, StringComparison.Ordinal);
    }

    private static string NormalizeLanguage(string? languageCode)
    {
        return string.IsNullOrWhiteSpace(languageCode)
            ? "en"
            : languageCode.Trim().ToLowerInvariant();
    }

    private sealed class AnnouncementRecord
    {
        public AnnouncementKind Kind;
        public string TitleEn;
        public string DescriptionEn;
        public long UpdatedAtMicroseconds;
        public Dictionary<string, AnnouncementTranslation> Translations;
    }

    private sealed class AnnouncementTranslation
    {
        public string Title;
        public string Description;
    }

    private sealed class TitleScreenAnnouncementsResponseDto
    {
        [JsonProperty("announcements")]
        public List<TitleScreenAnnouncementDto> Announcements { get; set; } = new();
    }

    private sealed class TitleScreenAnnouncementDto
    {
        [JsonProperty("kind")]
        public string Kind { get; set; } = string.Empty;

        [JsonProperty("titleEn")]
        public string TitleEn { get; set; } = string.Empty;

        [JsonProperty("descriptionEn")]
        public string DescriptionEn { get; set; } = string.Empty;

        [JsonProperty("updatedAt")]
        public long UpdatedAt { get; set; }

        [JsonProperty("translations")]
        public Dictionary<string, TitleScreenAnnouncementTranslationDto> Translations { get; set; } = new();
    }

    private sealed class TitleScreenAnnouncementTranslationDto
    {
        [JsonProperty("lang")]
        public string Lang { get; set; } = string.Empty;

        [JsonProperty("title")]
        public string Title { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;
    }
}