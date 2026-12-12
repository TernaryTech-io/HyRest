using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>A lock held on a document.</summary>
public sealed class DocumentLock : OnBaseBaseService<OnBaseCore, LockInfoModel>
{
    private readonly DocumentModel _doc;
    internal DocumentLock(OnBaseCore core, DocumentModel doc, LockInfoModel lockInfo) : base(core, lockInfo)
    {
        _doc = doc;
    }
    /// <summary>Releases the lock.</summary>
    public void DeleteLock() => Sync(_ => DeleteLockAsync());
    /// <summary>Releases the lock.</summary>
    public Task DeleteLockAsync(CancellationToken token = default) 
        => Module.Service.DeleteDocumentLock(_doc.Id, Item.LockType, token);
    /// <summary>Takes a lock of this kind on the document.</summary>
    public void CreateLock(LockType lockType) => Sync(_ => CreateLockAsync(lockType));
    /// <summary>Takes a lock of this kind on the document.</summary>
    public Task CreateLockAsync(LockType lockType, CancellationToken token = default)
        => Module.Service.CreateDocumentLock(_doc.Id, lockType, token);
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
