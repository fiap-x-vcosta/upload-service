using Application.Abstractions.Media;
using Application.Abstractions.Messaging;
using Application.Abstractions.Persistence;
using Application.Abstractions.Storage;
using Application.Options;
using Application.UseCases.Video.Commands.ProcessarTriagem;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Application;

public sealed class ProcessarTriagemExtraTests
{
    [Fact]
    public async Task Handle_VideoAusente_RetornaFalse()
    {
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Video?)null);

        var handler = new ProcessarTriagemCommandHandler(
            videos.Object,
            Mock.Of<IObjectStorage>(),
            Mock.Of<IMediaInspector>(),
            Mock.Of<IThumbGenerator>(),
            Mock.Of<IUploadEventFactory>(),
            Mock.Of<IOutboxRepository>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<ProcessarTriagemCommandHandler>.Instance);

        Assert.False(await handler.Handle(new ProcessarTriagemCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_DuracaoExcedida_Rejeita()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.DownloadToFileAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, string, CancellationToken>((_, _, path, _) =>
            {
                File.WriteAllBytes(path, new byte[32]);
                return Task.CompletedTask;
            });
        var inspector = new Mock<IMediaInspector>();
        inspector.Setup(i => i.ProbeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MediaProbeResult(true, 9999, 1000, 1280, 720, null));
        var events = new Mock<IUploadEventFactory>();
        events.Setup(e => e.TriagemFalha(video, It.IsAny<string>()))
            .Returns(OutboxMessage.Create(Guid.NewGuid(), "t", 1, DateTimeOffset.UtcNow, "{}"));

        var handler = new ProcessarTriagemCommandHandler(
            videos.Object,
            storage.Object,
            inspector.Object,
            Mock.Of<IThumbGenerator>(),
            events.Object,
            Mock.Of<IOutboxRepository>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<ProcessarTriagemCommandHandler>.Instance);

        Assert.True(await handler.Handle(new ProcessarTriagemCommand(video.Id), CancellationToken.None));
        Assert.Equal(StatusVideo.RejeitadoNaTriagem, video.Status);
    }

    [Fact]
    public async Task Handle_MaiorQueODeclarado_RejeitaSemInspecionar()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 31);
        video.MarcarEmTriagem();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.DownloadToFileAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, string, CancellationToken>((_, _, path, _) =>
            {
                File.WriteAllBytes(path, new byte[32]);
                return Task.CompletedTask;
            });
        var inspector = new Mock<IMediaInspector>();
        var events = new Mock<IUploadEventFactory>();
        events.Setup(e => e.TriagemFalha(video, It.IsAny<string>()))
            .Returns(OutboxMessage.Create(Guid.NewGuid(), "t", 1, DateTimeOffset.UtcNow, "{}"));

        var handler = new ProcessarTriagemCommandHandler(
            videos.Object,
            storage.Object,
            inspector.Object,
            Mock.Of<IThumbGenerator>(),
            events.Object,
            Mock.Of<IOutboxRepository>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<ProcessarTriagemCommandHandler>.Instance);

        Assert.True(await handler.Handle(new ProcessarTriagemCommand(video.Id), CancellationToken.None));

        Assert.Equal(StatusVideo.RejeitadoNaTriagem, video.Status);
        Assert.Equal("Arquivo excede o tamanho declarado no envio.", video.MotivoFalha);
        inspector.Verify(i => i.ProbeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_FalhaAoGerarThumb_MarcaFalhaAoPersistir()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);
        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.DownloadToFileAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, string, CancellationToken>((_, _, path, _) =>
            {
                File.WriteAllBytes(path, new byte[32]);
                return Task.CompletedTask;
            });
        var inspector = new Mock<IMediaInspector>();
        inspector.Setup(i => i.ProbeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MediaProbeResult(true, 10, 300, 1280, 720, null));
        var thumbs = new Mock<IThumbGenerator>();
        thumbs.Setup(t => t.ExtractJpegAsync(It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("ffmpeg down"));
        var events = new Mock<IUploadEventFactory>();
        events.Setup(e => e.PersistenciaFalha(video, It.IsAny<string>()))
            .Returns(OutboxMessage.Create(Guid.NewGuid(), "t", 1, DateTimeOffset.UtcNow, "{}"));

        var handler = new ProcessarTriagemCommandHandler(
            videos.Object,
            storage.Object,
            inspector.Object,
            thumbs.Object,
            events.Object,
            Mock.Of<IOutboxRepository>(),
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<ProcessarTriagemCommandHandler>.Instance);

        Assert.True(await handler.Handle(new ProcessarTriagemCommand(video.Id), CancellationToken.None));
        Assert.Equal(StatusVideo.FalhaAoPersistir, video.Status);
    }
}
