using Application.Abstractions.Clients;
using Application.Abstractions.Persistence;
using Application.UseCases.Video.Commands.SolicitarCancelamento;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Moq;

namespace UnitTests.Application;

public sealed class SolicitarCancelamentoCommandHandlerTests
{
    [Fact]
    public async Task Handle_Sucesso_ChamaProcessamento()
    {
        var video = Video.Criar(Guid.NewGuid());
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var client = new Mock<IProcessamentoCancelClient>();

        var handler = new SolicitarCancelamentoCommandHandler(
            videos.Object,
            Mock.Of<IUnitOfWork>(),
            client.Object);

        await handler.Handle(new SolicitarCancelamentoCommand(video.UserId, video.Id), CancellationToken.None);

        Assert.Equal(StatusVideo.CancelamentoSolicitado, video.Status);
        client.Verify(c => c.SolicitarCancelamentoAsync(video.Id, video.UserId, It.IsAny<CancellationToken>()), Times.Once);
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
            Mock.Of<IProcessamentoCancelClient>());

        await Assert.ThrowsAsync<DomainNotFoundException>(() => handler.Handle(
            new SolicitarCancelamentoCommand(Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_FalhaNoProcessamento_NaoAlteraStatusLocal()
    {
        var video = Video.Criar(Guid.NewGuid());
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var client = new Mock<IProcessamentoCancelClient>();
        client.Setup(c => c.SolicitarCancelamentoAsync(video.Id, video.UserId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Cancelamento recusado pelo processamento (estado incompatível)."));

        var handler = new SolicitarCancelamentoCommandHandler(
            videos.Object,
            Mock.Of<IUnitOfWork>(),
            client.Object);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(new SolicitarCancelamentoCommand(video.UserId, video.Id), CancellationToken.None));

        Assert.Equal(StatusVideo.Enfileirado, video.Status);
    }
}
