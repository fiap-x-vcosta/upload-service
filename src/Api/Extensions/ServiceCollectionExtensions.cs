using System.Text.Json.Serialization;
using Api.Presenters;
using Application.Services;
using BuildingBlocks.Http.Auth;
using BuildingBlocks.Http.ProblemDetails;
using Domain.Exceptions;
using Infrastructure.DependencyInjection;

namespace Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);

        services.AddScoped<VideoListPresenter>();
        services.AddScoped<VideoSystemPresenter>();
        services.AddScoped<UsoMensalPresenter>();
        services.AddScoped<CotaUpload>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(
                typeof(Application.UseCases.Video.Commands.CriarSessaoUpload.CriarSessaoUploadCommand).Assembly));

        services.AddBuildingBlocksJwtAuthentication(configuration);

        services.AddBuildingBlocksProblemDetails(options =>
        {
            options.Map<DomainNotFoundException>(StatusCodes.Status404NotFound, "Not Found");
            options.Map<KeyNotFoundException>(StatusCodes.Status404NotFound, "Not Found");
            options.Map<BusinessRuleException>(StatusCodes.Status409Conflict, "Conflict");
            options.Map<ArgumentException>(StatusCodes.Status400BadRequest, "Bad Request");
            options.Map<UnauthorizedAccessException>(StatusCodes.Status401Unauthorized, "Unauthorized");
            options.Map<LimitePlanoExcedidoException>(
                StatusCodes.Status422UnprocessableEntity,
                "Limite do plano excedido");
            options.Map<AssinaturaUnavailableException>(
                StatusCodes.Status503ServiceUnavailable,
                "Service Unavailable");
        });

        services.AddControllers(options =>
            {
                options.Filters.AddService<ProblemDetailsExceptionFilter>();
            })
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });
    }
}
