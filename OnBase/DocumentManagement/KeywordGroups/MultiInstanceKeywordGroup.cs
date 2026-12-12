using System.Text.Json.Serialization;
using Ternary.Data.Conversion.Extensions;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>One record of a multi-instance keyword group.</summary>
public class MultiInstanceKeywordGroup : KeywordGroup
{
    internal MultiInstanceKeywordGroup(OnBaseCore core, KeywordGroupModel group) : base(core, group)
    { }
    /// <inheritdoc />
    public override string Name => KeywordTypeGroup?.Name ?? string.Empty;
    /// <inheritdoc />
    public override string SystemName => KeywordTypeGroup?.SystemName ?? string.Empty;
    /// <summary>The record's instance id.</summary>
    public string? InstanceId => Item.InstanceId;
    /// <summary>The keyword type group id, or -1 if OnBase did not return one.</summary>
    public long GroupId => Item.GroupId != null ? Item.GroupId.ConvertTo<long>() : -1;
    /// <inheritdoc />
    [HyRestConverter<JsonStringEnumConverter>]
    public override KeywordTypeGroupType GroupType => KeywordTypeGroupType.MultiInstance;
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
/// <summary>The records of one multi-instance keyword group.</summary>
public class MultiInstanceGroupCollection
{
    private readonly List<MultiInstanceKeywordGroup> _groups;
    internal MultiInstanceGroupCollection(List<MultiInstanceKeywordGroup> keywordGroups)
    {
        if (keywordGroups.DistinctBy(g => g.Id).Count() > 1)
            throw new Exception("All KeywordGroups added to this object should be of the same type.");
        _groups = keywordGroups;
    }
    /// <summary>The keyword type group id.</summary>
    public long Id => _groups.First().Id;
    /// <summary>The keyword type group name.</summary>
    public string? Name => _groups.First().Name;
    /// <summary>The keyword type group system name.</summary>
    public string? SystemName => _groups.First().SystemName;
    /// <summary>The record at <paramref name="index"/>.</summary>
    public MultiInstanceKeywordGroup? this[int index] => _groups[index];
    /// <summary>The record with this instance id, or <see langword="null"/>.</summary>
    public MultiInstanceKeywordGroup? this[string instanceId] => _groups.FirstOrDefault(k => k.InstanceId == instanceId);
    /// <summary>The first record whose keyword, by name, has <paramref name="value"/>.</summary>
    public MultiInstanceKeywordGroup? GetRecordWithValue(string keywordName, object value)
        => _groups.FirstOrDefault(g => g[keywordName]?[value] != null);
    /// <summary>The first record whose keyword, by type id, has <paramref name="value"/>.</summary>
    public MultiInstanceKeywordGroup? GetRecordWithValue(long keywordId, object value)
        => _groups.FirstOrDefault(g => g[keywordId]?[value] != null);
    /// <summary>The records, as a list.</summary>
    public List<MultiInstanceKeywordGroup> ToList() => _groups.ToList();
    /// <summary>The records, as an array.</summary>
    public MultiInstanceKeywordGroup[] ToArray() => _groups.ToArray();
    /// <summary>The records.</summary>
    public IReadOnlyCollection<MultiInstanceKeywordGroup> GroupRecords => _groups;
    /// <summary>How many records there are.</summary>
    [JsonIgnore]
    public int Count => _groups.Count;
    internal List<KeywordGroupModel> GetModel()
     => _groups.Select(g => g.GetModel()).ToList();
    /// <summary>This object as JSON.</summary>
    public string? ToJson()
        => JsonUtility.Serialize(this);
}

/// <summary>The multi-instance keyword groups on a document, each with its records.</summary>
public class SortedMultiInstanceCollections
{
    private List<MultiInstanceGroupCollection> _sortedList { get; set; } = [];
    internal SortedMultiInstanceCollections(List<MultiInstanceKeywordGroup> mikgs)
    {
        var distGroups = mikgs.DistinctBy(m => m.Id).Select(i => i.Id).ToList();
        distGroups.ForEach(i =>
        {
            var list = mikgs.Where(g => g.Id == i).ToList();
            _sortedList.Add(new MultiInstanceGroupCollection(list));
        });
    }
    /// <summary>The group with this keyword type group id, or <see langword="null"/>.</summary>
    public MultiInstanceGroupCollection? this[long id] => _sortedList.FirstOrDefault(i => i.Id == id);
    /// <summary>The group with this name or system name, or <see langword="null"/>.</summary>
    public MultiInstanceGroupCollection? this[string name] => _sortedList.FirstOrDefault(i => i.Name == name || i.SystemName == name);
    /// <summary>The group with this id, name or system name, or <see langword="null"/>.</summary>
    public MultiInstanceGroupCollection? Find(string identifier) 
        => _sortedList.FirstOrDefault(i => i.Name == identifier || i.SystemName == identifier || i.Id.ToString() == identifier);
    /// <summary>The groups.</summary>
    public IReadOnlyCollection<MultiInstanceGroupCollection> GroupCollection => _sortedList;
    /// <summary>How many groups there are.</summary>
    [JsonIgnore]
    public int Count => _sortedList.Count;
    /// <summary>This object as JSON.</summary>
    public string? ToJson()
        => JsonUtility.Serialize(this);
}