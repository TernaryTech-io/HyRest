using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.Core;

/// <summary>The keyword types of a document type that belong to no group.</summary>
public class StandAloneKeywordTypes : KeywordTypeGroup
{
    internal StandAloneKeywordTypes(OnBaseCore core, KeywordTypeGroupModel item) : base(core, item)
    {
        item.KeywordTypes?.ToList()
            .ForEach(k => Add(new KeywordType(Module, k)));
    }    
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
/// <summary>A keyword type group whose keywords can appear in many records per document.</summary>
public class MultiInstanceKeywordTypeGroup : KeywordTypeGroup
{
    internal MultiInstanceKeywordTypeGroup(OnBaseCore core, KeywordTypeGroupModel item) : base(core, item)
    {

    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
/// <summary>A keyword type group whose keywords appear once per document.</summary>
public class SingleInstanceKeywordTypeGroup : KeywordTypeGroup
{    
    internal SingleInstanceKeywordTypeGroup(OnBaseCore core, KeywordTypeGroupModel item) : base(core, item)
    {

    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}

/// <summary>A keyword type group.</summary>
public abstract class KeywordTypeGroup: OnBaseItemTypeService<OnBaseCore, KeywordTypeGroupModel>, IKeywordTypeGroup
{
    private List<KeywordType> _keywordTypes { get; set; } = [];
    private KeywordTypeGroupType _groupType { get; set; }
    internal KeywordTypeGroup(OnBaseCore core, KeywordTypeGroupModel item) : base(core, item)
    {
        if (item.StorageType == KeywordTypeGroupStorageType.MultiInstance)
            _groupType = KeywordTypeGroupType.MultiInstance;
        else if (item.StorageType == KeywordTypeGroupStorageType.SingleInstance)
            _groupType = KeywordTypeGroupType.SingleInstance;
        else
            _groupType = KeywordTypeGroupType.StandAlone;
    }
    /// <inheritdoc />
    [HyRestConverter<JsonStringEnumConverter>]
    public KeywordTypeGroupType StorageType => _groupType;  
    /// <inheritdoc />
    public KeywordType? this[long id] => _keywordTypes.FirstOrDefault(i => i.Id == id);
    /// <inheritdoc />
    public KeywordType? this[string identifier]
        => _keywordTypes.FirstOrDefault(i => i.Id.ToString() == identifier || i.Name == identifier || i.SystemName == identifier);
    /// <inheritdoc />
    public int Count => KeywordTypes.Count;
    /// <inheritdoc />
    public IReadOnlyCollection<KeywordType> KeywordTypes
    {
        get
        {
            if (StorageType != KeywordTypeGroupType.StandAlone)
                Sync(_ => PopulateKeywordTypes());
            return _keywordTypes;
        }
    }
    internal void Add(KeywordType kt) => _keywordTypes.Add(kt);

    private async Task PopulateKeywordTypes()
    {
        var col = await Module.Service.GetKeywordTypesForKeywordTypeGroup(Item.Id);
        if (col != null)
            col.Items
            .Select(i => Module.KeywordTypes.Find(i.Id))
            .ToList()
            .ForEach(i =>
            {
                if (i != null)
                    _keywordTypes.Add(i);
            });
    }
    /// <summary>Wraps a group model in the matching group type.</summary>
    public static KeywordTypeGroup Create(OnBaseCore core, KeywordTypeGroupModel item)
    {
        if (item.StorageType == KeywordTypeGroupStorageType.MultiInstance)
            return new MultiInstanceKeywordTypeGroup(core, item);
        else
            return new SingleInstanceKeywordTypeGroup(core, item);
    }
}
/// <summary>A keyword type group.</summary>
public interface IKeywordTypeGroup
{
    /// <summary>The group id; 0 for standalone keyword types.</summary>
    long Id { get; }
    /// <summary>The group name.</summary>
    string? Name { get; }
    /// <summary>The group system name.</summary>
    string? SystemName { get; }
    /// <summary>How the group stores its keywords.</summary>
    KeywordTypeGroupType StorageType { get; }
    /// <summary>The keyword type with this id, or <see langword="null"/>.</summary>
    KeywordType? this[long id] { get; }
    /// <summary>The keyword type with this name or system name, or <see langword="null"/>.</summary>
    KeywordType? this[string identifier] { get; }
    /// <summary>How many keyword types the group has.</summary>
    int Count { get; }
    /// <summary>The group's keyword types.</summary>
    IReadOnlyCollection<KeywordType> KeywordTypes { get; }
}