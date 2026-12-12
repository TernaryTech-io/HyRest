using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>A note type: how notes of this kind look and who can change them.</summary>
public class NoteType : OnBaseItemTypeService<OnBaseCore, NoteTypeModel>
{
    /// <summary>Wraps a note type OnBase returned.</summary>
    public NoteType(OnBaseCore core, NoteTypeModel item) : base(core,item)
    {

    }
    /// <summary>The note color.</summary>
    public NoteColor? Color => Item.Color;
    /// <summary>How notes of this type are displayed.</summary>
    public NoteTypeDisplayFlags? DisplayFlags => Item.DisplayFlags;
    /// <summary>The kind of note, such as a sticky note or a highlight.</summary>
    public NoteTypeModelFlavor Flavor => Item.Flavor;
    /// <summary>The font id.</summary>
    public string? FontId => Item.FontId;
    /// <summary>The icon id.</summary>
    public string? IconId => Item.IconId;
    /// <summary>What the user may do with notes of this type.</summary>
    public NoteTypeUserPrivileges? UserPrivileges => Item.UserPrivileges;

    /// <summary>Starts a new note of this type, to add with <see cref="Document.AddNote"/>.</summary>
    public AddNoteProperties CreateAddNoteProperties()
    {
        return new AddNoteProperties
        {
            NoteTypeId = Item.Id,
        };
    }
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
