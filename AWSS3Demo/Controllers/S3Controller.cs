using Amazon.Runtime.Internal.Util;
using Amazon.SQS;
using Microsoft.AspNetCore.Mvc;
using S3Consumer.Services;
using System.Text.Json;

namespace AWSS3Demo.Controllers
{
    [ApiController]
    [Route("api/s3")]
    public class S3Controller : Controller
    {
      private readonly S3Service _s3Service;
        private readonly IAmazonSQS _sqs;
        private readonly IConfiguration _config;
        private readonly EmailService _emailService;
        private readonly ILogger<S3Controller> _logger;
        public S3Controller(S3Service s3Service, IAmazonSQS sqs,EmailService emailService, IConfiguration config,ILogger<S3Controller> logger)
        {
            _s3Service = s3Service;
            _sqs = sqs;
            _config = config;
            _emailService = emailService;
            _logger = logger;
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

        [HttpPost("upload-SQS-csv")]
        public async Task<IActionResult> UploadCSVForSQS([FromForm] UploadFileDTO uploadDto, CancellationToken cancellationToken)
        {
            if (uploadDto.File.Length == 0)
                return BadRequest("The file is empty");

            var name = Path.GetFileName(uploadDto.File.FileName);
            if (!name.EndsWith(".csv", StringComparison.Ordinal))
                return BadRequest("Only .csv files are allowed");
            var BucketName = "newbucket-sriprayas";
            var key = $"sudhakar/{name}";

            await using var stream = uploadDto.File.OpenReadStream();
            await _s3Service.PutObjectAsync(BucketName, key, stream, uploadDto.Metadata ?? new Dictionary<string, string>(), cancellationToken);

        
            var evt = new Dictionary<string, object>
            {
                ["source"] = "aws.s3",
                ["detail-type"] = "Object Created",
                ["detail"] = new
                {
                    bucket = new { name = "newbucket-sriprayas" },
                    @object = new { key, sequencer = Guid.NewGuid().ToString("N") }
                }
            };
            await _sqs.SendMessageAsync(_config["Sqs:QueueUrl"], JsonSerializer.Serialize(evt), cancellationToken);
            await _emailService.SendAsync("Published File", $"{key} was uploaded andpublished successfully.", cancellationToken);
            _logger.LogInformation("Published {Key}", key);
            return Ok($"Uploaded and queued {key}");
        }
    }
}
