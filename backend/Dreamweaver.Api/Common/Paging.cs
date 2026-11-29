using System.Text.Json.Serialization;
using FluentValidation;

namespace Dreamweaver.Api.Common;

/// <summary>Response envelope for every list endpoint.</summary>
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    [property: JsonPropertyName("_links")] IReadOnlyDictionary<string, Link> Links);

/// <summary>Query parameters shared by paginated endpoints.</summary>
public interface IPagedQuery
{
    int Page { get; }

    int PageSize { get; }
}

public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    // Keeps (page - 1) * pageSize far away from int overflow.
    public const int MaxPage = 1_000_000;

    public static int Skip(this IPagedQuery query) => (query.Page - 1) * query.PageSize;

    /// <summary>Out-of-range paging values are rejected with 422 (not clamped).</summary>
    public static void AddPagingRules<T>(this AbstractValidator<T> validator)
        where T : IPagedQuery
    {
        validator.RuleFor(x => x.Page).InclusiveBetween(1, MaxPage);
        validator.RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize);
    }
}
