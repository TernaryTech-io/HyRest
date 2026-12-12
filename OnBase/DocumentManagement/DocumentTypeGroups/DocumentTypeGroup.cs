using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.Core;

/// <summary>A document type group.</summary>
public sealed class DocumentTypeGroup : OnBaseItemTypeService<OnBaseCore, DocumentTypeGroupModel>
{
    private List<DocumentType>? _documentTypes {  get; set; }
    /// <summary>Wraps a document type group OnBase returned.</summary>
    public DocumentTypeGroup(OnBaseCore core, DocumentTypeGroupModel item) : base(core, item)
    {
    }
    /// <summary>The group's document types, fetched on first use; empty if OnBase returns none.</summary>
    [JsonIgnore] 
    public IReadOnlyList<DocumentType> DocumentTypes
    {
        get
        {
            if(_documentTypes == null)
                Sync(_ => PopulateDocumentTypes());
            return _documentTypes ??= [];
        }
    }
    private async Task PopulateDocumentTypes()
    {
        var col = await Module.Service.GetDocumentTypesForDocumentTypeGroup(Item.Id);
        if (col is { Items.Count: > 0 })
        {
            List<DocumentType> list = [];
            col.Items.ToList().ForEach(d => 
            {
                var dt = Module.DocumentTypes[d.Id];
                if (dt != null)
                    list.Add(dt);
            });
            _documentTypes = list;
        }        
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
