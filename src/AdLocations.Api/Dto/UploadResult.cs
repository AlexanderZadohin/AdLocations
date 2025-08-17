namespace AdLocations.Api.Dto
{
    public sealed class UploadResult
    {
        public int Total { get; set; }
        public int Loaded { get; set; }
        public int Skipped { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}