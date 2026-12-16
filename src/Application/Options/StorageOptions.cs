namespace Application.Options;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string OriginaisBucket { get; set; } = "fiap-x-upload-originais";

    public string ThumbsBucket { get; set; } = "fiap-x-upload-thumbs";

    public int SignedReadUrlDays { get; set; } = 7;

    public int SignedWriteUrlMinutes { get; set; } = 15;

    public int AguardandoUploadTtlMinutes { get; set; } = 30;

    public long MaxUploadBytes { get; set; } = 1L * 1024 * 1024 * 1024;

    public double MaxDurationSeconds { get; set; } = 20 * 60;

    public string? EmulatorHost { get; set; }

    /// <summary>
    /// Base pública só para URL de escrita (PUT do browser no compose). Read/handoff usa EmulatorHost.
    /// </summary>
    public string? SignedUrlPublicBase { get; set; }
}
