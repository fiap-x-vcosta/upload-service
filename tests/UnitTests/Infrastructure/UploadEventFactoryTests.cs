using BuildingBlocks.Events;
using BuildingBlocks.Http.Correlation;
using Domain.Entities;
using Infrastructure.Messaging;

namespace UnitTests.Infrastructure;

public sealed class UploadEventFactoryTests
{
    [Fact]
    public void TriagemEPersistencia_SerializamEnvelope()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(1000, 10, 1280, 720, 1024);
        var factory = new UploadEventFactory();

        var triagem = factory.TriagemSucesso(video);
        var persistencia = factory.PersistenciaSucesso(video, "https://signed");
        var falha = factory.TriagemFalha(video, "x");

        Assert.Equal(EventTypes.UploadVideoAtualizado, triagem.Type);
        Assert.Contains("signedReadUrl", persistencia.Payload, StringComparison.Ordinal);
        Assert.Contains("totalFrames", persistencia.Payload, StringComparison.Ordinal);
        Assert.Contains("1000", persistencia.Payload, StringComparison.Ordinal);
        Assert.DoesNotContain("durationSeconds", persistencia.Payload, StringComparison.Ordinal);
        Assert.DoesNotContain("sizeBytes", persistencia.Payload, StringComparison.Ordinal);
        Assert.Contains("duracaoSegundos", persistencia.Payload, StringComparison.Ordinal);
        Assert.Contains("tamanhoBytes", persistencia.Payload, StringComparison.Ordinal);
        Assert.DoesNotContain("totalFrames", triagem.Payload, StringComparison.Ordinal);
        Assert.DoesNotContain("duracaoSegundos", triagem.Payload, StringComparison.Ordinal);
        Assert.DoesNotContain("tamanhoBytes", triagem.Payload, StringComparison.Ordinal);
        Assert.Contains("motivo", falha.Payload, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ComCorrelationContext_UsaCorrelationIdEVersaoAtual()
    {
        // Arrange
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        var factory = new UploadEventFactory();

        // Act
        using var scope = CorrelationContext.Begin("corr-123");
        var message = factory.TriagemFalha(video, "x");
        var envelope = EventJson.Deserialize<UploadVideoAtualizadoData>(message.Payload);

        // Assert
        Assert.NotNull(envelope);
        Assert.Equal("corr-123", envelope.CorrelationId);
        Assert.Equal(EventVersions.Current, envelope.Version);
        Assert.Equal(EventVersions.Current, message.Version);
    }

    [Fact]
    public void SemCorrelationContext_GeraCorrelationIdEmFormatoN()
    {
        // Arrange
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        var factory = new UploadEventFactory();

        // Act
        var message = factory.TriagemFalha(video, "x");
        var envelope = EventJson.Deserialize<UploadVideoAtualizadoData>(message.Payload);

        // Assert
        Assert.NotNull(envelope);
        Assert.True(Guid.TryParseExact(envelope.CorrelationId, "N", out _));
    }
}
