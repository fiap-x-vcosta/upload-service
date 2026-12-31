using MediatR;

namespace Application.UseCases.Video.Commands.RetomarUpload;

public sealed record RetomarUploadCommand(
    Guid UserId,
    Guid VideoId,
    string? ContentType,
    long TamanhoBytes) : IRequest<RetomarUploadResult>;

public sealed record RetomarUploadResult(
    Guid VideoId,
    string UploadUrl,
    DateTimeOffset ExpiresAt);
