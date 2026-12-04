using MediatR;

namespace Application.UseCases.Video.Queries.ObterThumb;

public sealed record ObterThumbQuery(Guid UserId, Guid VideoId, int Index) : IRequest<ObterThumbResult>;

public sealed record ObterThumbResult(Stream Content, string ContentType);
