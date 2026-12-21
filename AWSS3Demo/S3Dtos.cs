namespace AWSS3Demo
{
    public class CreateBucketDTO
    {
        public required string BucketName { get; set; }
    }
    public class CreateFolderDTO
    {
        public required string BucketName { get; set; }
        public required string FolderPath { get; set; }
    }
    public class UploadFileDTO
    {
        public required string BucketName { get; set; }
        public required string Key { get; set; }
        public required IFormFile File { get; set; }
        public IDictionary<string, string>? Metadata { get; set; }
    }
}
