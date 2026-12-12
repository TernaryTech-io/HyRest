using System.Text.Json.Serialization;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>The keywords on a document that belong to no group.</summary>
public class StandAloneKeywords : EditableKeywordGroup, IModifiableKeywordRecord
{    
    internal StandAloneKeywords(OnBaseCore core, KeywordGroupModel group) : base(core, group)
    {
        
    }
    /// <inheritdoc />
    [HyRestConverter<JsonStringEnumConverter>]
    public override KeywordTypeGroupType GroupType => KeywordTypeGroupType.StandAlone;
    /// <summary>
    /// Will always return null for StandAloneKeywords
    /// </summary>
    [JsonIgnore]
    public override KeywordTypeGroup? KeywordTypeGroup => null;
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}