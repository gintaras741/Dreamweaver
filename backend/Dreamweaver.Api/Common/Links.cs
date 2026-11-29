namespace Dreamweaver.Api.Common;

/// <summary>A hypermedia link: where to send the request and with which HTTP method.</summary>
public sealed record Link(string Href, string Method);

/// <summary>Builds the HAL-style <c>_links</c> object of a resource.</summary>
public sealed class LinksBuilder
{
    private readonly Dictionary<string, Link> links = [];

    public LinksBuilder Add(string rel, string? href, string method = "GET")
    {
        if (href is not null)
        {
            links[rel] = new Link(href, method);
        }

        return this;
    }

    public LinksBuilder AddIf(bool condition, string rel, string? href, string method) =>
        condition ? Add(rel, href, method) : this;

    /// <summary>Adds self / prev / next for a paginated list.</summary>
    public LinksBuilder AddPaging(Func<int, string?> hrefForPage, int page, int pageSize, int totalCount)
    {
        Add("self", hrefForPage(page));

        var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        if (page > 1)
        {
            Add("prev", hrefForPage(Math.Min(page - 1, lastPage)));
        }

        if ((long)page * pageSize < totalCount)
        {
            Add("next", hrefForPage(page + 1));
        }

        return this;
    }

    public IReadOnlyDictionary<string, Link> Build() => links;
}
