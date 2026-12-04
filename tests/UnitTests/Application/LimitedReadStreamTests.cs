using Application.UseCases.Video.Commands.AceitarUpload;

namespace UnitTests.Application;

public sealed class LimitedReadStreamTests
{
    [Fact]
    public void Read_ExcedeLimite_Lanca()
    {
        using var inner = new MemoryStream(new byte[20]);
        using var limited = new LimitedReadStream(inner, 10);
        var buffer = new byte[20];
        Assert.Throws<ArgumentException>(() => limited.Read(buffer, 0, buffer.Length));
    }

    [Fact]
    public async Task ReadAsync_DentroDoLimite_Ok()
    {
        using var inner = new MemoryStream([1, 2, 3]);
        await using var limited = new LimitedReadStream(inner, 10);
        var buffer = new byte[3];
        Assert.Equal(3, await limited.ReadAsync(buffer));
        Assert.False(limited.CanSeek);
        Assert.False(limited.CanWrite);
        Assert.True(limited.CanRead);
        Assert.Throws<NotSupportedException>(() => _ = limited.Length);
        Assert.Throws<NotSupportedException>(() => _ = limited.Position);
        Assert.Throws<NotSupportedException>(() => limited.Position = 0);
        Assert.Throws<NotSupportedException>(() => limited.Seek(0, SeekOrigin.Begin));
        Assert.Throws<NotSupportedException>(() => limited.SetLength(1));
        Assert.Throws<NotSupportedException>(() => limited.Write(buffer, 0, 1));
        limited.Flush();
    }
}
