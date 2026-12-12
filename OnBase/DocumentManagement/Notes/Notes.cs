

using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>Notes, looked up by id.</summary>
public class Notes : OnBaseItemCollectionService<OnBaseCore, Note>
{
    internal Notes(OnBaseCore core) : base(core)
    {

    }
    /// <summary>The note with this id, or <see langword="null"/>.</summary>
    public async Task<Note?> GetAsync(string id, CancellationToken token = default)
    {
        var model = await Module.Service.GetNote(id, token);
        if (model != null)
        {
            return new Note(Module, model);
        }
        else
            return null;
    }
    /// <summary>Saves a change to a note and returns the updated note.</summary>
    public async Task<Note?> UpdateAsync(string id, UpdateNoteProperties properties, CancellationToken token = default)
    {
        var model = await Module.Service.PatchNote(id, properties,token);
        if (model != null)
            return new Note(Module, model);
        return null;
    }
    /// <summary>Deletes a note.</summary>
    public Task DeleteAsync(string id, CancellationToken token = default)
        => Module.Service.DeleteNote(id, token);
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
