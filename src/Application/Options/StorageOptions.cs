namespace Application.Options;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string OriginaisBucket { get; set; } = "fiap-x-upload-originais";

    public string ThumbsBucket { get; set; } = "fiap-x-upload-thumbs";

    public int SignedReadUrlDays { get; set; } = 7;

    public long MaxUploadBytes { get; set; } = 1L * 1024 * 1024 * 1024;

    public double MaxDurationSeconds { get; set; } = 20 * 60;

    public string? EmulatorHost { get; set; }
}
