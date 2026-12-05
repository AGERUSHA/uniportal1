using Microsoft.EntityFrameworkCore;

namespace UniPortal.Infrastructure;

/// <summary>Бір беттің жазбалары және беттеу мәліметі (кез келген тип үшін).</summary>
public sealed class PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required int TotalItems { get; init; }

    public int TotalPages => Math.Max(1, (TotalItems + PageSize - 1) / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public static class PagingExtensions
{
    /// <summary>
    /// Сұрауды бетке бөледі. Маңызды: query бұған дейін OrderBy арқылы сұрыпталған болуы керек,
    /// әйтпесе Skip/Take нәтижесі тұрақсыз (жазба екі бетте қайталануы не жоғалуы мүмкін).
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IOrderedQueryable<T> query, int page, int pageSize)
    {
        var total = await query.CountAsync();
        var lastPage = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, lastPage); // 1-ден кем емес, соңғы беттен артық емес

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<T> { Items = items, Page = page, PageSize = pageSize, TotalItems = total };
    }
}
