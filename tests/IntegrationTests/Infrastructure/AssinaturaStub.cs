using System.Collections.Concurrent;
using Application.Abstractions.Clients;
using Domain.Exceptions;

namespace IntegrationTests.Infrastructure;

public sealed class AssinaturaStub : IAssinaturaClient
{
    private readonly ConcurrentDictionary<Guid, LimitesPlano?> _limites = new();

    public void Definir(Guid userId, int maxUploadMbMes, int maxVideoMb) =>
        _limites[userId] = new LimitesPlano(maxUploadMbMes, maxVideoMb);

    public void Indisponibilizar(Guid userId) => _limites[userId] = null;

    public Task<LimitesPlano> ObterLimitesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(
            _limites.GetOrAdd(userId, new LimitesPlano(2048, 500))
            ?? throw new AssinaturaUnavailableException());
}
