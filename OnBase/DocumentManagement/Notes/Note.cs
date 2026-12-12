using Ternary.Data.Conversion.Extensions;
using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.Core;
/// <summary>A note on a document.</summary>
public class Note : OnBaseItemService<OnBaseCore, NoteModel>
{
    private NoteType? _noteType { get; set; }
    private User? _createdByUser { get; set; }
    internal Note(OnBaseCore core, NoteModel item) : base(core,item)
    {
        
    }
    /// <inheritdoc />
    public override string? TypeId => Item.NoteTypeId;
    /// <summary>The note type, fetched on first use.</summary>
    [JsonIgnore]
    public NoteType? NoteType
    {
        get
        {
            if (_noteType == null)
                GetNoteType();
            return _noteType;
        }
    }
    /// <summary>The note text, or empty.</summary>
    public string Text => Item.Text ?? string.Empty;
    /// <summary>The id of the user who created the note.</summary>
    public string CreatedByUserId => Item.CreatedUserId ?? string.Empty;
    //[JsonIgnore]
    //public User CreatedByUser
    //{
    //    get
    //    {
    //        if (_createdByUser == null)
    //            GetCreatedByUser();
    //        return _createdByUser;
    //    }
    //}
    /// <summary>When the note was created.</summary>
    public DateTime Created => Item.Created.ConvertTo<DateTime>();
    /// <summary>The document the note is on.</summary>
    public long DocumentId => Item.DocumentId.ConvertTo<long>();
    /// <summary>The revision the note is on.</summary>
    public long DocumentRevisionId => Item.DocumentRevisionId.ConvertTo<long>();
    /// <summary>The page the note is on.</summary>
    public long Page => Item.Page;
    /// <summary>The note's left edge, in page coordinates.</summary>
    public int X => Item.X;
    /// <summary>The note's top edge, in page coordinates.</summary>
    public int Y => Item.Y;
    /// <summary>The note's width.</summary>
    public int Width => Item.Width;
    /// <summary>The note's height.</summary>
    public int Height => Item.Height;
    /// <summary>What the user may do with this note.</summary>
    public NotePrivileges Privileges => Item.Privileges;
    /// <summary>How the note is displayed.</summary>
    public NoteDisplayFlags DisplayFlags => Item.DisplayFlags;
    /// <summary>Starts a change to this note.</summary>
    public UpdateNoteProperties CreateUpdateNoteProperties()
    {
        return new UpdateNoteProperties
        {
            Text = this.Text,
            Position = new UpdateNotePosition
            {
                X = this.X,
                Y = this.Y
            },
            Size = new UpdateNoteSize
            {
                Height = this.Height,
                Width = this.Width
            }
        };
    }

    /// <summary>Saves a change to this note and returns the updated note.</summary>
    public async Task<Note> UpdateAsync(UpdateNoteProperties properties, CancellationToken token = default)
    {
        var model = await Module.Service.PatchNote(Item.Id, properties, token);
        if (model != null)
            return new Note(Module, model);
        return this;
    }
    /// <summary>Deletes the note.</summary>
    public Task DeleteAsync(CancellationToken token = default)
        => Module.Service.DeleteNote(Item.Id, token);   
    private void GetNoteType()
    {
        if (Item.NoteTypeId is { } typeId && Module.NoteTypes.Find(typeId) is { } noteType)
            _noteType = noteType;
    }
    private void GetCreatedByUser()
    {
        if(CreatedByUserId != null)
        {
            var admin = (OnBaseAdministration)Module.App.Administration;
            _createdByUser = admin.Users[CreatedByUserId];
        }
        
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
