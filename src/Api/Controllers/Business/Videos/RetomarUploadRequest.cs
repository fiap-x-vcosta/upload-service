namespace Api.Controllers.Business.Videos;

public sealed class RetomarUploadRequest
{
    public string? ContentType { get; set; }

    public long? TamanhoBytes { get; set; }
}
