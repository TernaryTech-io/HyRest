using HyRest.Utilities;

namespace HyRest.OnBase.Core;

public sealed class DocumentLocks : OnBaseBaseCollectionService<OnBaseCore, DocumentLock>
{
    private readonly DocumentModel _doc;
    internal DocumentLocks(OnBaseCore core, DocumentModel doc) : base(core)
    {
        _doc = doc;
    }
    public void CreateDocumentLock(LockType lockType)
        => Sync(_ => CreateDocumentLockAsync(lockType));
    public Task CreateDocumentLockAsync(LockType lockType, CancellationToken token = default)
        => Module.Service.CreateDocumentLock(_doc.Id, lockType, token);
    public void DeleteDocumentLock(LockType lockType)
        => Sync(_ => DeleteDocumentLockAsync(lockType));
    public Task DeleteDocumentLockAsync(LockType lockType, CancellationToken token = default)
        => Module.Service.DeleteDocumentLock(_doc.Id, lockType, token);
    public async Task GetLocks(CancellationToken token = default)
    {
        var col = await Module.Service.GetDocumentLocks(_doc.Id.ToString(), token);
        col?.Items
            .Select(l => new DocumentLock(Module, _doc, l))
            .ToList()
            .ForEach(l => Add(l));
    }
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
