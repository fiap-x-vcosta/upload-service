using System.Security.Claims;
using Api.Controllers.Business.Videos;
using Api.Presenters;
using Application.UseCases.Video.Commands.AceitarUpload;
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
    public async Task Upload_SemArquivo_BadRequest()
    {
        var result = await _controller.Upload(null, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Upload_ComArquivo_Accepted()
    {
        var videoId = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<AceitarUploadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AceitarUploadResult(videoId));

        var file = new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "arquivo", "a.mp4")
        {
            Headers = new HeaderDictionary(),
            ContentType = "video/mp4"
        };

        var result = await _controller.Upload(file, CancellationToken.None);
        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.NotNull(accepted.Value);
        _mediator.Verify(m => m.Send(
            It.Is<AceitarUploadCommand>(c => c.NomeOriginal == "a.mp4"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task List_Ok()
    {
        _mediator.Setup(m => m.Send(It.IsAny<ListarVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListarVideosResult([], null));

        var result = await _controller.List(10, null, CancellationToken.None);
        Assert.IsType<OkObjectResult>(result);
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
}
