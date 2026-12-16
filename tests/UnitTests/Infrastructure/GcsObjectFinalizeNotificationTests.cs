using Infrastructure.Messaging;

namespace UnitTests.Infrastructure;

public sealed class GcsObjectFinalizeNotificationTests
{
    [Fact]
    public void TryParse_PayloadValido_RetornaTrue()
    {
        var ok = GcsObjectFinalizeNotification.TryParse(
            """{"bucket":"fiap-x-upload-originais","name":"u/v/original"}""",
            out var notification);

        Assert.True(ok);
        Assert.NotNull(notification);
        Assert.Equal("fiap-x-upload-originais", notification.Bucket);
        Assert.Equal("u/v/original", notification.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("""{"bucket":"b"}""")]
    [InlineData("""{"name":"n"}""")]
    public void TryParse_PayloadInvalido_RetornaFalse(string json)
    {
        Assert.False(GcsObjectFinalizeNotification.TryParse(json, out _));
    }
}
