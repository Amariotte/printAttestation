namespace print_attestation.Dtos.Response
{
    public class FileDownloadLinkDto
    {
        public string? DownloadUrl { get; set; }
        public string? FileName { get; set; }
        public string? Message { get; set; }
        public bool Success { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
