using Amazon.S3;
using Amazon.S3.Model;
using WorldMapClientCommon.Config;

namespace WorldMapClientCommon.Source.WorldMap.Uploaders;

public static class S3Uploader
{
    public static async Task UploadFileAsync(string filePath, string dirName, string bucketName,
        string serviceURL, string contentType)
    {
        var config = new AmazonS3Config
        {
            ServiceURL = serviceURL
        };

        var s3Client = new AmazonS3Client(AppSettings.Instance.AWSSettings.AccessKey,
            AppSettings.Instance.AWSSettings.SecretKey, config);

        var fileName = Path.GetFileName(filePath);
        var path = Path.Combine(dirName, fileName);

        var putRequest = new PutObjectRequest
        {
            BucketName = bucketName,
            Key = path,
            FilePath = filePath,
            ContentType = contentType,
            CannedACL = S3CannedACL.PublicRead
        };

        if (contentType == "image/svg+xml")
        {
            putRequest.Metadata.Add("Content-Disposition", "inline");
        }

        try
        {
            // await fileTransferUtility.UploadAsync(filePath, bucketName, path);
            var response = await s3Client.PutObjectAsync(putRequest);

            Console.WriteLine($"Successfully uploaded {fileName} to {bucketName + "/" + path}.");
        }
        catch (AmazonS3Exception e)
        {
            Console.WriteLine("AWS Error: " + e.Message);
        }
        catch (Exception e)
        {
            Console.WriteLine("Error: " + e.Message);
        }
    }

}