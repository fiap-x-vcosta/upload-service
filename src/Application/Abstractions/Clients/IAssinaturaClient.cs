namespace Application.Abstractions.Clients;

public interface IAssinaturaClient
{
    Task<LimitesPlano> ObterLimitesAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed record LimitesPlano(int MaxUploadMbMes, int MaxVideoMb);
