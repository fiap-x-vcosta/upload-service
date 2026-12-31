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

public sealed class AplicarProcessamentoExtraTests
{
    [Fact]
    public async Task Handle_Cancelado_RemoveMidia()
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
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "cancelado", null),
            CancellationToken.None);

        Assert.Equal(StatusVideo.Cancelado, video.Status);
    }

    [Theory]
    [InlineData("sucesso")]
    [InlineData("iniciado")]
    [InlineData("criandoZip")]
    public async Task Handle_SucessoJaAplicado_IgnoraDuplicadoERegistraInbox(string status)
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        video.MarcarExtraindoFrames();
        video.MarcarSucesso();
        var eventId = Guid.NewGuid();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var storage = new Mock<IObjectStorage>(MockBehavior.Strict);
        var uow = new Mock<IUnitOfWork>();

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            storage.Object,
            uow.Object,
            Options.Create(new StorageOptions()),
            NullLogger<AplicarProcessamentoAtualizadoCommandHandler>.Instance);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(eventId, video.Id, video.UserId, status, null),
            CancellationToken.None);

        Assert.Equal(StatusVideo.Sucesso, video.Status);
        inbox.Verify(
            i => i.AddAsync(It.Is<InboxMessage>(m => m.EventId == eventId), It.IsAny<CancellationToken>()),
            Times.Once);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("falha")]
    [InlineData("cancelado")]
    public async Task Handle_TerminalJaAplicado_IgnoraDuplicado(string status)
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        if (status == "falha")
        {
            video.MarcarFalha("erro");
        }
        else
        {
            video.MarcarCancelado();
        }

        var esperado = video.Status;
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var inbox = new Mock<IInboxRepository>();
        inbox.Setup(i => i.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var handler = new AplicarProcessamentoAtualizadoCommandHandler(
            videos.Object,
            inbox.Object,
            Mock.Of<IObjectStorage>(MockBehavior.Strict),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<AplicarProcessamentoAtualizadoCommandHandler>.Instance);

        await handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, status, "motivo"),
            CancellationToken.None);

        Assert.Equal(esperado, video.Status);
    }

    [Fact]
    public async Task Handle_StatusInvalido_Lanca()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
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

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), video.Id, video.UserId, "zzz", null),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_VideoInexistente_RegistraInbox()
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Video?)null);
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
            new AplicarProcessamentoAtualizadoCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "iniciado", null),
            CancellationToken.None);

        inbox.Verify(i => i.AddAsync(It.IsAny<InboxMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
