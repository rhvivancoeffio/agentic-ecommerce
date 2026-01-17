using MediatR;
using Application.Catalog.Dtos;

namespace Application.Catalog.Queries;

public record GetCatalogListQuery(
    string ShopKey,
    string? Category = null,
    string? SearchTerm = null,
    int Page = 1,
    int PageSize = 20
) : IRequest<CatalogListResultDto>;
