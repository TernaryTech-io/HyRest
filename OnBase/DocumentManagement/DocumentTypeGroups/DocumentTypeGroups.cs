using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>The document type groups, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public sealed class DocumentTypeGroups : OnBaseItemTypeCollectionService<OnBaseCore, DocumentTypeGroup>
{
    internal DocumentTypeGroups(OnBaseCore core) : base(core)
    {

    }
    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetDocumentTypeGroups(token);
        col?.Items
                .Select(i => new DocumentTypeGroup(Module, i))
                .ToList()
                .ForEach(i => Add(i));
    }
    /// <inheritdoc />
    protected override async Task<DocumentTypeGroup?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetDocumentTypeGroup(id, token);
        if (model != null)
            return new DocumentTypeGroup(Module, model);
        return null;
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
