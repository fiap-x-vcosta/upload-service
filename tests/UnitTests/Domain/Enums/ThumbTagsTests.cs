using Domain.Enums;

namespace UnitTests.Domain.Enums;

public sealed class ThumbTagsTests
{
    [Fact]
    public void All_ContemCincoTagsCanonicas()
    {
        Assert.Equal(5, ThumbTags.Count);
        Assert.Equal(["1s", "-1s", "1/2", "2/5", "4/5"], ThumbTags.All);
    }

    [Theory]
    [InlineData(0, "1s")]
    [InlineData(1, "-1s")]
    [InlineData(2, "1/2")]
    [InlineData(3, "2/5")]
    [InlineData(4, "4/5")]
    public void Tag_MapeiaIndice(int index, string tag)
    {
        Assert.Equal(tag, ThumbTags.Tag(index));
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
