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
}
