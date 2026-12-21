using Microsoft.AspNetCore.Mvc;

namespace AWSS3Demo.Controllers
{
    [ApiController]
    [Route("api/s3")]
    public class S3Controller : Controller
    {
      private readonly S3Service _s3Service;
        public S3Controller(S3Service s3Service)
        {
            _s3Service = s3Service;
        }
        [HttpPost("create-bucket")]
        public async Task<IActionResult> CreateBucket([FromBody] CreateBucketDTO createDto, CancellationToken cancellationToken)
        {
            await _s3Service.CreateBucketAsync(createDto.BucketName, cancellationToken);
            return Ok($"Bucket '{createDto.BucketName}' created successfully.");
        }

        [HttpPost("create-folder")]
        public async Task<IActionResult> CreateFolder([FromBody] CreateFolderDTO createDto, CancellationToken cancellationToken)
        {
            await _s3Service.CreateFolderAsync(createDto.BucketName, createDto.FolderPath, cancellationToken);
            return Ok($"Folder '{createDto.FolderPath}' created successfully in bucket '{createDto.BucketName}'.");
        }
        [HttpPost("upload-file")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadFile([FromForm] UploadFileDTO uploadDto, CancellationToken cancellationToken)
        {
            using var stream = uploadDto.File.OpenReadStream();
            await _s3Service.PutObjectAsync(uploadDto.BucketName, uploadDto.Key, stream, uploadDto.Metadata ?? new Dictionary<string, string>(), cancellationToken);
            return Ok($"File '{uploadDto.Key}' uploaded successfully to bucket '{uploadDto.BucketName}'.");
        }

        [HttpPost("generate-presigned-url")]
        public IActionResult GeneratePresignedUrl([FromBody] PresignedUrlDTO presignedDto)
        {
            var url = _s3Service.CreatePresignedUrl(presignedDto.BucketName, presignedDto.Key, presignedDto.Verb, presignedDto.Expiration);
            return Ok(new { Url = url ,presignedDto.Verb});
        }
    }
}
