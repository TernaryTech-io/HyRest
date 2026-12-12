namespace HyRest.OnBase.WorkView;

/// <summary>The classes of every application the user can see, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public class Classes : OnBaseItemTypeCollectionService<OnBaseWorkView, Class>
{
    internal Classes(OnBaseWorkView module) : base(module)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var byId = new Dictionary<long, Class>();
        foreach (var app in await Module.Applications.ToListAsync(token).ConfigureAwait(false))
        {
            var col = await Module.Service.GetClasses(app.Id.ToString(), token).ConfigureAwait(false);
            foreach (var model in col?.Items ?? [])
            {
                // A class can belong to more than one application; keep one instance.
                var cls = new Class(Module, model);
                if (!byId.TryGetValue(cls.Id, out var existing))
                    byId[cls.Id] = existing = cls;
                existing.ApplicationIds.Add(app.Id);
            }
        }
        foreach (var cls in byId.Values)
            Add(cls);
    }

    /// <inheritdoc />
    /// <remarks>The list already holds every detail OnBase offers, so the listed item is returned.</remarks>
    protected override Task<Class?> GetOne(string id, CancellationToken token = default)
        => Task.FromResult(FirstOrDefault(c => c.Id.ToString() == id));
}
