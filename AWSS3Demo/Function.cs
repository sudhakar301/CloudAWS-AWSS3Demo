    using System.Net;
    using Amazon.Lambda.Core;
    using Amazon.Lambda.S3Events;
    using Amazon.S3;
    using Amazon.S3.Model;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace AWSS3Demo;

public class Function
{
    private readonly IAmazonS3 _s3;

    public Function() : this(new AmazonS3Client()) { }

    public Function(IAmazonS3 s3) => _s3 = s3; // for unit tests

    public async Task FunctionHandler(S3Event s3Event, ILambdaContext context)
    {
        foreach (var record in s3Event.Records)
        {
            string bucket = record.S3.Bucket.Name;
            // Keys arrive URL-encoded (e.g. spaces become '+')
            string key = WebUtility.UrlDecode(record.S3.Object.Key);

            // Guard against processing our own output
            if (!key.StartsWith("sudhakar/")) continue;

            context.Logger.LogInformation($"Processing s3://{bucket}/{key}");

            using var response = await _s3.GetObjectAsync(bucket, key);
            using var reader = new StreamReader(response.ResponseStream);
            string content = await reader.ReadToEndAsync();

            await _s3.PutObjectAsync(new PutObjectRequest
            {
                BucketName = bucket,
                Key = "processed/" + key["sudhakar/".Length..],
                ContentBody = content.ToUpperInvariant(),
                ContentType = "text/plain"
            });
        }
    }
}

