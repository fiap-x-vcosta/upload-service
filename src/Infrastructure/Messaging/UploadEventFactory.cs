using Application.Abstractions.Messaging;
using BuildingBlocks.Events;
using BuildingBlocks.Http.Correlation;
using Domain.Entities;

namespace Infrastructure.Messaging;

public sealed class UploadEventFactory : IUploadEventFactory
{
    public OutboxMessage TriagemSucesso(Video video) =>
        Create(video, UploadEtapa.Triagem, UploadResultado.Sucesso, motivo: null, signedReadUrl: null);

    public OutboxMessage TriagemFalha(Video video, string motivo) =>
        Create(video, UploadEtapa.Triagem, UploadResultado.Falha, motivo, signedReadUrl: null);

    public OutboxMessage PersistenciaSucesso(Video video, string signedReadUrl) =>
        Create(video, UploadEtapa.Persistencia, UploadResultado.Sucesso, motivo: null, signedReadUrl);

    public OutboxMessage PersistenciaFalha(Video video, string motivo) =>
        Create(video, UploadEtapa.Persistencia, UploadResultado.Falha, motivo, signedReadUrl: null);

    private static OutboxMessage Create(
        Video video,
        UploadEtapa etapa,
        UploadResultado resultado,
        string? motivo,
        string? signedReadUrl)
    {
        var handoff = etapa == UploadEtapa.Persistencia && resultado == UploadResultado.Sucesso;
        var envelope = new EventEnvelope<UploadVideoAtualizadoData>
        {
            EventId = Guid.NewGuid(),
            Type = EventTypes.UploadVideoAtualizado,
            Version = EventVersions.Current,
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = CorrelationContext.Current ?? Guid.NewGuid().ToString("N"),
            Data = new UploadVideoAtualizadoData
            {
                VideoId = video.Id,
                UserId = video.UserId,
                Etapa = etapa,
                Resultado = resultado,
                Motivo = motivo,
                SignedReadUrl = signedReadUrl,
                TotalFrames = handoff ? video.TotalFrames : null,
                DuracaoSegundos = handoff ? video.DurationSeconds : null,
                TamanhoBytes = handoff ? video.SizeBytes : null
            }
        };

        return OutboxMessage.Create(
            envelope.EventId,
            envelope.Type,
            envelope.Version,
            envelope.OccurredAt,
            EventJson.Serialize(envelope));
    }
}
