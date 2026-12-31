using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace UnitTests.Domain.Entities;

public sealed class VideoBranchTests
{
    [Fact]
    public void MarcarExtraindoFrames_ComCancelamentoSolicitado_NoOp()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarEnfileirado(300, 10, 1280, 720, 1024);
        video.SolicitarCancelamento();
        video.MarcarExtraindoFrames();
        Assert.Equal(StatusVideo.CancelamentoSolicitado, video.Status);
    }

    [Fact]
    public void MarcarFalhaAoPersistir_E_MotivoVazio()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.MarcarFalhaAoPersistir("storage");
        Assert.Equal(StatusVideo.FalhaAoPersistir, video.Status);
        var invalid = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        invalid.MarcarEmTriagem();
        Assert.Throws<ArgumentException>(() => invalid.RejeitarNaTriagem(" "));
    }

    [Fact]
    public void TransicoesInvalidas_Lancam()
    {
        var video = Video.Criar(Guid.NewGuid(), "video.mp4", 1024);
        video.MarcarEmTriagem();
        video.RejeitarNaTriagem("x");
        Assert.Throws<BusinessRuleException>(() => video.MarcarEnfileirado(300, 10, 1280, 720, 1024));
        Assert.Throws<BusinessRuleException>(() => video.MarcarSucesso());
    }

    [Fact]
    public void Outbox_MarkPublished_Idempotente()
    {
        var msg = OutboxMessage.Create(Guid.NewGuid(), "t", 1, DateTimeOffset.UtcNow, "{}");
        var at = DateTimeOffset.UtcNow;
        msg.MarkPublished(at);
        msg.MarkPublished(DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Equal(at, msg.PublishedAt);
    }
}
