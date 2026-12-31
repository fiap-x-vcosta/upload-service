using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.CriarSessaoUpload;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace UnitTests.Application;

public sealed class CriarSessaoUploadCommandHandlerTests
{
    [Fact]
    public async Task Handle_PersisteSessaoEDevolveUrlAssinada()
    {
        var videos = new Mock<IVideoRepository>();
        var storage = new Mock<IObjectStorage>();
        var uow = new Mock<IUnitOfWork>();
        var transacao = uow.ComTransacao();
        Video? added = null;
        videos.Setup(v => v.AddAsync(It.IsAny<Video>(), It.IsAny<CancellationToken>()))
            .Callback<Video, CancellationToken>((video, _) => added = video)
            .Returns(Task.CompletedTask);
        storage.Setup(s => s.CreateSignedWriteUrlAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<long>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://storage.example/signed-put");

        var handler = new CriarSessaoUploadCommandHandler(
            videos.Object,
            storage.Object,
            uow.Object,
            CotaUploadFactory.Criar(videos.Object),
            Options.Create(new StorageOptions { SignedWriteUrlMinutes = 15 }),
            NullLogger<CriarSessaoUploadCommandHandler>.Instance);

        var result = await handler.Handle(
            new CriarSessaoUploadCommand(Guid.NewGuid(), "sample.mp4", "video/mp4", 2048),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result.VideoId);
        Assert.Equal("https://storage.example/signed-put", result.UploadUrl);
        Assert.True(result.ExpiresAt > DateTimeOffset.UtcNow);
        Assert.NotNull(added);
        Assert.Equal(StatusVideo.AguardandoUpload, added.Status);
        Assert.Equal("sample.mp4", added.NomeOriginal);
        Assert.Equal(2048, added.TamanhoDeclaradoBytes);
        storage.Verify(s => s.CreateSignedWriteUrlAsync(
            It.IsAny<string>(),
            added.ObjectKeyOriginal,
            "video/mp4",
            2048,
            It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(s => s.UploadAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<Stream>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        transacao.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_VolumeMensalExcedido_NaoPersiste()
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.SomarUsoDoMesAsync(
                It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1024 * 1024);
        var uow = new Mock<IUnitOfWork>();
        var transacao = uow.ComTransacao();
        var handler = new CriarSessaoUploadCommandHandler(
            videos.Object,
            Mock.Of<IObjectStorage>(),
            uow.Object,
            CotaUploadFactory.Criar(videos.Object, maxUploadMbMes: 1),
            Options.Create(new StorageOptions()),
            NullLogger<CriarSessaoUploadCommandHandler>.Instance);

        await Assert.ThrowsAsync<LimitePlanoExcedidoException>(() => handler.Handle(
            new CriarSessaoUploadCommand(Guid.NewGuid(), "sample.mp4", "video/mp4", 1),
            CancellationToken.None));

        videos.Verify(v => v.AddAsync(It.IsAny<Video>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        transacao.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
