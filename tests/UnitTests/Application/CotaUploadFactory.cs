using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Application.Options;
using Application.Services;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Application;

internal static class CotaUploadFactory
{
    public static CotaUpload Criar(IVideoRepository videos, int maxUploadMbMes = 2048, int maxVideoMb = 500)
    {
        var assinatura = new Mock<IAssinaturaClient>();
        assinatura.Setup(a => a.ObterLimitesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LimitesPlano(maxUploadMbMes, maxVideoMb));
        return new CotaUpload(assinatura.Object, videos, Options.Create(new StorageOptions()));
    }

    public static Mock<IAppTransaction> ComTransacao(this Mock<IUnitOfWork> unitOfWork)
    {
        var transacao = new Mock<IAppTransaction>();
        unitOfWork.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(transacao.Object);
        return transacao;
    }
}
