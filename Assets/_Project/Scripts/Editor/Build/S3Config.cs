using Amazon.S3;

namespace BitCraft
{
    // https://bitcraft-builds-testing-executables.nyc3.digitaloceanspaces.com
    // https://bitcraft-builds-testing-executables.nyc3.digitaloceanspaces.com/BitCraft-QA.exe.zip
    public class S3Config
    {
        public string AccessKeyId;
        public string AccessKeySecret;
        public string ServiceURL; // "https://nyc3.digitaloceanspaces.com" or "https://sfo3.digitaloceanspaces.com"
        public string BucketName; // "https://bitcraft-builds-testing-executables.nyc3.digitaloceanspaces.com"
        public string ServiceURLShort => ServiceURL.Replace($"https://", "").Trim('/'); // nyc3.digitaloceanspaces.com

        public static S3Config CreateForExecutableUploads()
        {
            return new S3Config()
            {
                AccessKeyId = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_EXECUTABLES_ACCESS_KEY_ID"),
                AccessKeySecret = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_EXECUTABLES_ACCESS_KEY_SECRET"),
                ServiceURL = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_EXECUTABLES_SERVICE_URL"),
                BucketName = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_EXECUTABLES_BUCKET_NAME"),
            };
        }

        public static S3Config CreateForAddressableUploads()
        {
            return new S3Config()
            {
                AccessKeyId = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_ADDRESSABLES_ACCESS_KEY_ID"),
                AccessKeySecret = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_ADDRESSABLES_ACCESS_KEY_SECRET"),
                ServiceURL = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_ADDRESSABLES_SERVICE_URL"),
                BucketName = TeamCityConfigs.GetFromEnvironmentVariableOrThrow("OBJ_STORE_ADDRESSABLES_BUCKET_NAME"),
            };
        }

        public IAmazonS3 ToS3Client()
        {
            var config = new AmazonS3Config();
            config.ServiceURL = ServiceURL; // Example : "https://nyc3.digitaloceanspaces.com"

            var client = new AmazonS3Client(AccessKeyId, AccessKeySecret, config);
            return client;
        }

        // https://bitcraft-builds-testing-executables.nyc3.digitaloceanspaces.com/BitCraft_Windows_60.zip
        public string GenerateDownloadURL(string key)
        {
            return $"https://{BucketName}.{ServiceURLShort}/{key}";
        }
    }
}