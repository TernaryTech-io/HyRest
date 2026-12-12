using HyRest.Utilities;

namespace HyRest.OnBase.Core;
/// <summary>The file types, fetched from OnBase on first use. Look items up by id, name or system name.</summary>
public sealed class FileTypes : OnBaseItemTypeCollectionService<OnBaseCore, FileType>
{
    internal FileTypes(OnBaseCore core) : base(core)
    {
        
    }
    /// <summary>The file type OnBase considers the best match for a file extension, or <see langword="null"/> if none fits.</summary>
    /// <param name="extension">The extension, with or without the leading dot.</param>
    public FileType? BestGuess(string extension)
        => Sync(ct => BestGuessAsync(extension, ct));

    /// <inheritdoc cref="BestGuess"/>
    public async Task<FileType?> BestGuessAsync(string extension, CancellationToken token = default)
    {
        var model = await Module.Service.GetBestGuessFileType(extension.TrimStart('.'), token).ConfigureAwait(false);
        return model?.Id is { } id ? await FindAsync(id, token).ConfigureAwait(false) : null;
    }
    /// <inheritdoc />
    protected override async Task GetCollection(CancellationToken token = default)
    {
        var col = await Module.Service.GetFileTypes(token);
        col?.Items
                .Select(i => new FileType(Module, i))
                .ToList()
                .ForEach(i => Add(i));
    }
    /// <inheritdoc />
    protected override async Task<FileType?> GetOne(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetFileType(id, token);
        if (model != null)
            return new FileType(Module, model);
        return null;
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
