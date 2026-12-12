namespace HyRest.OnBase.WorkView;

/// <summary>
/// The attributes of every class the user can see, fetched from OnBase on first use. Look items up by id, name or system name.
/// </summary>
/// <remarks>
/// Loading it reads the attributes of every class. To work with one class, prefer <see cref="Class.Attributes"/>,
/// which shares the same instances.
/// </remarks>
public class Attributes : OnBaseItemTypeCollectionService<OnBaseWorkView, Attribute>
{
    internal Attributes(OnBaseWorkView module) : base(module)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        foreach (var cls in await Module.Classes.ToListAsync(token).ConfigureAwait(false))
            foreach (var attribute in await cls.GetAttributesAsync(token).ConfigureAwait(false))
                AddOrUpdate(attribute);
    }

    /// <inheritdoc />
    /// <remarks>The list already holds every detail OnBase offers, so the listed item is returned.</remarks>
    protected override Task<Attribute?> GetOne(string id, CancellationToken token = default)
        => Task.FromResult(FirstOrDefault(a => a.DataAddress == id));
}
