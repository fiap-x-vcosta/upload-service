using Domain.Enums;

namespace Domain.Entities;

public sealed class Video
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public StatusVideo Status { get; private set; }

    public string? Motivo { get; private set; }

    public DateTime CriadoEm { get; private set; }

    public string ObjectKeyOriginal { get; private set; } = string.Empty;

    public IReadOnlyList<string> ThumbTags { get; private set; } = Array.Empty<string>();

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
            Motivo = null,
            CriadoEm = DateTime.UtcNow,
            ObjectKeyOriginal = $"{userId}/{id}/original",
            ThumbTags = Array.Empty<string>()
        };
    }
}
