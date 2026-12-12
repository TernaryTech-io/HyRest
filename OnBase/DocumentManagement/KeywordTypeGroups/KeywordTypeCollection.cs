using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>The keyword types of a document type, sorted into standalone keyword types and groups.</summary>
public sealed class KeywordTypeCollection : OnBaseRestService
{
    private readonly KeywordTypeGroupCollectionModel _model;
    private KeywordOptions? _keywordOptions { get; set; }
    private OnBaseCore _core => (OnBaseCore)base.Module;
    private StandAloneKeywordTypes? _standAloneKeywordTypes { get; set; }
    private List<SingleInstanceKeywordTypeGroup> _singleInstanceKeywordTypeGroups { get; set; } = [];
    private List<MultiInstanceKeywordTypeGroup> _multiInstanceKeywordTypeGroups { get; set; } = [];
    internal KeywordTypeCollection(OnBaseCore core, KeywordTypeGroupCollectionModel item) : base(core)
    {
        _model = item;
        foreach(var group in _model.Items)
        {
            if(group.Id == null)
            {                
                _standAloneKeywordTypes = new StandAloneKeywordTypes(_core, group);
            }
            else
            {
                var ktg = _core.KeywordTypeGroups.Find(group.Id);
                if (ktg != null && ktg.StorageType == KeywordTypeGroupType.SingleInstance)
                    _singleInstanceKeywordTypeGroups.Add((SingleInstanceKeywordTypeGroup)ktg);
                else if(ktg != null && ktg.StorageType == KeywordTypeGroupType.MultiInstance)
                    _multiInstanceKeywordTypeGroups.Add((MultiInstanceKeywordTypeGroup)ktg);
            }
        }
    }
    /// <summary>Which keyword types are required or read-only.</summary>
    public KeywordOptions KeywordOptions
    {
        get
        {
            if (_keywordOptions == null)
                _keywordOptions = new KeywordOptions(_core, _model.KeywordOptions);
            return _keywordOptions;
        }
    }
    /// <summary>The keyword types that belong to no group, or <see langword="null"/> if there are none.</summary>
    public StandAloneKeywordTypes? StandAloneKeywordTypes => _standAloneKeywordTypes;
    /// <summary>The single-instance keyword type groups.</summary>
    public IReadOnlyCollection<SingleInstanceKeywordTypeGroup> SingleInstanceKeywordTypeGroups => _singleInstanceKeywordTypeGroups;
    /// <summary>The multi-instance keyword type groups.</summary>
    public IReadOnlyCollection<MultiInstanceKeywordTypeGroup> MultiInstanceKeywordTypeGroups => _multiInstanceKeywordTypeGroups;
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}


