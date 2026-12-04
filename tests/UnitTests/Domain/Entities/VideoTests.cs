using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace UnitTests.Domain.Entities;

public sealed class VideoTests
{
    [Fact]
    public void Criar_ComUserIdValido_InicializaEmTriagem()
    {
        var userId = Guid.NewGuid();

        var video = Video.Criar(userId);

        Assert.NotEqual(Guid.Empty, video.Id);
        Assert.Equal(userId, video.UserId);
        Assert.Equal(StatusVideo.EmTriagem, video.Status);
        Assert.Null(video.MotivoFalha);
        Assert.Equal($"{userId}/{video.Id}/original", video.ObjectKeyOriginal);
        Assert.False(video.ThumbsDisponiveis);
        Assert.True(video.CriadoEm <= DateTime.UtcNow);
    }

    [Fact]
    public void ThumbObjectKey_UsaIndiceNoPath()
    {
        var userId = Guid.NewGuid();
        var video = Video.Criar(userId);

        var key = video.ThumbObjectKey(2);

        Assert.Equal($"{userId}/{video.Id}/thumbs/2.jpg", key);
    }

    [Fact]
    public void Criar_ComUserIdVazio_Lanca()
    {
        Assert.Throws<ArgumentException>(() => Video.Criar(Guid.Empty));
    }

    [Fact]
    public void FluxoTriagemSucesso_HabilitaThumbs()
    {
        var video = Video.Criar(Guid.NewGuid());
        video.MarcarEnfileirado();

        Assert.Equal(StatusVideo.Enfileirado, video.Status);
        Assert.True(video.ThumbsDisponiveis);
    }

    [Fact]
    public void RejeitarNaTriagem_DefineMotivo()
    {
        var video = Video.Criar(Guid.NewGuid());
        video.RejeitarNaTriagem("muito longo");

        Assert.Equal(StatusVideo.RejeitadoNaTriagem, video.Status);
        Assert.Equal("muito longo", video.MotivoFalha);
        Assert.False(video.ThumbsDisponiveis);
    }

    [Fact]
    public void SolicitarCancelamento_SoEmEstadosPermitidos()
    {
        var video = Video.Criar(Guid.NewGuid());
        video.MarcarEnfileirado();
        video.SolicitarCancelamento();

        Assert.Equal(StatusVideo.CancelamentoSolicitado, video.Status);
    }

    [Fact]
    public void SolicitarCancelamento_EmTriagem_Lanca()
    {
        var video = Video.Criar(Guid.NewGuid());
        Assert.Throws<BusinessRuleException>(() => video.SolicitarCancelamento());
    }

    [Fact]
    public void MarcarProcessando_APartirDeEnfileirado()
    {
        var video = Video.Criar(Guid.NewGuid());
        video.MarcarEnfileirado();
        video.MarcarProcessando();
        Assert.Equal(StatusVideo.Processando, video.Status);
    }

    [Fact]
    public void MarcarSucesso_E_Falha_E_Cancelado()
    {
        var ok = Video.Criar(Guid.NewGuid());
        ok.MarcarEnfileirado();
        ok.MarcarProcessando();
        ok.MarcarSucesso();
        Assert.Equal(StatusVideo.Sucesso, ok.Status);

        var falha = Video.Criar(Guid.NewGuid());
        falha.MarcarEnfileirado();
        falha.MarcarFalha("boom");
        Assert.Equal(StatusVideo.Falha, falha.Status);

        var cancel = Video.Criar(Guid.NewGuid());
        cancel.MarcarEnfileirado();
        cancel.MarcarCancelado();
        Assert.Equal(StatusVideo.Cancelado, cancel.Status);
    }
}
