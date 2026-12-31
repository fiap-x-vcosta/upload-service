using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Application.Options;
using Application.Services;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Application;

public sealed class CotaUploadTests
{
    private const long Mb = 1024 * 1024;

    [Theory]
    [InlineData(500, 500 * Mb)]
    [InlineData(4096, 1024 * Mb)]
    public async Task ValidarTamanhoDoVideo_AceitaAteOMaximo(int maxVideoMb, long maximoBytes)
    {
        var cota = CotaUploadFactory.Criar(Mock.Of<IVideoRepository>(), maxVideoMb: maxVideoMb);

        var limites = await cota.ValidarTamanhoDoVideoAsync(Guid.NewGuid(), maximoBytes, CancellationToken.None);
        var ex = await Assert.ThrowsAsync<LimitePlanoExcedidoException>(() =>
            cota.ValidarTamanhoDoVideoAsync(Guid.NewGuid(), maximoBytes + 1, CancellationToken.None));

        Assert.Equal(maxVideoMb, limites.MaxVideoMb);
        Assert.Equal(
            $"O vídeo excede o tamanho máximo de {maximoBytes / Mb} MB por vídeo do seu plano.",
            ex.Message);
    }

    [Fact]
    public async Task ValidarTamanhoDoVideo_AssinaturaIndisponivel_Propaga()
    {
        var assinatura = new Mock<IAssinaturaClient>();
        assinatura.Setup(a => a.ObterLimitesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AssinaturaUnavailableException());
        var cota = new CotaUpload(
            assinatura.Object,
            Mock.Of<IVideoRepository>(),
            Options.Create(new StorageOptions()));

        await Assert.ThrowsAsync<AssinaturaUnavailableException>(() =>
            cota.ValidarTamanhoDoVideoAsync(Guid.NewGuid(), 1, CancellationToken.None));
    }

    [Fact]
    public async Task ValidarVolumeMensal_NoLimite_AceitaEBloqueiaAntesDeSomar()
    {
        var chamadas = new List<string>();
        var video = Video.Criar(Guid.NewGuid(), "a.mp4", 4 * Mb);
        var videos = CriarVideos(video, 6 * Mb, chamadas);
        var cota = CotaUploadFactory.Criar(videos.Object);

        await cota.ValidarVolumeMensalAsync(video, 4 * Mb, new LimitesPlano(10, 500), CancellationToken.None);

        Assert.Equal(["bloquear", "somar"], chamadas);
    }

    [Theory]
    [InlineData(6, 4)]
    [InlineData(12, 0)]
    public async Task ValidarVolumeMensal_AcimaDoLimite_Lanca(int usadoMb, int disponivelMb)
    {
        var video = Video.Criar(Guid.NewGuid(), "a.mp4", 1);
        var videos = CriarVideos(video, usadoMb * Mb, []);
        var cota = CotaUploadFactory.Criar(videos.Object);

        var ex = await Assert.ThrowsAsync<LimitePlanoExcedidoException>(() => cota.ValidarVolumeMensalAsync(
            video,
            (disponivelMb * Mb) + 1,
            new LimitesPlano(10, 500),
            CancellationToken.None));

        Assert.Equal(
            $"O envio ultrapassa o volume mensal de 10 MB do seu plano. Disponível: {disponivelMb} MB.",
            ex.Message);
    }

    private static Mock<IVideoRepository> CriarVideos(Video video, long usadoBytes, List<string> chamadas)
    {
        var mes = new DateTime(video.CriadoEm.Year, video.CriadoEm.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.BloquearUsoDoUsuarioAsync(video.UserId, It.IsAny<CancellationToken>()))
            .Callback(() => chamadas.Add("bloquear"))
            .Returns(Task.CompletedTask);
        videos.Setup(v => v.SomarUsoDoMesAsync(video.UserId, mes, video.Id, It.IsAny<CancellationToken>()))
            .Callback(() => chamadas.Add("somar"))
            .ReturnsAsync(usadoBytes);
        return videos;
    }
}
