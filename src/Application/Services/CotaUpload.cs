using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Application.Options;
using Domain.Exceptions;
using Domain.Services;
using Microsoft.Extensions.Options;

namespace Application.Services;

public sealed class CotaUpload(
    IAssinaturaClient assinatura,
    IVideoRepository videos,
    IOptions<StorageOptions> storageOptions)
{
    private const long BytesPorMb = 1024 * 1024;

    public async Task<LimitesPlano> ValidarTamanhoDoVideoAsync(
        Guid userId,
        long tamanhoBytes,
        CancellationToken cancellationToken)
    {
        var limites = await assinatura.ObterLimitesAsync(userId, cancellationToken);
        var maximoBytes = Math.Min(limites.MaxVideoMb * BytesPorMb, storageOptions.Value.MaxUploadBytes);
        if (tamanhoBytes > maximoBytes)
        {
            throw new LimitePlanoExcedidoException(
                $"O vídeo excede o tamanho máximo de {maximoBytes / BytesPorMb} MB por vídeo do seu plano.");
        }

        return limites;
    }

    public async Task ValidarVolumeMensalAsync(
        Domain.Entities.Video video,
        long tamanhoBytes,
        LimitesPlano limites,
        CancellationToken cancellationToken)
    {
        await videos.BloquearUsoDoUsuarioAsync(video.UserId, cancellationToken);

        var mes = MesCalendario.InicioUtc(video.CriadoEm);
        var usado = await videos.SomarUsoDoMesAsync(video.UserId, mes, video.Id, cancellationToken);
        var disponivel = (limites.MaxUploadMbMes * BytesPorMb) - usado;
        if (tamanhoBytes > disponivel)
        {
            throw new LimitePlanoExcedidoException(
                $"O envio ultrapassa o volume mensal de {limites.MaxUploadMbMes} MB do seu plano. "
                + $"Disponível: {Math.Max(0, disponivel) / BytesPorMb} MB.");
        }
    }
}
