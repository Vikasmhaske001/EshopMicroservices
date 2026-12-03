using BuildingBlocks.Pagination;
using Marten.Pagination;

namespace Catalog.Api.Products.GetProducts;

public record GetProductsQuery(
    int PageNumber,
    int PageSize,
    string? Category,
    string? Search,
    string? SortBy,
    string? SortDirection) : IQuery<GetProductsResult>;

public record GetProductsResult(PaginatedResult<Product> Products);

public class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, PaginationDefaults.MaxPageSize)
            .WithMessage($"PageSize must be between 1 and {PaginationDefaults.MaxPageSize}.");

        RuleFor(x => x.SortBy)
            .Must(BeValidSortField)
            .WithMessage("sortBy must be one of: name, price.");

        RuleFor(x => x.SortDirection)
            .Must(BeValidSortDirection)
            .WithMessage("sortDirection must be 'asc' or 'desc'.");
    }

    private static bool BeValidSortField(string? sortBy)
    {
        if (string.IsNullOrEmpty(sortBy))
        {
            return true;
        }

        string value = sortBy.ToLowerInvariant();
        return value == "name" || value == "price";
    }

    private static bool BeValidSortDirection(string? sortDirection)
    {
        if (string.IsNullOrEmpty(sortDirection))
        {
            return true;
        }

        string value = sortDirection.ToLowerInvariant();
        return value == "asc" || value == "desc";
    }
}

public class GetProductsQueryHandler : IQueryHandler<GetProductsQuery, GetProductsResult>
{
    private readonly IDocumentSession _session;

    public GetProductsQueryHandler(IDocumentSession session)
    {
        _session = session;
    }

    public async Task<GetProductsResult> Handle(GetProductsQuery query, CancellationToken cancellationToken)
    {
        IQueryable<Product> products = _session.Query<Product>();

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            products = products.Where(p => p.Categories.Contains(query.Category));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            products = products.Where(p => p.Name.Contains(query.Search, StringComparison.OrdinalIgnoreCase));
        }

        products = ApplySorting(products, query.SortBy, query.SortDirection);

        IPagedList<Product> page = await products.ToPagedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        PaginatedResult<Product> result = new PaginatedResult<Product>(
            (int)page.PageNumber,
            (int)page.PageSize,
            page.TotalItemCount,
            page);

        return new GetProductsResult(result);
    }

    private static IQueryable<Product> ApplySorting(IQueryable<Product> products, string? sortBy, string? sortDirection)
    {
        bool sortByPrice = string.Equals(sortBy, "price", StringComparison.OrdinalIgnoreCase);
        bool descending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        if (sortByPrice)
        {
            if (descending)
            {
                return products.OrderByDescending(p => p.Price);
            }

            return products.OrderBy(p => p.Price);
        }

        if (descending)
        {
            return products.OrderByDescending(p => p.Name);
        }

        return products.OrderBy(p => p.Name);
    }
}
