using System.Security.Claims;
using Api.Controllers.Business.Videos;
using Api.Presenters;
using Application.UseCases.Video.Commands.CriarSessaoUpload;
using Application.UseCases.Video.Commands.RetomarUpload;
using Application.UseCases.Video.Commands.SolicitarCancelamento;
using Application.UseCases.Video.Queries.ListarVideos;
using Application.UseCases.Video.Queries.ObterThumb;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Api;

public sealed class VideosControllerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly VideosController _controller;

    public VideosControllerTests()
    {
        _controller = new VideosController(_mediator.Object, new VideoListPresenter());
        var userId = Guid.NewGuid();
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("sub", userId.ToString("D"))
                ], "test"))
            }
        };
    }

    [Fact]
    public async Task CriarSessao_Accepted()
    {
        var videoId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(15);
        _mediator.Setup(m => m.Send(It.IsAny<CriarSessaoUploadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CriarSessaoUploadResult(videoId, "https://signed", expiresAt));

        var result = await _controller.CriarSessao(
            new CriarSessaoUploadRequest { NomeOriginal = "a.mp4", ContentType = "video/mp4", TamanhoBytes = 1024 },
            CancellationToken.None);

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.NotNull(accepted.Value);
        _mediator.Verify(m => m.Send(
            It.Is<CriarSessaoUploadCommand>(c =>
                c.NomeOriginal == "a.mp4" && c.ContentType == "video/mp4" && c.TamanhoBytes == 1024),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CriarSessao_SomenteTamanho_Accepted()
    {
        _mediator.Setup(m => m.Send(It.IsAny<CriarSessaoUploadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CriarSessaoUploadResult(Guid.NewGuid(), "https://signed", DateTimeOffset.UtcNow));

        var result = await _controller.CriarSessao(
            new CriarSessaoUploadRequest { TamanhoBytes = 1024 },
            CancellationToken.None);

        Assert.IsType<AcceptedResult>(result);
        _mediator.Verify(m => m.Send(
            It.Is<CriarSessaoUploadCommand>(c => c.NomeOriginal == null && c.ContentType == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CriarSessao_RequestNull_Lanca()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.CriarSessao(null, CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task CriarSessao_TamanhoBytesInvalido_Lanca(long? tamanhoBytes)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.CriarSessao(
                new CriarSessaoUploadRequest { NomeOriginal = "a.mp4", TamanhoBytes = tamanhoBytes },
                CancellationToken.None));
    }

    [Fact]
    public async Task CriarSessao_ComNameIdentifierClaim_Accepted()
    {
        var userId = Guid.NewGuid();
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString("D"))
                ], "test"))
            }
        };
        _mediator.Setup(m => m.Send(It.IsAny<CriarSessaoUploadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CriarSessaoUploadResult(Guid.NewGuid(), "https://signed", DateTimeOffset.UtcNow));

        var result = await _controller.CriarSessao(
            new CriarSessaoUploadRequest { NomeOriginal = "b.mp4", TamanhoBytes = 1024 },
            CancellationToken.None);

        Assert.IsType<AcceptedResult>(result);
        _mediator.Verify(m => m.Send(
            It.Is<CriarSessaoUploadCommand>(c => c.UserId == userId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CriarSessao_SemSubject_Lanca()
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([], "test"))
            }
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _controller.CriarSessao(null, CancellationToken.None));
    }

    [Fact]
    public async Task List_Ok()
    {
        _mediator.Setup(m => m.Send(It.IsAny<ListarVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListarVideosResult([], null, null, 0, 0, 10));

        var result = await _controller.List(10, null, null, null, null, CancellationToken.None);
        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task List_ComSortAscNomeEStatus_EnviaQueryTipada()
    {
        ListarVideosQuery? captured = null;
        _mediator.Setup(m => m.Send(It.IsAny<ListarVideosQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ListarVideosResult>, CancellationToken>((req, _) => captured = (ListarVideosQuery)req)
            .ReturnsAsync(new ListarVideosResult([], null, null, 0, 0, 20));

        var result = await _controller.List(
            20,
            "cur",
            "criadoEm:asc",
            "  Meu Vídeo ",
            ["Sucesso", "Falha"],
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(captured);
        Assert.True(captured!.Ascending);
        Assert.Equal("cur", captured.Cursor);
        Assert.Equal("meuvídeo", captured.NomeNormalizado);
        Assert.Equal(2, captured.Statuses.Count);
    }

    [Fact]
    public async Task List_SortInvalido_Lanca()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.List(20, null, "criadoEm:lateral", null, null, CancellationToken.None));
    }

    [Fact]
    public async Task List_NomeLongoDemais_Lanca()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.List(20, null, null, new string('a', 256), null, CancellationToken.None));
    }

    [Fact]
    public async Task List_StatusInvalido_Lanca()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.List(20, null, null, null, ["NaoExiste"], CancellationToken.None));
    }

    [Fact]
    public async Task List_SortDescPadrao_ENomeVazioAposNormalizar()
    {
        ListarVideosQuery? captured = null;
        _mediator.Setup(m => m.Send(It.IsAny<ListarVideosQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ListarVideosResult>, CancellationToken>((req, _) => captured = (ListarVideosQuery)req)
            .ReturnsAsync(new ListarVideosResult([], null, null, 0, 0, 20));

        await _controller.List(20, null, "criadoEm:desc", "!!!", null, CancellationToken.None);

        Assert.NotNull(captured);
        Assert.False(captured!.Ascending);
        Assert.Null(captured.NomeNormalizado);
    }

    [Fact]
    public async Task GetThumb_FileResult()
    {
        _mediator.Setup(m => m.Send(It.IsAny<ObterThumbQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObterThumbResult(new MemoryStream([1]), "image/jpeg"));

        var result = await _controller.GetThumb(Guid.NewGuid(), 2, CancellationToken.None);
        Assert.IsType<FileStreamResult>(result);
    }

    [Fact]
    public async Task Cancel_Accepted()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SolicitarCancelamentoCommand>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _controller.Cancel(Guid.NewGuid(), CancellationToken.None);
        Assert.IsType<AcceptedResult>(result);
    }

    [Fact]
    public async Task RetomarUpload_Ok()
    {
        var videoId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(15);
        _mediator.Setup(m => m.Send(It.IsAny<RetomarUploadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RetomarUploadResult(videoId, "https://signed", expiresAt));

        var result = await _controller.RetomarUpload(
            videoId,
            new RetomarUploadRequest { ContentType = "video/mp4", TamanhoBytes = 2048 },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
        _mediator.Verify(m => m.Send(
            It.Is<RetomarUploadCommand>(c => c.VideoId == videoId && c.TamanhoBytes == 2048),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task RetomarUpload_TamanhoBytesInvalido_Lanca(long? tamanhoBytes)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.RetomarUpload(
                Guid.NewGuid(),
                new RetomarUploadRequest { ContentType = "video/mp4", TamanhoBytes = tamanhoBytes },
                CancellationToken.None));
    }

    [Fact]
    public async Task RetomarUpload_RequestNull_Lanca()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _controller.RetomarUpload(Guid.NewGuid(), null, CancellationToken.None));
    }
}
