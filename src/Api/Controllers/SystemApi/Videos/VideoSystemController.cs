using Api.Presenters;
using Application.UseCases.Video.Queries.ObterVideo;
using BuildingBlocks.Http.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.SystemApi.Videos;

[ApiController]
[AllowAnonymous]
[ServiceKeyAuthorize]
[Route("system/upload/videos")]
public sealed class VideoSystemController(IMediator mediator, VideoSystemPresenter presenter) : ControllerBase
{
    [HttpGet("{videoId:guid}")]
    public async Task<IActionResult> Get(Guid videoId, CancellationToken cancellationToken)
    {
        var video = await mediator.Send(new ObterVideoQuery(videoId), cancellationToken);
        if (video is null)
        {
            return NotFound();
        }

        return Ok(presenter.Present(video));
    }
}
