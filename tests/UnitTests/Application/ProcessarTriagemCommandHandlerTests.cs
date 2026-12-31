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

public sealed class ProcessarTriagemCommandHandlerTests
{
    [Fact]
    public async Task Handle_RejeitaQuandoNaoDecodificavel()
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
                File.WriteAllBytes(path, [1, 2, 3, 4]);
                return Task.CompletedTask;
            });

        var inspector = new Mock<IMediaInspector>();
        inspector.Setup(i => i.ProbeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MediaProbeResult(false, 0, null, null, null, "Formato de vídeo não suportado."));

        var outbox = new Mock<IOutboxRepository>();
        var events = new Mock<IUploadEventFactory>();
        events.Setup(e => e.TriagemFalha(video, It.IsAny<string>()))
            .Returns(OutboxMessage.Create(Guid.NewGuid(), "upload-video-atualizado", 1, DateTimeOffset.UtcNow, "{}"));

        var handler = new ProcessarTriagemCommandHandler(
            videos.Object,
            storage.Object,
            inspector.Object,
            Mock.Of<IThumbGenerator>(),
            events.Object,
            outbox.Object,
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<ProcessarTriagemCommandHandler>.Instance);

        var ok = await handler.Handle(new ProcessarTriagemCommand(video.Id), CancellationToken.None);

        Assert.True(ok);
        Assert.Equal(StatusVideo.RejeitadoNaTriagem, video.Status);
        storage.Verify(s => s.DeleteAsync(
            "fiap-x-upload-originais",
            video.ObjectKeyOriginal,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_OpenRead404_RejeitaNaTriagem()
    {
        var video = Video.Criar(Guid.NewGuid(), "invalido.mp4", 1024);
        video.MarcarEmTriagem();
        var videos = new Mock<IVideoRepository>();
        videos.Setup(v => v.GetByIdAsync(video.Id, It.IsAny<CancellationToken>())).ReturnsAsync(video);

        var storage = new Mock<IObjectStorage>();
        storage.Setup(s => s.DownloadToFileAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException("Object not found"));

        var outbox = new Mock<IOutboxRepository>();
        var events = new Mock<IUploadEventFactory>();
        events.Setup(e => e.TriagemFalha(video, It.IsAny<string>()))
            .Returns(OutboxMessage.Create(Guid.NewGuid(), "upload-video-atualizado", 1, DateTimeOffset.UtcNow, "{}"));

        var handler = new ProcessarTriagemCommandHandler(
            videos.Object,
            storage.Object,
            Mock.Of<IMediaInspector>(),
            Mock.Of<IThumbGenerator>(),
            events.Object,
            outbox.Object,
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<ProcessarTriagemCommandHandler>.Instance);

        var ok = await handler.Handle(new ProcessarTriagemCommand(video.Id), CancellationToken.None);

        Assert.True(ok);
        Assert.Equal(StatusVideo.RejeitadoNaTriagem, video.Status);
        Assert.Equal("Arquivo original não encontrado no storage.", video.MotivoFalha);
        outbox.Verify(o => o.AddAsync(It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Sucesso_EnfileiraEPublicaOutbox()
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
        storage.Setup(s => s.CreateSignedReadUrlAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://signed");

        var inspector = new Mock<IMediaInspector>();
        inspector.Setup(i => i.ProbeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MediaProbeResult(true, 12, 360, 1280, 720, null));

        var thumbs = new Mock<IThumbGenerator>();
        thumbs.Setup(t => t.ExtractJpegAsync(It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([0xFF, 0xD8, 0xFF, 0xD9]);

        var outbox = new Mock<IOutboxRepository>();
        var events = new Mock<IUploadEventFactory>();
        events.Setup(e => e.TriagemSucesso(video))
            .Returns(OutboxMessage.Create(Guid.NewGuid(), "t", 1, DateTimeOffset.UtcNow, "{}"));
        events.Setup(e => e.PersistenciaSucesso(video, "https://signed"))
            .Returns(OutboxMessage.Create(Guid.NewGuid(), "t", 1, DateTimeOffset.UtcNow, "{}"));

        var handler = new ProcessarTriagemCommandHandler(
            videos.Object,
            storage.Object,
            inspector.Object,
            thumbs.Object,
            events.Object,
            outbox.Object,
            Mock.Of<IUnitOfWork>(),
            Options.Create(new StorageOptions()),
            NullLogger<ProcessarTriagemCommandHandler>.Instance);

        var ok = await handler.Handle(new ProcessarTriagemCommand(video.Id), CancellationToken.None);

        Assert.True(ok);
        Assert.Equal(StatusVideo.Enfileirado, video.Status);
        outbox.Verify(o => o.AddAsync(It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
