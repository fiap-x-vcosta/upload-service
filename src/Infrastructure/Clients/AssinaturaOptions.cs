namespace Infrastructure.Clients;

public sealed class AssinaturaOptions
{
    public const string SectionName = "Assinatura";

    public const int DefaultTimeoutSeconds = 5;

    public string BaseUrl { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;
}
