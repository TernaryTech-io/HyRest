namespace HyRest.OnBase.Core;

/// <summary>A new or changed record of a multi-instance keyword group.</summary>
public class EditableMultiInstanceRecord : EditableKeywordGroup, IModifiableKeywordRecord
{
    /// <summary>Wraps a record model.</summary>
    public EditableMultiInstanceRecord(OnBaseCore core, KeywordGroupModel group) : base(core, group) { }

    /// <inheritdoc />
    public override string Name => KeywordTypeGroup?.Name ?? string.Empty;
    /// <inheritdoc />
    public override string SystemName => KeywordTypeGroup?.SystemName ?? string.Empty;
    /// <summary>The record's instance id; empty for a new record.</summary>
    public string? InstanceId => Item.InstanceId;
    /// <inheritdoc />
    public override KeywordTypeGroupType GroupType => KeywordTypeGroupType.MultiInstance;    
    internal MultiInstanceKeywordGroup ToReadOnlyGroup()
        => new MultiInstanceKeywordGroup(Module, Item);
}
/// <summary>A new or changed single-instance keyword group.</summary>
public class EditableSingleInstanceRecord : EditableKeywordGroup, IModifiableKeywordRecord
{
    /// <summary>Wraps a group model.</summary>
    public EditableSingleInstanceRecord(OnBaseCore core, KeywordGroupModel group) : base(core, group) { }
    /// <inheritdoc />
    public override KeywordTypeGroupType GroupType => KeywordTypeGroupType.SingleInstance;
    /// <inheritdoc />
    public override string Name => KeywordTypeGroup?.Name ?? string.Empty;
    /// <inheritdoc />
    public override string SystemName => KeywordTypeGroup?.SystemName ?? string.Empty;
    internal SingleInstanceKeywordGroup ToReadOnlyKeywordGroup()
        => new SingleInstanceKeywordGroup(Module, Item);
}
/// <summary>A keyword group whose keywords can be changed.</summary>
public interface IModifiableKeywordRecord : IKeywordGroup, IOnBaseItemService
{
    /// <summary>Adds a keyword.</summary>
    void Add(EditableKeyword item);
    /// <summary>Adds keywords.</summary>
    void AddRange(IEnumerable<EditableKeyword> items);
    /// <summary>Removes every keyword.</summary>
    void Clear();
}