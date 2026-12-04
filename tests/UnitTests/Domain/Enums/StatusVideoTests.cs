using Domain.Enums;

namespace UnitTests.Domain.Enums;

public sealed class StatusVideoTests
{
    [Theory]
    [InlineData(StatusVideo.EmTriagem, 0)]
    [InlineData(StatusVideo.RejeitadoNaTriagem, 1)]
    [InlineData(StatusVideo.FalhaAoPersistir, 2)]
    [InlineData(StatusVideo.Enfileirado, 3)]
    [InlineData(StatusVideo.Processando, 4)]
    [InlineData(StatusVideo.CancelamentoSolicitado, 5)]
    [InlineData(StatusVideo.Sucesso, 6)]
    [InlineData(StatusVideo.Falha, 7)]
    [InlineData(StatusVideo.Cancelado, 8)]
    public void ValoresNumericos_AlinhamComPersistencia(StatusVideo status, int esperado)
    {
        // Arrange / Act / Assert
        Assert.Equal(esperado, (int)status);
    }
}
