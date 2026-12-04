using System.Security.Claims;
using Api.Presenters;
using Application.UseCases.Video.Commands.AceitarUpload;
using Application.UseCases.Video.Commands.SolicitarCancelamento;
using Application.UseCases.Video.Queries.ListarVideos;
using Application.UseCases.Video.Queries.ObterThumb;
using BuildingBlocks.Http.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.Business.Videos;

[ApiController]
[Authorize(Policy = AuthPolicies.UsuarioJwt)]
[Route("upload/videos")]
public sealed class VideosController(IMediator mediator, VideoListPresenter listPresenter) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { errors = new[] { "Arquivo obrigatório." } });
        }

        var userId = GetUserId();
        await using var stream = file.OpenReadStream();
        var result = await mediator.Send(
            new AceitarUploadCommand(userId, stream, file.ContentType, file.Length),
            cancellationToken);

        return Accepted(new { videoId = result.VideoId });
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int limit = 20,
        [FromQuery] string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var result = await mediator.Send(new ListarVideosQuery(userId, limit, cursor), cancellationToken);
        return Ok(listPresenter.Present(result));
    }

    [HttpGet("{videoId:guid}/thumbs/{*tag}")]
    public async Task<IActionResult> GetThumb(
        Guid videoId,
        string tag,
        CancellationToken cancellationToken)
    {
        var decodedTag = Uri.UnescapeDataString(tag);
        var userId = GetUserId();
        var result = await mediator.Send(
            new ObterThumbQuery(userId, videoId, decodedTag),
            cancellationToken);
        return File(result.Content, result.ContentType);
    }

    [HttpPost("{videoId:guid}/cancelamentos")]
    public async Task<IActionResult> Cancel(Guid videoId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        await mediator.Send(new SolicitarCancelamentoCommand(userId, videoId), cancellationToken);
        return Accepted();
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(UsuarioJwtClaims.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
        {
            throw new UnauthorizedAccessException("Token sem subject válido.");
        }

        return userId;
    }
}
