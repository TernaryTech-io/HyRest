using System.Text.Json.Serialization;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>A single-instance keyword group on a document.</summary>
public class SingleInstanceKeywordGroup : KeywordGroup
{
    internal SingleInstanceKeywordGroup(OnBaseCore core, KeywordGroupModel group) : base(core, group) { }
    /// <inheritdoc />
    [HyRestConverter<JsonStringEnumConverter>]
    public override KeywordTypeGroupType GroupType => KeywordTypeGroupType.SingleInstance;
    /// <inheritdoc />
    public override string Name => KeywordTypeGroup?.Name ?? string.Empty;
    /// <inheritdoc />
    public override string SystemName => KeywordTypeGroup?.SystemName ?? string.Empty;
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}

/// <summary>The single-instance keyword groups on a document.</summary>
public class SingleInstanceGroupCollection
{
    private readonly List<SingleInstanceKeywordGroup> _groups;
    internal SingleInstanceGroupCollection(List<SingleInstanceKeywordGroup> keywordGroups)
    {        
        _groups = keywordGroups;
    }
    /// <summary>The group with this name or system name, or <see langword="null"/>.</summary>
    public SingleInstanceKeywordGroup? this[string name] => _groups.FirstOrDefault(k => k.Name == name || k.SystemName == name);
    /// <summary>The group with this id, or <see langword="null"/>.</summary>
    public SingleInstanceKeywordGroup? this[long id] => _groups.FirstOrDefault(k => k.Id == id);
    /// <summary>The first group whose keyword, by name, has <paramref name="value"/>.</summary>
    public SingleInstanceKeywordGroup? GetRecordWithValue(string keywordName, object value)
        => _groups.FirstOrDefault(g => g[keywordName]?[value] != null);
    /// <summary>The first group whose keyword, by type id, has <paramref name="value"/>.</summary>
    public SingleInstanceKeywordGroup? GetRecordWithValue(long keywordId, object value)
        => _groups.FirstOrDefault(g => g[keywordId]?[value] != null);
    /// <summary>The groups, as a list.</summary>
    public List<SingleInstanceKeywordGroup> ToList() => _groups.ToList();
    /// <summary>The groups.</summary>
    public IReadOnlyCollection<SingleInstanceKeywordGroup> GroupRecords => _groups;
    internal List<KeywordGroupModel> GetModel()
     => _groups.Select(g => g.GetModel()).ToList();
    /// <summary>This object as JSON.</summary>
    public string? ToJson()
        => JsonUtility.Serialize(this);
}