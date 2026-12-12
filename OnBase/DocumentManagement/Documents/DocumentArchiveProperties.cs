using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>
/// A new document waiting to be archived: its document type, file(s), document date and keywords.
/// Create one with <see cref="DocumentType.CreateNewDocumentArchiveProperties"/>, add files and keywords,
/// then call <see cref="ArchiveDocument"/>.
/// </summary>
/// <remarks>
/// Archiving uploads each file in the parts OnBase asks for, then archives the document. Dispose the properties
/// when done: uploads that were staged but never archived are deleted from the server.
/// </remarks>
public class DocumentArchiveProperties : OnBaseRestService, IAsyncDisposable, IDisposable
{
    private OnBaseCore _core => (OnBaseCore)Module;
    private readonly DocumentArchivePropertiesModel _model;
    private readonly List<ArchiveFile> _archiveFiles = [];
    private FileType? _fileType;
    private DocumentType _documentType;
    private string? _documentId;
    private bool _archived;
    private int _disposed;

    internal DocumentArchiveProperties(OnBaseCore core, DocumentType documentType) : base(core)
    {
        _model = new DocumentArchivePropertiesModel();
        _documentType = documentType;
        SetDocumentType(documentType);
        Sync(GetKeywordCollectionAsync);
        _model.DocumentDate = DateTime.Now;
    }

    /// <summary>
    /// The file type to archive as. When not set, OnBase's best guess for the first file's extension is used.
    /// </summary>
    public FileType? FileType
    {
        get
        {
            if (_fileType == null && Files.Count > 0)
                Sync(GetFileTypeAsync);
            return _fileType;
        }
    }

    /// <summary>The document type to archive into.</summary>
    public DocumentType DocumentType { get => _documentType; set => SetDocumentType(value); }

    /// <summary>The keywords to archive with, starting from the document type's defaults.</summary>
    public KeywordCollection KeywordCollection { get => new KeywordCollection(_core, _model.KeywordCollection ??= new()); set => SetKeywordCollection(value); }

    /// <summary>The files added so far.</summary>
    public IReadOnlyCollection<ArchiveFile> Files => _archiveFiles.AsReadOnly();

    /// <summary>Store as a new document even when the document type would add it as a revision.</summary>
    public bool StoreAsNew { get => _model.StoreAsNew; set => _model.StoreAsNew = value; }

    /// <summary>A comment, for revisable or renditionable document types.</summary>
    public string? Comment { get => _model.Comment; set => _model.Comment = value!; }

    /// <summary>The document date; today by default.</summary>
    public DateTime DocumentDate { get => _model.DocumentDate.DateTime; set => _model.DocumentDate = value; }

    /// <summary>Uploads the files and archives the document.</summary>
    /// <returns>The new document, or <see langword="null"/> if it was archived but the user cannot read it.</returns>
    /// <exception cref="InvalidOperationException">No file was added, or no file type could be determined.</exception>
    public Document? ArchiveDocument() => Sync(ArchiveDocumentAsync);

    /// <inheritdoc cref="ArchiveDocument"/>
    public async Task<Document?> ArchiveDocumentAsync(CancellationToken token = default)
    {
        if (_archiveFiles.Count == 0)
            throw new InvalidOperationException("Add at least one file before archiving.");
        if (_fileType == null)
            await GetFileTypeAsync(token).ConfigureAwait(false);
        await StageUploadAsync(token).ConfigureAwait(false);
        await UploadBytesAsync(token).ConfigureAwait(false);
        await AddMetadataAsync(token).ConfigureAwait(false);
        _archived = true;
        var id = _documentId ?? throw new InvalidOperationException("OnBase did not return an id for the archived document.");
        return await _core.GetDocumentByIdAsync(id, token).ConfigureAwait(false);
    }

    /// <summary>Deletes uploads that were staged but not archived.</summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        GC.SuppressFinalize(this);
        if (_archived)
            return;
        foreach (var file in _archiveFiles.Where(f => !string.IsNullOrEmpty(f.Id)))
            await _core.Service.DeleteFileUpload(file.Id).ConfigureAwait(false);
    }

    /// <inheritdoc cref="DisposeAsync"/>
    public void Dispose() => Sync(_ => DisposeAsync().AsTask());

    internal async Task GetKeywordCollectionAsync(CancellationToken token = default)
    {
        var kc = await _documentType.GetDefaultKeywordsAsync(token).ConfigureAwait(false);
        _model.KeywordCollection = kc.GetModel();
    }

    internal void SetFileType(FileType ft)
    {
        _model.FileTypeId = ft.Id.ToString();
        _fileType = ft;
    }

    internal void SetDocumentType(DocumentType dt)
    {
        _documentType = dt;
        _model.DocumentTypeId = dt.Id.ToString();
    }

    internal void SetKeywordCollection(KeywordCollection collection)
    {
        _model.KeywordCollection = collection.GetModel();
    }

    private async Task StageUploadAsync(CancellationToken token = default)
    {
        foreach (var file in _archiveFiles)
        {
            var resp = await _core.Service.PostFileUpLoad(file.CreateUploadRequest(), token).ConfigureAwait(false)
                ?? throw new InvalidOperationException("OnBase did not accept the file upload.");
            file.AddUploadPostResponse(resp);
        }
    }

    private async Task UploadBytesAsync(CancellationToken token = default)
    {
        foreach (var file in _archiveFiles)
        {
            int partSize = file.PartSize > 0 ? file.PartSize : Math.Max(1, file.Bytes.Length);
            int partNo = 0;
            foreach (var chunk in file.Bytes.Chunk(partSize))
            {
                partNo++;
                await _core.Service.PutFileUpLoad(file.Id, partNo, new ByteArrayContent(chunk), token).ConfigureAwait(false);
            }
        }
    }

    private async Task GetFileTypeAsync(CancellationToken token = default)
    {
        if (_fileType != null || _archiveFiles.Count == 0)
            return;
        var extension = _archiveFiles[0].Extension;
        var fileType = await _core.FileTypes.BestGuessAsync(extension, token).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"No OnBase file type matches the extension '{extension}'. Set one with WithFileType.");
        SetFileType(fileType);
    }

    private async Task AddMetadataAsync(CancellationToken token = default)
    {
        _model.Uploads = _archiveFiles.Select(f => new UploadModel { Id = f.Id }).ToList();
        var resp = await _core.Service.PostDocument(_model, token).ConfigureAwait(false);
        _documentId = resp?.Id;
    }

    /// <summary>Archives as <paramref name="fileType"/> instead of guessing from the file extension.</summary>
    public DocumentArchiveProperties WithFileType(FileType fileType)
    {
        SetFileType(fileType);
        return this;
    }

    /// <summary>Adds a file read from <paramref name="stream"/>.</summary>
    public DocumentArchiveProperties WithStream(Stream stream, string fileExtension)
    {
        _archiveFiles.Add(new ArchiveFile(stream, fileExtension));
        return this;
    }

    /// <summary>Adds a file from <paramref name="bytes"/>.</summary>
    public DocumentArchiveProperties WithBytes(byte[] bytes, string fileExtension)
    {
        _archiveFiles.Add(new ArchiveFile(bytes, fileExtension));
        return this;
    }

    /// <summary>Adds the file at <paramref name="fileInfo"/>.</summary>
    public DocumentArchiveProperties WithFile(FileInfo fileInfo)
    {
        _archiveFiles.Add(new ArchiveFile(fileInfo.FullName));
        return this;
    }

    /// <summary>Adds the file at <paramref name="fullPath"/>.</summary>
    public DocumentArchiveProperties WithFile(string fullPath)
    {
        _archiveFiles.Add(new ArchiveFile(fullPath));
        return this;
    }

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}

/// <summary>A file to archive, held in memory and uploaded in the part size OnBase asks for.</summary>
public class ArchiveFile
{
    private int _numberOfParts { get; set; }
    private int _partSize { get; set; }
    private byte[] _bytes { get; set; }
    private string _extension { get; set; }
    /// <summary>Reads a file from disk; the extension comes from the path.</summary>
    public ArchiveFile(string filePath)
    {
        if (!File.Exists(filePath))
            throw new Exception($"The file at '{filePath}' does not exist or is not accessible");
        _bytes = File.ReadAllBytes(filePath);
        _extension = Path.GetExtension(filePath).Replace(".", "");
    }
    /// <summary>Reads a stream to its end.</summary>
    public ArchiveFile(Stream stream, string fileExtension)
    {
        _extension = fileExtension;
        using (var memoryStream = new MemoryStream())
        {
            stream.CopyTo(memoryStream);
            _bytes = memoryStream.ToArray();
        }
    }
    /// <summary>Uses bytes already in memory.</summary>
    public ArchiveFile(byte[] bytes, string fileExtension)
    {
        _extension = fileExtension;
        _bytes = bytes;
    }
    /// <summary>The upload id OnBase assigned; empty until the upload is staged.</summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>How many parts OnBase expects.</summary>
    public int NumberOfParts => _numberOfParts;
    /// <summary>The part size OnBase asked for, in bytes.</summary>
    public int PartSize => _partSize;
    /// <summary>The file's contents.</summary>
    public byte[] Bytes => _bytes;
    /// <summary>The file extension, without the dot.</summary>
    public string Extension => _extension;
    /// <summary>Records the upload id and part layout OnBase returned.</summary>
    public void AddUploadPostResponse(UploadsPostResponseModel resp)
    {
        Id = resp.Id ?? throw new InvalidOperationException("OnBase did not return an upload id.");
        _partSize = resp.FilePartSize;
        _numberOfParts = resp.NumberOfParts;        
    }
    /// <summary>The request that stages the upload.</summary>
    public UploadPostRequestModel CreateUploadRequest()
    {
        return new UploadPostRequestModel
        {
            FileSize = Bytes.Length,
            FileExtension = Extension
        };
    }
}
