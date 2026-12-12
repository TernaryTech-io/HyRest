using System.Text.Json.Serialization;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>A document type: what documents of this kind are called, their keywords and default file type.</summary>
public sealed class DocumentType : OnBaseItemTypeService<OnBaseCore, DocumentTypeModel>
{
    private FileType? _fileType { get; set; }
    private AutoFillKeywordSet? _autoFillKeywordSet { get; set; }
    private DocumentTypeGroup? _documentTypeGroup{ get; set; }
    private KeywordTypeCollection? _keywordTypeCollection { get; set; }
    /// <summary>Wraps a document type OnBase returned.</summary>
    public DocumentType(OnBaseCore core, DocumentTypeModel docType) : base(core, docType)
    {

    }
    /// <summary>The default file type for new documents, if any.</summary>
    public FileType? DefaultFileType
    {
        get
        {
            if (_fileType == null)
                PopulateDefaultFileType();
            return _fileType;
        }
    }
    /// <summary>What the document type calls the document date, such as "Invoice Date".</summary>
    [JsonIgnore]
    public string? DocumentDateDisplayName => Item.DocumentDateDisplayName;
    /// <summary>The autofill keyword set, if any.</summary>
    public AutoFillKeywordSet? AutoFillKeywordSet
    {
        get
        {
            if (_autoFillKeywordSet == null)
                GetAutoFillKeywordSet();
            return _autoFillKeywordSet;
        }
    }
    /// <summary>The document type group, if any.</summary>
    public DocumentTypeGroup? DocumentTypeGroup
    {
        get
        {
            if (_documentTypeGroup == null)
                GetDocumentTypeGroup();
            return _documentTypeGroup;                
        }
    }
    /// <summary>The keyword types documents of this type carry, fetched on first use; <see langword="null"/> if OnBase returns none.</summary>
    [JsonIgnore] //To Slow for retreiving all document types.
    public KeywordTypeCollection? KeywordTypeCollection
    {
        get
        {
            if (_keywordTypeCollection == null)
                Sync(_ => PopulateKeywordTypes());
            return _keywordTypeCollection;
        }
    }    
    /// <inheritdoc cref="GetDefaultKeywordsAsync"/>
    public KeywordCollection GetDefaultKeywords()
        => Sync(GetDefaultKeywordsAsync);
    /// <summary>An empty keyword collection for a new document of this type, with its default values.</summary>
    public async Task<KeywordCollection> GetDefaultKeywordsAsync(CancellationToken token = default)
    {
        var model = await Module.Service.GetDefaultKeywordsForDocumentType(Item.Id, token);
        if (model != null)
            return new KeywordCollection(Module, model);
        throw new InvalidOperationException($"OnBase returned no default keywords for document type {Id}.");
    }

    /// <summary>Starts archiving a new document of this type.</summary>
    public DocumentArchiveProperties CreateNewDocumentArchiveProperties()
    {
        return new DocumentArchiveProperties(Module, this);
    }
    private async Task PopulateKeywordTypes()
    {
        var ktgcol = await Module.Service.GetKeywordTypeGroupsForDocumentType(Item.Id);
        if (ktgcol != null)
        {
            _keywordTypeCollection = new KeywordTypeCollection(Module, ktgcol);
        }
    }
    private void PopulateDefaultFileType()
    {
        if(Item.DefaultFileTypeId != null)
        {
            _fileType = Module.FileTypes.Find(Item.DefaultFileTypeId); 
        }
    }
    private void GetAutoFillKeywordSet()
    {
        if(Item.AutofillKeywordSetId != null)
        {
            var afks = Module.AutoFillKeywordSets.Find(Item.AutofillKeywordSetId);
            if (afks != null && afks is AutoFillKeywordSet a)
                _autoFillKeywordSet = a;
        }
    }
    private void GetDocumentTypeGroup()
    {
        if (Item.DocumentTypeGroupId != null)
        {
            var dtg = Module.DocumentTypeGroups.Find(Item.DocumentTypeGroupId);
            if (dtg != null && dtg is DocumentTypeGroup docTypeGrp)
                _documentTypeGroup = docTypeGrp;
        }
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
