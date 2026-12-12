namespace HyRest.OnBase.WorkView;

/// <summary>The WorkView applications the user can see, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public class Applications : OnBaseItemTypeCollectionService<OnBaseWorkView, Application>
{
    internal Applications(OnBaseWorkView module) : base(module)
    {
    }

    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetApplications(token).ConfigureAwait(false);
        foreach (var item in col?.Items ?? [])
            Add(new Application(Module, item));
    }

    /// <inheritdoc />
    /// <remarks>The list already holds every detail OnBase offers, so the listed item is returned.</remarks>
    protected override Task<Application?> GetOne(string id, CancellationToken token = default)
        => Task.FromResult(FirstOrDefault(a => a.Id.ToString() == id));
}
