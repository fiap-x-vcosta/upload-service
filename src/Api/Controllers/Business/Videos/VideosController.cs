using System.Security.Claims;
using Api.Presenters;
using Application.UseCases.Video.Commands.CriarSessaoUpload;
using Application.UseCases.Video.Commands.RetomarUpload;
using Application.UseCases.Video.Commands.SolicitarCancelamento;
using Application.UseCases.Video.Queries.ListarVideos;
using Application.UseCases.Video.Queries.ObterThumb;
using BuildingBlocks.Http.Auth;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;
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
    public async Task<IActionResult> CriarSessao(
        [FromBody] CriarSessaoUploadRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var result = await mediator.Send(
            new CriarSessaoUploadCommand(
                userId,
                request?.NomeOriginal,
                request?.ContentType,
                ParseTamanhoBytes(request?.TamanhoBytes)),
            cancellationToken);

        return Accepted(new
        {
            videoId = result.VideoId,
            uploadUrl = result.UploadUrl,
            expiresAt = result.ExpiresAt
        });
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int limit = 20,
        [FromQuery] string? cursor = null,
        [FromQuery] string? sort = null,
        [FromQuery] string? nome = null,
        [FromQuery] string[]? status = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        var ascending = ParseSort(sort);
        var nomeNormalizado = ParseNome(nome);
        var statuses = ParseStatuses(status);
        var result = await mediator.Send(
            new ListarVideosQuery(userId, limit, cursor, ascending, nomeNormalizado, statuses),
            cancellationToken);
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

    [HttpPost("{videoId:guid}/retomada-upload")]
    public async Task<IActionResult> RetomarUpload(
        Guid videoId,
        [FromBody] RetomarUploadRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var result = await mediator.Send(
            new RetomarUploadCommand(
                userId,
                videoId,
                request?.ContentType,
                ParseTamanhoBytes(request?.TamanhoBytes)),
            cancellationToken);

        return Ok(new
        {
            videoId = result.VideoId,
            uploadUrl = result.UploadUrl,
            expiresAt = result.ExpiresAt
        });
    }

    private static long ParseTamanhoBytes(long? tamanhoBytes) =>
        tamanhoBytes is > 0
            ? tamanhoBytes.Value
            : throw new ArgumentException("tamanhoBytes é obrigatório e deve ser maior que zero.");

    private static bool ParseSort(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort) || sort == "criadoEm:desc")
        {
            return false;
        }

        if (sort == "criadoEm:asc")
        {
            return true;
        }

        throw new ArgumentException("sort inválido.");
    }

    private static string? ParseNome(string? nome)
    {
        if (nome is null)
        {
            return null;
        }

        if (nome.Length > Video.NomeOriginalMaxLength)
        {
            throw new ArgumentException("nome inválido.");
        }

        return NomeParaFiltro.Normalizar(nome);
    }

    private static IReadOnlyList<StatusVideo> ParseStatuses(string[]? status)
    {
        if (status is null || status.Length == 0)
        {
            return [];
        }

        var list = new List<StatusVideo>(status.Length);
        foreach (var raw in status)
        {
            if (string.IsNullOrWhiteSpace(raw)
                || !Enum.TryParse<StatusVideo>(raw.Trim(), ignoreCase: false, out var value)
                || !Enum.IsDefined(value))
            {
                throw new ArgumentException("status inválido.");
            }

            list.Add(value);
        }

        return list;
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
