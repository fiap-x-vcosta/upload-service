using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.AplicarProcessamentoAtualizado;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Application;

public sealed class AplicarProcessamentoAtualizadoCommandHandlerTests
{
    [Fact]
    public async Task Handle_Iniciado_MarcaExtraindoFrames()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<AplicarProcessamentoAtualizadoCommandHandler>.Instance);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "iniciado", null),
            CancellationToken.None);

        Assert.Equal(StatusVideo.ExtraindoFrames, video.Status);
    }

    [Fact]
    public async Task Handle_CriandoZip_MarcaCriandoZip()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        video.MarcarExtraindoFrames();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<AplicarProcessamentoAtualizadoCommandHandler>.Instance);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "criandoZip", null),
            CancellationToken.None);

        Assert.Equal(StatusVideo.CriandoZip, video.Status);
    }

    [Fact]
    public async Task Handle_EventoDuplicado_Ignora()
    {
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var videos = new Mock<IVideoRepository>(MockBehavior.Strict);

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<AplicarProcessamentoAtualizadoCommandHandler>.Instance);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "iniciado", null),
            CancellationToken.None);

        videos.Verify(v => v.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Sucesso_RemoveOriginal()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        video.MarcarExtraindoFrames();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var storage = new Mock<IObjectStorage>();

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            storage.Object,
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<AplicarProcessamentoAtualizadoCommandHandler>.Instance);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "sucesso", null),
            CancellationToken.None);

        Assert.Equal(StatusVideo.Sucesso, video.Status);
        storage.Verify(s => s.DeleteAsync(
            "fiap-x-upload-originais",
            video.ObjectKeyOriginal,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Falha_RemoveOriginalEThumbs()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var storage = new Mock<IObjectStorage>();

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            storage.Object,
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<AplicarProcessamentoAtualizadoCommandHandler>.Instance);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "falha", "x"),
            CancellationToken.None);

        Assert.Equal(StatusVideo.Falha, video.Status);
        storage.Verify(
            s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(6));
    }

    [Fact]
    public async Task Handle_Sucesso_LogaVideoConcluidoComDuracao()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        video.MarcarExtraindoFrames();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var logger = new ScopeCapturingLogger<AplicarProcessamentoAtualizadoCommandHandler>();

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            logger);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "sucesso", null),
            CancellationToken.None);

        var concluido = Assert.Single(
            logger.Scopes,
            scope => Equals(scope["eventName"], "upload.video.concluido"));
        Assert.Equal(video.Id, concluido["videoId"]);
        Assert.Equal(video.UserId, concluido["userId"]);
        var duracao = Assert.IsType<double>(concluido["duracaoSegundos"]);
        Assert.True(duracao >= 0);
        var razao = Assert.IsType<double>(concluido["razaoPorDuracaoVideo"]);
        Assert.True(razao >= 0);
        var porMb = Assert.IsType<double>(concluido["segundosPorMb"]);
        Assert.True(porMb >= 0);
    }

    [Fact]
    public async Task Handle_Iniciado_NaoLogaVideoConcluido()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var logger = new ScopeCapturingLogger<AplicarProcessamentoAtualizadoCommandHandler>();

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            logger);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "iniciado", null),
            CancellationToken.None);

        Assert.DoesNotContain(logger.Scopes, scope => Equals(scope["eventName"], "upload.video.concluido"));
    }
}
