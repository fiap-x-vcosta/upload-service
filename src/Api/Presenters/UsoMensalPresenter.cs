using System.Globalization;
using Api.ViewModels;
using Application.UseCases.Video.Queries.ObterUsoMensal;

namespace Api.Presenters;

public sealed class UsoMensalPresenter
{
    public UsoMensalViewModel Present(ObterUsoMensalResult result) =>
        new()
        {
            UserId = result.UserId,
            Meses = result.Meses
                .Select(m => new UsoDoMesViewModel
                {
                    Mes = m.Mes.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    BytesEnviados = m.BytesEnviados
                })
                .ToList()
        };
}
