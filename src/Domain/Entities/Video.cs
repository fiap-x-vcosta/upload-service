using Domain.Enums;

namespace Domain.Entities;

public sealed class Video
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public StatusVideo Status { get; private set; }

    public string? MotivoFalha { get; private set; }

    public DateTime CriadoEm { get; private set; }

    public string ObjectKeyOriginal => $"{UserId}/{Id}/original";

    private Video()
    {
    }

    public static Video Criar(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId inválido.", nameof(userId));
        }

        var id = Guid.NewGuid();

        return new Video
        {
            Id = id,
            UserId = userId,
            Status = StatusVideo.EmTriagem,
            MotivoFalha = null,
            CriadoEm = DateTime.UtcNow
        };
    }

    public string ThumbObjectKey(int index) => ThumbTags.ObjectKey(UserId, Id, index);
}
