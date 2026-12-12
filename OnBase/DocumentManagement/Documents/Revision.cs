

using HyRest.Utilities;
using System.Reflection;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.Core;

/// <summary>One revision of a document.</summary>
public class Revision : OnBaseItemService<OnBaseCore, RevisionModel>
{
    private readonly DocumentModel _doc;
    private List<Rendition>? _renditions { get; set; }
    /// <summary>Wraps a revision OnBase returned.</summary>
    public Revision(OnBaseCore core, DocumentModel doc, RevisionModel revision) : base(core, revision)
    {
        _doc = doc;
    }
    /// <summary>The revision number, for display and ordering.</summary>
    public int RevisionNumber => Item.RevisionNumber;
    /// <summary>The revision's renditions, fetched on first use.</summary>
    [JsonIgnore]
    public IReadOnlyCollection<Rendition> Renditions
    {
        get
        {
            if (_renditions == null)
                Sync(_ => PopulateRenditions());
            return _renditions ?? [];
        }
    }
    private async Task PopulateRenditions()
    {
        var renCol = await Module.Service.GetRevisionRenditions(_doc.Id, Item.Id);
        if (renCol != null && renCol.Items.Count > 0)
            _renditions = renCol.Items.Select(i => new Rendition(Module, Item, i)).ToList();
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
