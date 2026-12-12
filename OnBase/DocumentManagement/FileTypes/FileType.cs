using HyRest.Utilities;
using HyRest.FileTypeMapping;

namespace HyRest.OnBase.Core;

/// <summary>An OnBase file type, such as PDF or TIFF.</summary>
public sealed class FileType : OnBaseItemTypeService<OnBaseCore, FileTypeModel>
{   
    /// <summary>Wraps a file type OnBase returned.</summary>
    public FileType(OnBaseCore core, FileTypeModel fileType) : base(core, fileType)
    {
        
    }
    /// <summary>The usual file extension, if known.</summary>
    public string? Extension => FileTypeMap.GetExtension(Id);
    /// <summary>The MIME type, if known.</summary>
    public string? MimeType => FileTypeMap.GetMimeType(Id);
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
