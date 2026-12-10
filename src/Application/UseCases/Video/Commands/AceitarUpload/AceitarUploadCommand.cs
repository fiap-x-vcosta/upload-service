using MediatR;

namespace Application.UseCases.Video.Commands.AceitarUpload;

public sealed record AceitarUploadCommand(
    Guid UserId,
    string NomeOriginal,
    Stream Content,
    string ContentType,
    long? ContentLength) : IRequest<AceitarUploadResult>;

public sealed record AceitarUploadResult(Guid VideoId);
