using Domain.Enums;

namespace UnitTests.Domain.Enums;

public sealed class ThumbTagsTests
{
    [Fact]
    public void Count_EhCinco()
    {
        Assert.Equal(5, ThumbTags.Count);
    }

    [Fact]
    public void ObjectKey_UsaIndiceNoArquivo()
    {
        var userId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var videoId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var key = ThumbTags.ObjectKey(userId, videoId, 3);

        Assert.Equal($"{userId}/{videoId}/thumbs/3.jpg", key);
    }

    [Fact]
    public void ObjectKey_IndiceInvalido_Lanca()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ThumbTags.ObjectKey(Guid.NewGuid(), Guid.NewGuid(), 5));
    }
}
