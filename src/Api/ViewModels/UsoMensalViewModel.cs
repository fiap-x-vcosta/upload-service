namespace Api.ViewModels;

public sealed record UsoMensalViewModel
{
    public Guid UserId { get; init; }

    public required IReadOnlyList<UsoDoMesViewModel> Meses { get; init; }
}
