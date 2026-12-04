namespace Application.Abstractions.Clients;

public interface IProcessamentoCancelClient
{
    Task SolicitarCancelamentoAsync(Guid videoId, Guid userId, CancellationToken cancellationToken = default);
}
