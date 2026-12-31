using Api.Presenters;
using Application.UseCases.Video.Queries.ObterUsoMensal;
using BuildingBlocks.Http.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.SystemApi.Usuarios;

[ApiController]
[AllowAnonymous]
[ServiceKeyAuthorize]
[Route("system/upload/usuarios/{userId:guid}/uso")]
public sealed class UsoSystemController(IMediator mediator, UsoMensalPresenter presenter) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        Guid userId,
        CancellationToken cancellationToken,
        [FromQuery] int meses = 1)
    {
        var uso = await mediator.Send(new ObterUsoMensalQuery(userId, meses), cancellationToken);
        return Ok(presenter.Present(uso));
    }
}
