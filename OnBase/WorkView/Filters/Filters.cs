namespace HyRest.OnBase.WorkView;

/// <summary>
/// The filters of every class the user can see, fetched from OnBase on first use. Look items up by id, name or system name.
/// </summary>
/// <remarks>Loading it reads the filters of every class. To work with one class, prefer <see cref="Class.Filters"/>.</remarks>
public class Filters : OnBaseItemTypeCollectionService<OnBaseWorkView, Filter>
{
    internal Filters(OnBaseWorkView module) : base(module)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        foreach (var cls in await Module.Classes.ToListAsync(token).ConfigureAwait(false))
            foreach (var filter in await cls.GetFiltersAsync(token).ConfigureAwait(false))
                AddOrUpdate(filter);
    }

    /// <inheritdoc />
    /// <remarks>A filter fetches its own details on first use, so the listed item is returned.</remarks>
    protected override Task<Filter?> GetOne(string id, CancellationToken token = default)
        => Task.FromResult(FirstOrDefault(f => f.Id.ToString() == id));
}
