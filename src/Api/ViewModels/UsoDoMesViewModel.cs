namespace Api.ViewModels;

public sealed record UsoDoMesViewModel
{
    public required string Mes { get; init; }

    public long BytesEnviados { get; init; }
}
