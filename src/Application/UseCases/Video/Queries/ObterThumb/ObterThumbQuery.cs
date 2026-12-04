using MediatR;

namespace Application.UseCases.Video.Queries.ObterThumb;

public sealed record ObterThumbQuery(Guid UserId, Guid VideoId, string Tag) : IRequest<ObterThumbResult>;

public sealed record ObterThumbResult(Stream Content, string ContentType);
