using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>The locks held on a document.</summary>
public sealed class DocumentLocks : OnBaseBaseCollectionService<OnBaseCore, DocumentLock>
{
    private readonly DocumentModel _doc;
    internal DocumentLocks(OnBaseCore core, DocumentModel doc) : base(core)
    {
        _doc = doc;
    }
    /// <summary>Locks the document.</summary>
    public void CreateDocumentLock(LockType lockType)
        => Sync(_ => CreateDocumentLockAsync(lockType));
    /// <summary>Locks the document.</summary>
    public Task CreateDocumentLockAsync(LockType lockType, CancellationToken token = default)
        => Module.Service.CreateDocumentLock(_doc.Id, lockType, token);
    /// <summary>Releases a lock on the document.</summary>
    public void DeleteDocumentLock(LockType lockType)
        => Sync(_ => DeleteDocumentLockAsync(lockType));
    /// <summary>Releases a lock on the document.</summary>
    public Task DeleteDocumentLockAsync(LockType lockType, CancellationToken token = default)
        => Module.Service.DeleteDocumentLock(_doc.Id, lockType, token);
    /// <summary>Fetches the document's locks again.</summary>
    public async Task GetLocks(CancellationToken token = default)
    {
        var col = await Module.Service.GetDocumentLocks(_doc.Id.ToString(), token);
        col?.Items
            .Select(l => new DocumentLock(Module, _doc, l))
            .ToList()
            .ForEach(l => Add(l));
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
