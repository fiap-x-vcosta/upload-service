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
    private static readonly string[] ArquivoObrigatorioErrors = ["Arquivo obrigatório."];

    [HttpPost]
    public async Task<IActionResult> Upload(
        [FromForm(Name = "arquivo")] IFormFile? arquivo,
        CancellationToken cancellationToken)
    {
        if (arquivo is null || arquivo.Length == 0)
        {
            return BadRequest(new { errors = ArquivoObrigatorioErrors });
        }

        var userId = GetUserId();
        await using var stream = arquivo.OpenReadStream();
        var result = await mediator.Send(
            new AceitarUploadCommand(userId, arquivo.FileName, stream, arquivo.ContentType, arquivo.Length),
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

    [HttpGet("{videoId:guid}/thumbs/{index:int}")]
    public async Task<IActionResult> GetThumb(
        Guid videoId,
        int index,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var result = await mediator.Send(
            new ObterThumbQuery(userId, videoId, index),
            cancellationToken);
        return File(result.Content, result.ContentType);
    }

    [HttpPost("{videoId:guid}/cancelamento")]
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
