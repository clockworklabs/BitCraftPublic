using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Amazon.S3;
using Amazon.S3.Model;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace BitCraft
{
    [Serializable]
    public class PremiumIconEnvironmentConfig
    {
        public string serviceUrl;
        public string bucketName;
        public string folderPath;
        public string accessKeyId;
        public string accessKeySecret;
    }

    [Serializable]
    public class PremiumIconS3Credentials
    {
        public PremiumIconEnvironmentConfig production;
        public PremiumIconEnvironmentConfig staging;
    }

    public static class PremiumIconUploader
    {
        private const int MaxConcurrentUploads = 16;

        public static string CredentialsFilePath =>
            Path.Combine(Application.dataPath, "_Project/Scripts/Editor/Build/PremiumIconS3Credentials.json");

        public static PremiumIconS3Credentials LoadCredentials()
        {
            var json = File.ReadAllText(CredentialsFilePath);
            return JsonConvert.DeserializeObject<PremiumIconS3Credentials>(json);
        }

        public static string FindAssetPathForAddress(string address)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                return null;

            foreach (var group in settings.groups)
            {
                if (group == null)
                    continue;

                foreach (var entry in group.entries)
                {
                    if (entry.address == address)
                        return entry.AssetPath;
                }
            }

            return null;
        }

        private static string NormalizeFolderPath(string folderPath)
        {
            return string.IsNullOrWhiteSpace(folderPath) ? string.Empty : folderPath.Trim('/');
        }

        private static string BuildObjectKey(string folderPath, int collectibleId)
        {
            var normalized = NormalizeFolderPath(folderPath);
            return string.IsNullOrEmpty(normalized) ? $"{collectibleId}.png" : $"{normalized}/{collectibleId}.png";
        }

        private static HashSet<string> ListExistingObjectKeys(AmazonS3Client client, PremiumIconEnvironmentConfig envConfig)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var normalizedFolder = NormalizeFolderPath(envConfig.folderPath);
            var prefix = string.IsNullOrEmpty(normalizedFolder) ? string.Empty : $"{normalizedFolder}/";
            string marker = null;

            while (true)
            {
                var response = client.ListObjectsAsync(new ListObjectsRequest
                {
                    BucketName = envConfig.bucketName,
                    Prefix = prefix,
                    Marker = marker,
                    MaxKeys = 1000,
                }).GetAwaiter().GetResult();

                foreach (var s3Object in response.S3Objects)
                {
                    keys.Add(s3Object.Key);
                }

                if (!response.IsTruncated)
                {
                    break;
                }

                marker = response.NextMarker;
                if (!string.IsNullOrEmpty(marker))
                {
                    continue;
                }

                // Some S3-compatible services may omit NextMarker, so fall back to the last returned key.
                marker = response.S3Objects.LastOrDefault()?.Key;
                if (string.IsNullOrEmpty(marker))
                {
                    Debug.LogWarning("PremiumIconUploader: Listing was truncated but no marker could be resolved; stopping list early.");
                    break;
                }
            }

            return keys;
        }

        public static (int uploaded, int skipped, int failed) UploadIcons(
            IList<StaticData.Collectible> collectibles,
            PremiumIconEnvironmentConfig envConfig)
        {
            var s3Config = new AmazonS3Config { ServiceURL = envConfig.serviceUrl };
            using var client = new AmazonS3Client(envConfig.accessKeyId, envConfig.accessKeySecret, s3Config);

            var uniqueCollectibles = collectibles
                .Where(c => c != null)
                .GroupBy(c => c.id)
                .Select(g => g.First())
                .ToList();

            int uploaded = 0, skipped = 0, failed = 0;
            int processed = 0;
            var total = uniqueCollectibles.Count;
            var uploadQueue = new List<(StaticData.Collectible collectible, string fullPath, string objectKey)>(total);
            var queuedLogs = new ConcurrentQueue<(string message, bool isError)>();

            try
            {
                EditorUtility.DisplayProgressBar(
                    "Uploading Collectible Icons",
                    "Listing existing icons in bucket...",
                    0f);

                var existingObjectKeys = ListExistingObjectKeys(client, envConfig);
                Debug.Log($"PremiumIconUploader: Found {existingObjectKeys.Count} existing objects in '{envConfig.bucketName}/{NormalizeFolderPath(envConfig.folderPath)}'");

                for (int i = 0; i < total; i++)
                {
                    var collectible = uniqueCollectibles[i];
                    if (string.IsNullOrEmpty(collectible.iconAssetName))
                    {
                        skipped++;
                        processed++;
                        continue;
                    }

                    var assetPath = FindAssetPathForAddress($"Sprites/{collectible.iconAssetName}");
                    if (string.IsNullOrEmpty(assetPath))
                    {
                        Debug.LogWarning($"PremiumIconUploader: Could not find asset for address '{collectible.iconAssetName}' (collectible '{collectible.collectibleName}')");
                        failed++;
                        processed++;
                        continue;
                    }

                    var objectKey = BuildObjectKey(envConfig.folderPath, collectible.id);
                    if (existingObjectKeys.Contains(objectKey))
                    {
                        skipped++;
                        processed++;
                        continue;
                    }

                    uploadQueue.Add((collectible, Path.GetFullPath(assetPath), objectKey));
                }

                if (uploadQueue.Count == 0)
                {
                    return (uploaded, skipped, failed);
                }

                var semaphore = new SemaphoreSlim(MaxConcurrentUploads);
                try
                {
                    var uploadTasks = uploadQueue.Select(async job =>
                    {
                        await semaphore.WaitAsync().ConfigureAwait(false);
                        try
                        {
                            await client.PutObjectAsync(new PutObjectRequest
                            {
                                BucketName = envConfig.bucketName,
                                Key = job.objectKey,
                                ContentType = "image/png",
                                CannedACL = new S3CannedACL("public-read"),
                                FilePath = job.fullPath,
                            }).ConfigureAwait(false);
                            Interlocked.Increment(ref uploaded);
                        }
                        catch (Exception e)
                        {
                            Interlocked.Increment(ref failed);
                            queuedLogs.Enqueue(($"PremiumIconUploader: Failed to upload '{job.collectible.collectibleName}': {e.Message}", true));
                        }
                        finally
                        {
                            Interlocked.Increment(ref processed);
                            semaphore.Release();
                        }
                    }).ToList();

                    EditorUtility.DisplayProgressBar(
                        "Uploading Collectible Icons",
                        $"{processed}/{total} processed (max {MaxConcurrentUploads} concurrent)",
                        total == 0 ? 1f : (float)processed / total);

                    var allUploadsTask = Task.WhenAll(uploadTasks);
                    while (!allUploadsTask.Wait(100))
                    {
                        var completed = Volatile.Read(ref processed);
                        EditorUtility.DisplayProgressBar(
                            "Uploading Collectible Icons",
                            $"{completed}/{total} processed (max {MaxConcurrentUploads} concurrent)",
                            total == 0 ? 1f : (float)completed / total);
                    }

                    var finalCompleted = Volatile.Read(ref processed);
                    EditorUtility.DisplayProgressBar(
                        "Uploading Collectible Icons",
                        $"{finalCompleted}/{total} processed (max {MaxConcurrentUploads} concurrent)",
                        total == 0 ? 1f : (float)finalCompleted / total);

                    allUploadsTask.GetAwaiter().GetResult();
                }
                finally
                {
                    semaphore.Dispose();
                }

                while (queuedLogs.TryDequeue(out var log))
                {
                    if (log.isError)
                    {
                        Debug.LogError(log.message);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return (uploaded, skipped, failed);
        }
    }
}