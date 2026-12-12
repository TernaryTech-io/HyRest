using HyRest.Utilities;

namespace HyRest.OnBase.Core;

public sealed class DocumentLock : OnBaseBaseService<OnBaseCore, LockInfoModel>
{
    private readonly DocumentModel _doc;
    internal DocumentLock(OnBaseCore core, DocumentModel doc, LockInfoModel lockInfo) : base(core, lockInfo)
    {
        _doc = doc;
    }
    public void DeleteLock() => Sync(_ => DeleteLockAsync());
    public Task DeleteLockAsync(CancellationToken token = default) 
        => Module.Service.DeleteDocumentLock(_doc.Id, Item.LockType, token);
    public void CreateLock(LockType lockType) => Sync(_ => CreateLockAsync(lockType));
    public Task CreateLockAsync(LockType lockType, CancellationToken token = default)
        => Module.Service.CreateDocumentLock(_doc.Id, lockType, token);
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
