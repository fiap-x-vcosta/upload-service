using Api.Controllers.SystemApi.Usuarios;
using Api.Presenters;
using Api.ViewModels;
using Application.UseCases.Video.Queries.ObterUsoMensal;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Api.SystemApi;

public sealed class UsoSystemControllerTests
{
    [Fact]
    public async Task Get_DevolveUsoPorMes()
    {
        var userId = Guid.NewGuid();
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(new ObterUsoMensalQuery(userId, 1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObterUsoMensalResult(userId, [new UsoDoMes(new DateOnly(2026, 1, 1), 42)]));
        var controller = new UsoSystemController(mediator.Object, new UsoMensalPresenter());

        var result = await controller.Get(userId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<UsoMensalViewModel>(ok.Value);
        Assert.Equal(userId, body.UserId);
        var mes = Assert.Single(body.Meses);
        Assert.Equal("2026-01", mes.Mes);
        Assert.Equal(42, mes.BytesEnviados);
    }
}
