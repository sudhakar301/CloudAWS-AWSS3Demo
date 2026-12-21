using Amazon.S3;
using Amazon.S3.Model;

namespace AWSS3Demo
{
    public class S3Service
    {
       private readonly IAmazonS3 _s3Client;
        public S3Service(IAmazonS3 s3Client)
        {
            _s3Client = s3Client;
        }
        public async Task CreateBucketAsync(string bucketName, CancellationToken cancellationToken = default)
        {
            var putBucketRequest = new PutBucketRequest
            {
                BucketName = bucketName,
                UseClientRegion = true

            };
            await _s3Client.PutBucketAsync(putBucketRequest);
        }
        public async Task CreateFolderAsync(string bucketName, string folderPath, CancellationToken cancellationToken)
        {
            var key = folderPath.Trim('/').Replace("\\", "/") + "/";
            var putObjectRequest = new PutObjectRequest
            {
                BucketName = bucketName,
                Key = key,
                ContentBody = string.Empty
            };
            await _s3Client.PutObjectAsync(putObjectRequest, cancellationToken);
        }
    }
}
