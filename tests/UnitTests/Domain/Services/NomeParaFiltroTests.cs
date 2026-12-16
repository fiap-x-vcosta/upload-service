using Domain.Services;

namespace UnitTests.Domain.Services;

public sealed class NomeParaFiltroTests
{
    [Theory]
    [InlineData("  Meu Vídeo.mp4 ", "meuvídeomp4")]
    [InlineData("a_b-c", "abc")]
    [InlineData("!!!", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void Normalizar_AplicaRegras(string? input, string? expected)
    {
        Assert.Equal(expected, NomeParaFiltro.Normalizar(input));
    }
}
