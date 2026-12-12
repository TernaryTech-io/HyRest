using System.Text.Json.Serialization;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>
/// All the keywords on a document, sorted into standalone keywords, single-instance groups and multi-instance records.
/// </summary>
/// <remarks>Change keywords here, then save with <see cref="Document.UpdateKeywords"/>.</remarks>
public sealed class KeywordCollection : OnBaseBaseService<OnBaseCore, KeywordCollectionModel>
{
    private object _lock = new object();
    private List<IKeywordGroup> _groups => SortMessyKeywords();
    private StandAloneKeywords _standAloneKeywords => _groups.Where(g => g is StandAloneKeywords)
        .Select(g => (StandAloneKeywords)g).FirstOrDefault() ?? new StandAloneKeywords(Module, new KeywordGroupModel());
    private SingleInstanceGroupCollection _singleInstanceGroups
        => new SingleInstanceGroupCollection(_groups.Where(g => g is SingleInstanceKeywordGroup)
            .Select(g => (SingleInstanceKeywordGroup)g).ToList());
    private SortedMultiInstanceCollections _multiInstanceGroups
        => new SortedMultiInstanceCollections(_groups.Where(g => g is MultiInstanceKeywordGroup)
            .Select(g => (MultiInstanceKeywordGroup)g).ToList());
    /// <summary>Wraps a keyword collection OnBase returned.</summary>
    public KeywordCollection(OnBaseCore core, KeywordCollectionModel collection)
        : base(core, collection)
    {
        
    }
    /// <summary>The guid OnBase uses to protect restricted keyword values; sent back unchanged when saving.</summary>
    public Guid KeywordGuid => Item.KeywordGuid != null ? Guid.Parse(Item.KeywordGuid) : Guid.Empty;
    /// <summary>The keywords that belong to no group.</summary>
    public StandAloneKeywords StandAloneKeywords => _standAloneKeywords;
    /// <summary>The single-instance keyword groups.</summary>
    public SingleInstanceGroupCollection SingleInstanceGroups => _singleInstanceGroups;
    /// <summary>The multi-instance keyword groups, each with its records.</summary>
    public SortedMultiInstanceCollections MultiInstanceGroups => _multiInstanceGroups;

    /// <summary>Creates a record of a multi-instance group, by name; pass <paramref name="instanceId"/> to replace an existing record.</summary>
    public EditableMultiInstanceRecord CreateEditableMultiInstanceRecord(string name, string? instanceId = null)
    {
        
        var groupType = Module.KeywordTypeGroups.Find(name);
        if (groupType == null)
            throw new Exception($"Could not find keyword group type {name}.");
        return CreateEditableMultiInstanceRecord(groupType.Id, instanceId);
        
    }

    /// <summary>
    /// Create an editable Keyword Group Record, either new or existing.
    /// </summary>
    /// <param name="typeId">Required. The Id of the KeywordGroup Type.</param>
    /// <param name="instanceId">Optional. The instance Id of the group to modify.</param>
    /// <returns></returns>
    public EditableMultiInstanceRecord CreateEditableMultiInstanceRecord(long typeId, string? instanceId = null)
    {
        lock(_lock)
        {
            var group = Item.Items.Where(k => k.Id == typeId.ToString()).ToList();
            if (group == null || group.Count == 0)
                throw new Exception($"Could not locate the multi instance keyword groupd with id {typeId}");
            if (instanceId != null)
            {
                var inst = group.FirstOrDefault(g => g.InstanceId == instanceId);
                if (inst == null)
                    throw new Exception($"The keyword group record with the instance id of: {instanceId}, was not found.");
                return new EditableMultiInstanceRecord(Module, inst);
            }
            var model = new KeywordGroupModel
            {
                Id = typeId.ToString()
            };
            foreach (var k in group.First().Keywords)
            {
                var kw = new KeywordModel
                {
                    Id = k.Id
                };
                model.Keywords.Add(kw);
            }
            Item.Items.Add(model);
            return new EditableMultiInstanceRecord(Module, model);
        }
    }    
    /// <summary>Creates a single-instance group to fill, by name.</summary>
    public EditableSingleInstanceRecord CreateEditableSingleInstanceRecord(string name)
    {
        var groupType = Module.KeywordTypeGroups.Find(name);
        if (groupType == null)
            throw new Exception($"Could not find keyword group type {name}.");
        return CreateEditableSingleInstanceRecord(groupType.Id);
    }
    /// <summary>Creates a single-instance group to fill, by keyword type group id.</summary>
    public EditableSingleInstanceRecord CreateEditableSingleInstanceRecord(long typeId)
    {
        lock(_lock)
        {
            var record = Item.Items.FirstOrDefault(g => g.Id == typeId.ToString());
            if (record == null)
                throw new Exception($"Could not find the single instance keyword group with id {typeId}");
            return new EditableSingleInstanceRecord(Module, record);
        }
    }
    /// <summary>Creates an empty standalone keyword, by keyword type name.</summary>
    public EditableKeyword CreateEditableKeyword(string name)
    {
        var keyType = Module.KeywordTypes.Find(name);
        if (keyType == null)
            throw new Exception($"Could not find keyword type {name}.");
        return CreateEditableKeyword(keyType.Id);
    }
    /// <summary>Creates an empty standalone keyword, by keyword type id.</summary>
    public EditableKeyword CreateEditableKeyword(long typeId)
    {
        lock(_lock)
        {
            var existing = Item.Items.FirstOrDefault(g =>
            {
                if (g.Id == null && g.Keywords.Any(k => k.Id == typeId.ToString()))
                    return true;
                else
                    return false;
            });
            if (existing == null)
                throw new Exception($"Could not find a stand alone keyword with Id {typeId}");
            var key = existing.Keywords.FirstOrDefault(k => k.Id == typeId.ToString());
            if (key == null)
                throw new Exception($"Could not find a stand alone keyword with Id {typeId}");
            return new EditableKeyword(Module, key, false);
        }
    }
    /// <summary>Removes the records of a multi-instance group.</summary>
    public void RemoveMultiInstanceRecord(long groupId)
    {
        lock(_lock)
        {
            var existing = Item.Items
            .FirstOrDefault(r => r.GroupId == groupId.ToString());
            if (existing == null)
                throw new Exception($"The keyword group with groupId, {groupId}, does not exist in the collection.");
            Item.Items.Remove(existing);
        }
    }
    /// <summary>Removes one multi-instance record.</summary>
    public void RemoveMultiInstanceRecord(string instanceId)
    {
        lock(_lock)
        {
            var existing = Item.Items
            .FirstOrDefault(r => r.InstanceId == instanceId);
            if (existing == null)
                throw new Exception($"The keyword group with instance id, {instanceId}, does not exist in the collection.");
            Item.Items.Remove(existing);
        }
    }
    internal KeywordCollectionModel GetModel()
        => Item;
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
    private List<IKeywordGroup> SortMessyKeywords()
    {
        lock(_lock)
        {
            List<IKeywordGroup> groups = [];
            var standalones = new KeywordGroupModel();
            Item.Items
                .Where(g => g.Id == null)
                .ToList()
                .ForEach(g =>
                {
                    g.Keywords.ToList()
                    .ForEach(k =>
                    {
                        standalones.Keywords.Add(k);
                    });
                });
            groups.Add(IKeywordGroup.Create(Module, standalones));
            Item.Items.Where(g => g.Id != null)
                .ToList()
                .ForEach(g =>
                {
                    groups.Add(IKeywordGroup.Create(Module, g));
                });
            return groups;
        }
    }
}

/// <summary>How a keyword type group stores its keywords.</summary>
public enum KeywordTypeGroupType
{
    /// <summary>Many records of the same keywords per document.</summary>
    MultiInstance,
    /// <summary>One set of grouped keywords per document.</summary>
    SingleInstance,
    /// <summary>Keywords that belong to no group.</summary>
    StandAlone
}