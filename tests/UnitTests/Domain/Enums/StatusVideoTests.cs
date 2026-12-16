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
    [InlineData(StatusVideo.ExtraindoFrames, 5)]
    [InlineData(StatusVideo.CriandoZip, 6)]
    [InlineData(StatusVideo.CancelamentoSolicitado, 7)]
    [InlineData(StatusVideo.Sucesso, 8)]
    [InlineData(StatusVideo.Falha, 9)]
    [InlineData(StatusVideo.Cancelado, 10)]
    public void ValoresNumericos_AlinhamComPersistencia(StatusVideo status, int esperado)
    {
        Assert.Equal(esperado, (int)status);
    }
}
