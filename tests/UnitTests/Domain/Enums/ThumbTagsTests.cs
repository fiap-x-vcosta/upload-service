using Domain.Enums;

namespace UnitTests.Domain.Enums;

public sealed class ThumbTagsTests
{
    [Fact]
    public void All_ContemCincoTagsCanonicas()
    {
        // Arrange / Act / Assert
        Assert.Equal(["1s", "-1s", "1/2", "2/5", "4/5"], ThumbTags.All);
    }

    [Fact]
    public void ObjectKey_UsaPadraoUserVideoThumbs()
    {
        // Arrange
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var videoId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        // Act
        var key = ThumbTags.ObjectKey(userId, videoId, "1s");

        // Assert
        Assert.Equal($"{userId}/{videoId}/thumbs/1s.jpg", key);
    }
}
