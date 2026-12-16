using MediatR;

namespace Application.UseCases.Video.Commands.CriarSessaoUpload;

public sealed record CriarSessaoUploadCommand(
    Guid UserId,
    string? NomeOriginal,
    string? ContentType) : IRequest<CriarSessaoUploadResult>;

public sealed record CriarSessaoUploadResult(
    Guid VideoId,
    string UploadUrl,
    DateTimeOffset ExpiresAt);
