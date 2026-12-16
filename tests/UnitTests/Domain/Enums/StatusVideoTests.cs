using Domain.Enums;

namespace UnitTests.Domain.Enums;

public sealed class StatusVideoTests
{
    [Theory]
    [InlineData(StatusVideo.AguardandoUpload, 0)]
    [InlineData(StatusVideo.EmTriagem, 1)]
    [InlineData(StatusVideo.RejeitadoNaTriagem, 2)]
    [InlineData(StatusVideo.FalhaAoPersistir, 3)]
    [InlineData(StatusVideo.Enfileirado, 4)]
    [InlineData(StatusVideo.Processando, 5)]
    [InlineData(StatusVideo.CancelamentoSolicitado, 6)]
    [InlineData(StatusVideo.Sucesso, 7)]
    [InlineData(StatusVideo.Falha, 8)]
    [InlineData(StatusVideo.Cancelado, 9)]
    public void ValoresNumericos_AlinhamComPersistencia(StatusVideo status, int esperado)
    {
        Assert.Equal(esperado, (int)status);
    }
}
