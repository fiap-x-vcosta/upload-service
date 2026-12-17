using Application.Abstractions.Storage;
using Application.Options;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Options;

namespace Infrastructure.Storage;

public sealed class GcsObjectStorage : IObjectStorage
{
    private readonly StorageClient _client;
    private readonly UrlSigner? _urlSigner;
    private readonly string? _emulatorHost;
    private readonly string? _signedUrlPublicBase;

    public GcsObjectStorage(IOptions<StorageOptions> options)
    {
        _emulatorHost = string.IsNullOrWhiteSpace(options.Value.EmulatorHost)
            ? null
            : options.Value.EmulatorHost.TrimEnd('/');
        _signedUrlPublicBase = string.IsNullOrWhiteSpace(options.Value.SignedUrlPublicBase)
            ? null
            : options.Value.SignedUrlPublicBase.TrimEnd('/');
        if (_emulatorHost is not null)
        {
            var builder = new StorageClientBuilder
            {
                UnauthenticatedAccess = true,
                BaseUri = _emulatorHost + "/storage/v1/"
            };
            _client = builder.Build();
            _urlSigner = null;
        }
        else
        {
            _client = StorageClient.Create();
            _urlSigner = UrlSigner.FromCredential(GoogleCredential.GetApplicationDefault());
        }
    }

    public async Task UploadAsync(
        string bucket,
        string objectKey,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        await _client.UploadObjectAsync(
            bucket,
            objectKey,
            contentType,
            content,
            cancellationToken: cancellationToken);
    }

    public async Task<Stream> OpenReadAsync(
        string bucket,
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(Path.GetTempPath(), $"gcs-read-{Guid.NewGuid():N}");
        try
        {
            await DownloadToFileAsync(bucket, objectKey, path, cancellationToken);
        }
        catch
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            throw;
        }

        return new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            options: FileOptions.Asynchronous | FileOptions.SequentialScan | FileOptions.DeleteOnClose);
    }

    public async Task DownloadToFileAsync(
        string bucket,
        string objectKey,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        try
        {
            await using var fs = new FileStream(
                filePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 64 * 1024,
                options: FileOptions.Asynchronous | FileOptions.SequentialScan);
            await _client.DownloadObjectAsync(bucket, objectKey, fs, cancellationToken: cancellationToken);
        }
        catch (Google.GoogleApiException ex) when (
            ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound || ex.Error?.Code == 404)
        {
            throw new FileNotFoundException($"Object not found: {bucket}/{objectKey}", ex);
        }
    }

    public async Task DeleteAsync(
        string bucket,
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.DeleteObjectAsync(bucket, objectKey, cancellationToken: cancellationToken);
        }
        catch (Google.GoogleApiException ex) when (ex.Error?.Code == 404)
        {
        }
    }

    public async Task<bool> ExistsAsync(
        string bucket,
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _client.GetObjectAsync(bucket, objectKey, cancellationToken: cancellationToken);
            return true;
        }
        catch (Google.GoogleApiException ex) when (ex.Error?.Code == 404)
        {
            return false;
        }
    }

    public async Task<string> CreateSignedReadUrlAsync(
        string bucket,
        string objectKey,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        if (_emulatorHost is not null || _urlSigner is null)
        {
            // Handoff interno (processamento no compose): sempre o host do emulador na rede Docker.
            // SignedUrlPublicBase é só para o PUT do browser (CreateSignedWriteUrlAsync).
            var baseUri = (_emulatorHost ?? "http://localhost").TrimEnd('/');
            var encodedKey = Uri.EscapeDataString(objectKey);
            return $"{baseUri}/storage/v1/b/{bucket}/o/{encodedKey}?alt=media&ttl={(int)ttl.TotalSeconds}";
        }

        return await _urlSigner.SignAsync(
            bucket,
            objectKey,
            ttl,
            HttpMethod.Get,
            cancellationToken: cancellationToken);
    }

    public async Task<string> CreateSignedWriteUrlAsync(
        string bucket,
        string objectKey,
        string contentType,
        long maxBytes,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);

        if (_emulatorHost is not null || _urlSigner is null)
        {
            var baseUri = ResolveEmulatorPublicBase();
            var name = Uri.EscapeDataString(objectKey);
            return $"{baseUri}/upload/storage/v1/b/{bucket}/o?uploadType=media&name={name}&contentType={Uri.EscapeDataString(contentType)}&maxBytes={maxBytes}&ttl={(int)ttl.TotalSeconds}";
        }

        var template = UrlSigner.RequestTemplate
            .FromBucket(bucket)
            .WithObjectName(objectKey)
            .WithHttpMethod(HttpMethod.Put)
            .WithContentHeaders(new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Content-Type"] = [contentType],
                ["x-goog-content-length-range"] = [$"0,{maxBytes}"]
            });
        var signOptions = UrlSigner.Options.FromDuration(ttl);
        return await _urlSigner.SignAsync(template, signOptions, cancellationToken);
    }

    private string ResolveEmulatorPublicBase()
    {
        var publicBase = _signedUrlPublicBase;
        if (!string.IsNullOrWhiteSpace(publicBase))
        {
            return publicBase.TrimEnd('/');
        }

        return (_emulatorHost ?? "http://localhost").TrimEnd('/');
    }
}
