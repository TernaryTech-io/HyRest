using Ternary.Data.Conversion.Extensions;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>One rendition of a revision: the same content in a particular file type.</summary>
public class Rendition : OnBaseItemService<OnBaseCore, RenditionModel>
{
    private readonly RevisionModel _revision;
    private FileType? _fileType { get; set; }
    /// <summary>Wraps a rendition OnBase returned.</summary>
    public Rendition(OnBaseCore core, RevisionModel revision, RenditionModel rendition) : base(core, rendition)
    {
        _revision = revision;
    }
    /// <summary>The rendition's file type, fetched on first use.</summary>
    public FileType? FileType
    {
        get
        {
            if (_fileType == null)
                GetFileType();
            return _fileType;
        }
    }
    /// <summary>When the rendition was created.</summary>
    public DateTime Created => Item.Created.ConvertTo<DateTime>();
    /// <summary>How many pages the rendition has.</summary>
    public int PageCount => Item.PageCount;
    /// <summary>The id of the user who created the rendition.</summary>
    public string CreatedByUserId => Item.CreatedByUserId ?? string.Empty;
    /// <summary>The rendition's comment, or empty.</summary>
    public string Comment => Item.Comment ?? string.Empty;
    /// <summary>Fetches the rendition's file type.</summary>
    public void GetFileType()
    {
        var item = Module.FileTypes.Find(Item.Id);
        if (item != null && item is FileType ft)
            _fileType = ft;
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
