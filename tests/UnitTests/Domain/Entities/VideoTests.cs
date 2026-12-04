using Domain.Entities;
using Domain.Enums;

namespace UnitTests.Domain.Entities;

public sealed class VideoTests
{
    [Fact]
    public void Criar_ComUserIdValido_InicializaEmTriagem()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var video = Video.Criar(userId);

        // Assert
        Assert.NotEqual(Guid.Empty, video.Id);
        Assert.Equal(userId, video.UserId);
        Assert.Equal(StatusVideo.EmTriagem, video.Status);
        Assert.Null(video.Motivo);
        Assert.Equal($"{userId}/{video.Id}/original", video.ObjectKeyOriginal);
        Assert.Empty(video.ThumbTags);
        Assert.True(video.CriadoEm <= DateTime.UtcNow);
    }

    [Fact]
    public void Criar_ComUserIdVazio_Lanca()
    {
        // Arrange / Act / Assert
        Assert.Throws<ArgumentException>(() => Video.Criar(Guid.Empty));
    }
}
