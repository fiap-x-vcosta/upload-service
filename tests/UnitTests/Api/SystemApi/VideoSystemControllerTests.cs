using Api.Controllers.SystemApi.Videos;
using Api.Presenters;
using Application.UseCases.Video.Queries.ObterVideo;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Api.SystemApi;

public sealed class VideoSystemControllerTests
{
    private readonly Mock<IMediator> _mediator = new();

    [Fact]
    public async Task Get_VideoExistente_Ok()
    {
        var videoId = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<ObterVideoQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObterVideoResult(
                videoId,
                Guid.NewGuid(),
                "a.mp4",
                StatusVideo.EmTriagem,
                null,
                null,
                null,
                null,
                null,
                DateTime.UtcNow));
        var controller = new VideoSystemController(_mediator.Object, new VideoSystemPresenter());

        var result = await controller.Get(videoId, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task Get_VideoInexistente_NotFound()
    {
        _mediator.Setup(m => m.Send(It.IsAny<ObterVideoQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ObterVideoResult?)null);
        var controller = new VideoSystemController(_mediator.Object, new VideoSystemPresenter());

        var result = await controller.Get(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }
}
