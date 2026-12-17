using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace UnitTests.Domain.Entities;

public sealed class VideoTests
{
    [Fact]
    public void Criar_ComUserIdValido_InicializaAguardandoUpload()
    {
        var userId = Guid.NewGuid();

        var video = Video.Criar(userId, "video.mp4");

        Assert.NotEqual(Guid.Empty, video.Id);
        Assert.Equal(userId, video.UserId);
        Assert.Equal(StatusVideo.AguardandoUpload, video.Status);
        Assert.Null(video.MotivoFalha);
        Assert.Equal($"{userId}/{video.Id}/original", video.ObjectKeyOriginal);
        Assert.True(video.CriadoEm <= DateTime.UtcNow);
    }

    [Fact]
    public void MarcarEmTriagem_APartirDeAguardandoUpload()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");

        video.MarcarEmTriagem();

        Assert.Equal(StatusVideo.EmTriagem, video.Status);
    }

    [Fact]
    public void Criar_ComNomeOriginal_PersisteNomeSemEspacosNasBordas()
    {
        var video = Video.Criar(Guid.NewGuid(), "  ferias.mp4 ");

        Assert.Equal("ferias.mp4", video.NomeOriginal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_ComNomeOriginalVazio_UsaPadrao(string? nomeOriginal)
    {
        var video = Video.Criar(Guid.NewGuid(), nomeOriginal);

        Assert.Equal(Video.NomeOriginalPadrao, video.NomeOriginal);
    }

    [Fact]
    public void Criar_ComNomeOriginalLongo_Trunca()
    {
        var video = Video.Criar(Guid.NewGuid(), new string('a', 300));

        Assert.Equal(Video.NomeOriginalMaxLength, video.NomeOriginal.Length);
    }

    [Fact]
    public void ThumbObjectKey_UsaIndiceNoPath()
    {
        var userId = Guid.NewGuid();
        var video = Video.Criar(userId, "video.mp4");

        var key = video.ThumbObjectKey(2);

        Assert.Equal($"{userId}/{video.Id}/thumbs/2.jpg", key);
    }

    [Fact]
    public void Criar_ComUserIdVazio_Lanca()
    {
        Assert.Throws<ArgumentException>(() => Video.Criar(Guid.Empty, "video.mp4"));
    }

    [Fact]
    public void FluxoTriagemSucesso_MarcaEnfileirado()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);

        Assert.Equal(StatusVideo.Enfileirado, video.Status);
        Assert.Equal(300, video.TotalFrames);
        Assert.Equal(10, video.DurationSeconds);
        Assert.Equal(1280, video.Width);
        Assert.Equal(720, video.Height);
        Assert.Equal(1024, video.SizeBytes);
    }

    [Fact]
    public void RejeitarNaTriagem_DefineMotivo()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        video.RejeitarNaTriagem("muito longo");

        Assert.Equal(StatusVideo.RejeitadoNaTriagem, video.Status);
        Assert.Equal("muito longo", video.MotivoFalha);
    }

    [Fact]
    public void SolicitarCancelamento_SoEmEstadosPermitidos()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        video.SolicitarCancelamento();

        Assert.Equal(StatusVideo.CancelamentoSolicitado, video.Status);
    }

    [Fact]
    public void SolicitarCancelamento_EmTriagem_Lanca()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        Assert.Throws<BusinessRuleException>(() => video.SolicitarCancelamento());
    }

    [Fact]
    public void CancelarSessaoAguardandoUpload_MarcaCancelado()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.CancelarSessaoAguardandoUpload();
        Assert.Equal(StatusVideo.Cancelado, video.Status);
    }

    [Fact]
    public void CancelarSessaoAguardandoUpload_EmTriagem_Lanca()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        Assert.Throws<BusinessRuleException>(() => video.CancelarSessaoAguardandoUpload());
    }

    [Fact]
    public void GarantirAguardandoUploadParaRetomada_Ok()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.GarantirAguardandoUploadParaRetomada();
        Assert.Equal(StatusVideo.AguardandoUpload, video.Status);
    }

    [Fact]
    public void MarcarExtraindoFrames_APartirDeEnfileirado()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4");
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        video.MarcarExtraindoFrames();
        Assert.Equal(StatusVideo.ExtraindoFrames, video.Status);
    }

    [Fact]
    public void MarcarSucesso_E_Falha_E_Cancelado()
    {
        var ok = Video.Criar(Guid.NewGuid(), "video.mp4");
        ok.MarcarEmTriagem();
        ok.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        ok.MarcarExtraindoFrames();
        ok.MarcarSucesso();
        Assert.Equal(StatusVideo.Sucesso, ok.Status);

        var falha = Video.Criar(Guid.NewGuid(), "video.mp4");
        falha.MarcarEmTriagem();
        falha.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        falha.MarcarFalha("boom");
        Assert.Equal(StatusVideo.Falha, falha.Status);

        var cancel = Video.Criar(Guid.NewGuid(), "video.mp4");
        cancel.MarcarEmTriagem();
        cancel.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        cancel.MarcarCancelado();
        Assert.Equal(StatusVideo.Cancelado, cancel.Status);
    }
}
