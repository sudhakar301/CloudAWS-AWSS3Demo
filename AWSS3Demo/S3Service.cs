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

        public async Task PutObjectAsync(string bucketName, string key, Stream inputStream, IDictionary<string, string> metadata, CancellationToken cancellationToken)
        {
            var putObjectRequest = new PutObjectRequest
            {
                BucketName = bucketName,
                Key = key,
                InputStream = inputStream                
            };
            if(metadata != null)
            {
                foreach (var kvp in metadata)
                {
                    putObjectRequest.Metadata.Add(kvp.Key, kvp.Value);
                }
            }
            await _s3Client.PutObjectAsync(putObjectRequest, cancellationToken);
            
        }

        public string CreatePresignedUrl(string bucketName, string key,string verb, int expiration)
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = bucketName,
                Key = key,
                Expires = DateTime.UtcNow.AddMinutes(expiration),
                Verb = verb switch
                {
                    "GET" => HttpVerb.GET,
                    "PUT" => HttpVerb.PUT,
                    "DELETE" => HttpVerb.DELETE,
                    _ => throw new ArgumentException("Invalid HTTP verb. Use 'GET', 'PUT', or 'DELETE'.")
                }
            };
            return _s3Client.GetPreSignedURL(request);
        }
    }
}
