using Domain.Entities;
using Domain.Enums;

namespace UnitTests.Domain.Entities;

public sealed class VideoTests
{
    [Fact]
    public void Criar_ComUserIdValido_InicializaEmTriagem()
    {
        var userId = Guid.NewGuid();

        var video = Video.Criar(userId);

        Assert.NotEqual(Guid.Empty, video.Id);
        Assert.Equal(userId, video.UserId);
        Assert.Equal(StatusVideo.EmTriagem, video.Status);
        Assert.Null(video.MotivoFalha);
        Assert.Equal($"{userId}/{video.Id}/original", video.ObjectKeyOriginal);
        Assert.Empty(video.ThumbsGeradas);
        Assert.True(video.CriadoEm <= DateTime.UtcNow);
    }

    [Fact]
    public void ThumbObjectKey_UsaIndiceNoPath()
    {
        var userId = Guid.NewGuid();
        var video = Video.Criar(userId);

        var key = video.ThumbObjectKey(2);

        Assert.Equal($"{userId}/{video.Id}/thumbs/2.jpg", key);
    }

    [Fact]
    public void Criar_ComUserIdVazio_Lanca()
    {
        Assert.Throws<ArgumentException>(() => Video.Criar(Guid.Empty));
    }
}
