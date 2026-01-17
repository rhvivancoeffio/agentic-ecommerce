using MediatR;
using Application.Catalog.Queries;

namespace Server.Catalog.Endpoints;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/catalog").WithTags("Catalog");

        group.MapGet("/", async (
            IMediator mediator,
            string? searchTerm = null,
            int page = 1,
            int pageSize = 20) =>
        {
            var query = new GetCatalogQuery(searchTerm, page, pageSize);
            var result = await mediator.Send(query);
            return Results.Ok(result);
        })
        .WithName("GetCatalog")
        .WithSummary("Obtiene el catálogo de productos")
        .WithDescription("Retorna una lista paginada de productos desde VTEX")
        .Produces<Application.Catalog.Dtos.CatalogResultDto>(StatusCodes.Status200OK);
    }
}
