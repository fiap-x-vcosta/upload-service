using Domain.Entities;

namespace Application.Abstractions.Messaging;

public interface IUploadEventFactory
{
    OutboxMessage TriagemSucesso(Video video);

    OutboxMessage TriagemFalha(Video video, string motivo);

    OutboxMessage PersistenciaSucesso(Video video, string signedReadUrl);

    OutboxMessage PersistenciaFalha(Video video, string motivo);
}
