using Amazon.S3;
using Amazon.S3.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace BitCraft
{
    public static class StaticFileDeploy
    {
        public static string BucketName
        {
            get
            {
#if BITCRAFT_PRODUCTION
                return "bitcraft-production";
#elif BITCRAFT_STAGING
                return "bitcraft-staging";
#elif BITCRAFT_QA
                return "bitcraft-qa";
#else
                return "bitcraft-testing";
#endif
            }
        }

        private static IAmazonS3 _client;
        private static IAmazonS3 Client
        {
            get
            {
                if (_client == null)
                {
                    var accessKeyId = Environment.GetEnvironmentVariable("OBJ_STORE_ACCESS_KEY_ID");
                    var accessKeySecret = Environment.GetEnvironmentVariable("OBJ_STORE_ACCESS_KEY_SECRET");
                    var serviceURLOverride = Environment.GetEnvironmentVariable("OBJ_STORE_EXECUTABLES_SERVICE_URL");

                    var config = new AmazonS3Config();
                    config.ServiceURL = "https://sfo3.digitaloceanspaces.com"; // Default for Unity Cloud Builds

                    if (!string.IsNullOrWhiteSpace(serviceURLOverride))
                    {
                        config.ServiceURL = serviceURLOverride;
                    }

                    _client = new AmazonS3Client(accessKeyId, accessKeySecret, config);
                }
                return _client;
            }
        }

        // Used for Unity Cloud Builds.
        public static void UploadDirectory(string bucketName, string path, string prefix, UploadOptions options = new UploadOptions())
        {
            UploadDirectory(Client, bucketName, path, prefix, options);
        }

        // Used for TeamCity + Digital Ocean S3 Buckets
        // Supports separation of Addressable and Executables upload destinations.
        public static void UploadDirectory(IAmazonS3 client, string bucketName, string path, string prefix, UploadOptions options = new UploadOptions())
        {
            if (!Directory.Exists(path))
            {
                throw new ArgumentException($"UploadDirectory() : No such folder: '{path}'");
            }

            var files = Directory.GetFiles(path);
            foreach (var file in files)
            {
                var split = file.Split(Path.DirectorySeparatorChar);
                var filename = split[split.Length - 1];
                if (options.ShouldSkip != null && options.ShouldSkip(filename))
                {
                    continue;
                }
                var key = $"{prefix}/{filename}";
                if (options.CustomKey != null)
                {
                    key = options.CustomKey(key);
                }
                client.PutObject(new PutObjectRequest
                {
                    BucketName = bucketName,
                    Key = key,
                    CannedACL = new S3CannedACL("public-read"),
                    FilePath = file
                });
            }

            var directories = Directory.GetDirectories(path);
            foreach (var directory in directories)
            {
                var split = directory.Split(Path.DirectorySeparatorChar);
                var name = split[split.Length - 1];
                if (options.ShouldSkip != null && options.ShouldSkip(name))
                {
                    continue;
                }
                UploadDirectory(client, bucketName, directory, $"{prefix}/{name}", options);
            }
        }

        // https://bitcraft-builds-testing-executables.nyc3.digitaloceanspaces.com/BitCraft_Windows_60.zip
        // ArgumentException: Unable to set property CannedACL on type Amazon.S3.Transfer.TransferUtilityUploadRequest: Object of type 'System.String' cannot be converted to type 'Amazon.S3.S3CannedACL'.
        // This method will throw an exception if the request fails.
        public static string UploadFile(S3Config s3Config, string path, string prefix = "")
        {
            if (!File.Exists(path))
            {
                throw new ArgumentException($"UploadFile() : No such file: '{path}'");
            }

            var filename = Path.GetFileName(path);
            var key = string.IsNullOrWhiteSpace(prefix) ? filename : $"{prefix}/{filename}";

            IAmazonS3 client = s3Config.ToS3Client();

            client.UploadObjectFromFilePath(s3Config.BucketName, key, path, new Dictionary<string, object>() { { "CannedACL", new S3CannedACL("public-read") } });

            return s3Config.GenerateDownloadURL(key);
        }

        // https://www.codemzy.com/blog/digitalocean-spaces-lifecycle-rules
        public static void PutLifecycleConfiguration(S3Config s3Config, int days)
        {
            UnityEngine.Debug.Log($"StaticFileDeploy.PutLifecycleConfiguration() : Sending Request to {s3Config.ServiceURL} : {s3Config.BucketName} for {days} days");

            var client = s3Config.ToS3Client();

            var lifecycleResponse = client.PutLifecycleConfiguration(s3Config.BucketName, new LifecycleConfiguration()
            {
                Rules = new List<LifecycleRule>()
                {
                    new LifecycleRule()
                    {
                        Id = "autodelete_rule",
                        Expiration = new LifecycleRuleExpiration() { Days = days },
                        Status = LifecycleRuleStatus.Enabled,
                        Prefix = string.Empty, // Unlike AWS in DO this parameter is required
                    }
                }
            });

            UnityEngine.Debug.Log($"StaticFileDeploy.PutLifecycleConfiguration() : {(int) lifecycleResponse.HttpStatusCode} {lifecycleResponse.HttpStatusCode.ToString()}");
            UnityEngine.Debug.Log($"StaticFileDeploy.PutLifecycleConfiguration() : json: {JsonConvert.SerializeObject(lifecycleResponse)}");
        }
    }

    public struct UploadOptions
    {
        public Func<string, bool> ShouldSkip;
        public Func<string, string> CustomKey;
    }
}