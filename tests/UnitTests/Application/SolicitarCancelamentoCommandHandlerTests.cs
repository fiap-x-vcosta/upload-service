using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Application.UseCases.Video.Commands.SolicitarCancelamento;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Application;

public sealed class SolicitarCancelamentoCommandHandlerTests
{
    [Fact]
    public async Task Handle_Sucesso_ChamaProcessamentoECommit()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var client = new Mock<IProcessamentoCancelClient>();
        var (uow, tx) = CreateUnitOfWork();

        var handler = new SolicitarCancelamentoCommandHandler(
            videos.Object,
            uow.Object,
            client.Object,
            NullLogger<SolicitarCancelamentoCommandHandler>.Instance);

        await handler.Handle(new SolicitarCancelamentoCommand(video.UserId, video.Id), CancellationToken.None);

        Assert.Equal(StatusVideo.CancelamentoSolicitado, video.Status);
        client.Verify(c => c.SolicitarCancelamentoAsync(video.Id, video.UserId, It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        tx.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NaoEncontrado_Lanca()
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Video?)null);

        var handler = new SolicitarCancelamentoCommandHandler(
            videos.Object,
            Mock.Of<IUnitOfWork>(),
            Mock.Of<IProcessamentoCancelClient>(),
            NullLogger<SolicitarCancelamentoCommandHandler>.Instance);

        await Assert.ThrowsAsync<DomainNotFoundException>(() => handler.Handle(
            new SolicitarCancelamentoCommand(Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_FalhaNoProcessamento_NaoFazCommit()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var client = new Mock<IProcessamentoCancelClient>();
        client.Setup(c => c.SolicitarCancelamentoAsync(video.Id, video.UserId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Cancelamento recusado pelo processamento (estado incompatível)."));
        var (uow, tx) = CreateUnitOfWork();

        var handler = new SolicitarCancelamentoCommandHandler(
            videos.Object,
            uow.Object,
            client.Object,
            NullLogger<SolicitarCancelamentoCommandHandler>.Instance);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(new SolicitarCancelamentoCommand(video.UserId, video.Id), CancellationToken.None));

        tx.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (Mock<IUnitOfWork> Uow, Mock<IAppTransaction> Tx) CreateUnitOfWork()
    {
        var tx = new Mock<IAppTransaction>();
        tx.Setup(t => t.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tx.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tx.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return (uow, tx);
    }
}
