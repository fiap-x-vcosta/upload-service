using Infrastructure.Storage;

namespace UnitTests.Infrastructure;

public sealed class InMemoryObjectStorageTests
{
    [Fact]
    public async Task Upload_Exists_OpenRead_Delete_Roundtrip()
    {
        var storage = new InMemoryObjectStorage();
        await using var upload = new MemoryStream([9, 8, 7]);
        await storage.UploadAsync("b", "k", upload, "application/octet-stream");

        Assert.True(await storage.ExistsAsync("b", "k"));
        await using var read = await storage.OpenReadAsync("b", "k");
        var buffer = new byte[3];
        Assert.Equal(3, await read.ReadAsync(buffer));
        Assert.Equal(new byte[] { 9, 8, 7 }, buffer);

        var url = await storage.CreateSignedReadUrlAsync("b", "k", TimeSpan.FromDays(7));
        Assert.Contains("memory://b/k", url, StringComparison.Ordinal);

        var writeUrl = await storage.CreateSignedWriteUrlAsync(
            "b", "k", "video/mp4", 1024, TimeSpan.FromMinutes(15));
        Assert.Contains("memory://b/k", writeUrl, StringComparison.Ordinal);
        Assert.Contains("write=1", writeUrl, StringComparison.Ordinal);

        await storage.DeleteAsync("b", "k");
        Assert.False(await storage.ExistsAsync("b", "k"));
    }

    [Fact]
    public async Task DownloadToFile_EscreveConteudoNoPath()
    {
        var storage = new InMemoryObjectStorage();
        await using var upload = new MemoryStream([1, 2, 3, 4]);
        await storage.UploadAsync("b", "k", upload, "application/octet-stream");

        var path = Path.Combine(Path.GetTempPath(), $"inmem-{Guid.NewGuid():N}");
        try
        {
            await storage.DownloadToFileAsync("b", "k", path);
            Assert.Equal(new byte[] { 1, 2, 3, 4 }, await File.ReadAllBytesAsync(path));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
