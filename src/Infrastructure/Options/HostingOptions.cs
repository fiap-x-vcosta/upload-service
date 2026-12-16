namespace Infrastructure.Options;

public sealed class HostingOptions
{
    public const string SectionName = "Hosting";

    public bool RunWorkers { get; set; } = true;

    public bool MigrateOnStartup { get; set; } = true;

    public string ProcessamentoSubscriptionId { get; set; } = "upload-processamento-video-atualizado";

    public string FinalizeSubscriptionId { get; set; } = "upload-originais-object-finalize";
}
