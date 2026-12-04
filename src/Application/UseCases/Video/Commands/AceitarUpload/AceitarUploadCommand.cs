using MediatR;

namespace Application.UseCases.Video.Commands.AceitarUpload;

public sealed record AceitarUploadCommand(Guid UserId, Stream Content, string ContentType, long? ContentLength)
    : IRequest<AceitarUploadResult>;

public sealed record AceitarUploadResult(Guid VideoId);
