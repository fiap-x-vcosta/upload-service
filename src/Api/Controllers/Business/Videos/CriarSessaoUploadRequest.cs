namespace Api.Controllers.Business.Videos;

public sealed class CriarSessaoUploadRequest
{
    public string? NomeOriginal { get; init; }

    public string? ContentType { get; init; }

    public long? TamanhoBytes { get; init; }
}
