using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.Core;
/// <summary>A custom query configured in OnBase.</summary>
public sealed class CustomQuery : OnBaseItemTypeService<OnBaseCore, CustomQueryModel>
{
    private List<KeywordType> _keywordTypes { get; set; } = [];
    internal CustomQuery(OnBaseCore core, CustomQueryModel item) : base(core, item){}
    /// <summary>The instructions shown to the user, or empty.</summary>
    public string Instructions => Item.Instructions ?? string.Empty;
    /// <summary>How the query uses document dates.</summary>
    public CustomQueryDateOptions? DateOptions => Item.DateOptions;
    /// <summary>What the query searches.</summary>
    public CustomQueryQueryType QueryType => Item.QueryType;
    /// <summary>The keyword types the query prompts for, fetched on first use.</summary>
    [JsonIgnore]
    public IReadOnlyCollection<KeywordType> KeywordTypes 
    {
        get
        {
            if (_keywordTypes == null || _keywordTypes.Count == 0)
                Sync(_ => PopulateKeywordTypes());
            return _keywordTypes ?? [];
        }
    }
    private async Task PopulateKeywordTypes()
    {
        if (Item.Id != null)
        {
            var col = await Module.Service.GetKeywordsForCustomQuery(Item.Id);
            col?.Items
                .Select(i => Module.KeywordTypes[i.Id])
                .OfType<KeywordType>()
                .ToList()
                .ForEach(i => _keywordTypes.Add(i));
        }
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
