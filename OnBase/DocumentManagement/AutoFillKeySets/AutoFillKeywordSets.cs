using HyRest.Utilities;

namespace HyRest.OnBase.Core;
/// <summary>The autofill keyword sets, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public sealed class AutoFillKeywordSets : OnBaseItemTypeCollectionService<OnBaseCore, AutoFillKeywordSet>
{
    internal AutoFillKeywordSets(OnBaseCore core) : base(core){}
    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetAutoFillKeywordSets(token);
        col?.Items
                .Select(i => new AutoFillKeywordSet(Module, i))
                .ToList()
                .ForEach(i => Add(i));
    }
    /// <inheritdoc />
    protected override async Task<AutoFillKeywordSet?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetAutoFillKeywordSet(id, token);
        if(model != null)
            return new AutoFillKeywordSet(Module, model);
        return null;               
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
