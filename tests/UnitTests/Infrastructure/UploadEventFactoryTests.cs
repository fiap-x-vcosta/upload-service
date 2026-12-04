using BuildingBlocks.Events;
using Domain.Entities;
using Infrastructure.Messaging;

namespace UnitTests.Infrastructure;

public sealed class UploadEventFactoryTests
{
    [Fact]
    public void TriagemEPersistencia_SerializamEnvelope()
    {
        var video = Video.Criar(Guid.NewGuid());
        var factory = new UploadEventFactory();

        var triagem = factory.TriagemSucesso(video);
        var persistencia = factory.PersistenciaSucesso(video, "https://signed");
        var falha = factory.TriagemFalha(video, "x");

        Assert.Equal(EventTypes.UploadVideoAtualizado, triagem.Type);
        Assert.Contains("signedReadUrl", persistencia.Payload, StringComparison.Ordinal);
        Assert.Contains("motivo", falha.Payload, StringComparison.OrdinalIgnoreCase);
    }
}
