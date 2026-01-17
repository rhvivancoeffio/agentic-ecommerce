using MediatR;
using Application.ProductRequests.Commands;
using Application.ProductRequests.Queries;

namespace Server.Requests.Endpoints;

public static class RequestsEndpoints
{
    public static void MapRequestsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/requests").WithTags("Product Requests");

        // Create a new product request
        group.MapPost("/", async (IMediator mediator, CreateProductRequestCommand command) =>
        {
            var requestId = await mediator.Send(command);
            return Results.Ok(new { RequestId = requestId });
        })
        .WithName("CreateProductRequest")
        .WithSummary("Crea una nueva solicitud de producto")
        .WithDescription("Crea una solicitud de precio para un producto específico")
        .Produces<object>(StatusCodes.Status200OK);

        // Get user requests
        group.MapGet("/user/{userEmail}", async (IMediator mediator, string userEmail) =>
        {
            var query = new GetUserRequestsQuery(userEmail);
            var result = await mediator.Send(query);
            return Results.Ok(result);
        })
        .WithName("GetUserRequests")
        .WithSummary("Obtiene las solicitudes de un usuario")
        .WithDescription("Retorna todas las solicitudes de productos realizadas por un usuario")
        .Produces<Application.ProductRequests.Dtos.ProductRequestDto[]>(StatusCodes.Status200OK);

        // Get requests by session ID
        group.MapGet("/session/{sessionId}", async (IMediator mediator, string sessionId) =>
        {
            var query = new GetRequestsBySessionIdQuery(sessionId);
            var result = await mediator.Send(query);
            return Results.Ok(result);
        })
        .WithName("GetRequestsBySessionId")
        .WithSummary("Obtiene las solicitudes por session ID")
        .WithDescription("Retorna todas las solicitudes de productos para una sesión específica de ChatGPT")
        .Produces<Application.ProductRequests.Dtos.ProductRequestDto[]>(StatusCodes.Status200OK);

        // Update a product request
        group.MapPut("/{requestId}", async (
            IMediator mediator,
            Guid requestId,
            UpdateProductRequestCommand command) =>
        {
            if (requestId != command.RequestId)
                return Results.BadRequest();

            await mediator.Send(command);
            return Results.NoContent();
        })
        .WithName("UpdateProductRequest")
        .WithSummary("Actualiza una solicitud de producto")
        .WithDescription("Actualiza el precio sugerido de una solicitud pendiente")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status400BadRequest);

        // Delete a product request
        group.MapDelete("/{requestId}", async (IMediator mediator, Guid requestId) =>
        {
            var command = new DeleteProductRequestCommand(requestId);
            await mediator.Send(command);
            return Results.NoContent();
        })
        .WithName("DeleteProductRequest")
        .WithSummary("Elimina una solicitud de producto")
        .WithDescription("Elimina una solicitud de producto existente")
        .Produces(StatusCodes.Status204NoContent);
    }
}
