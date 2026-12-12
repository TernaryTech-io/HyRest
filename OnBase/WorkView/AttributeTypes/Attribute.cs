using HyRest.Utilities;
using Ternary.Data.Conversion.Extensions;

namespace HyRest.OnBase.WorkView;

/// <summary>A WorkView attribute: one field of a class.</summary>
public class Attribute : OnBaseItemTypeService<OnBaseWorkView, AttributeModel>
{
    /// <summary>Wraps an attribute OnBase returned.</summary>
    public Attribute(OnBaseWorkView module, AttributeModel item) : base(module, item)
    {
    }

    /// <summary>The attribute's data type.</summary>
    public AttributeDataType DataType => AttributeDataType.Get(Item.DataType);

    /// <summary>The data address of the attribute on its own class: its id.</summary>
    public string DataAddress => Item.Id;

    /// <summary>The id of the class the attribute is defined on, or 0 when OnBase did not say.</summary>
    public long ClassId => ToId(Item.ClassId);

    /// <summary>For a relation, the id of the class it links to; otherwise 0.</summary>
    public long RelatedClassId => ToId(Item.RelatedClassId);

    /// <summary>The id of the attribute's data set, or 0 when it has none.</summary>
    public long DataSetId => ToId(Item.DataSetId);

    /// <summary>Whether the attribute links to another class.</summary>
    public bool IsRelation => RelatedClassId != 0;

    /// <summary>
    /// Whether the value can be set: <see langword="false"/> for attributes reached through a relation,
    /// calculated attributes, class trigger targets and read-only external classes.
    /// </summary>
    public bool IsMutable => Item.IsMutable ?? true;

    /// <summary>The class the attribute is defined on.</summary>
    /// <param name="token">Cancels the request.</param>
    public Task<Class?> GetClassAsync(CancellationToken token = default)
        => ClassId == 0 ? Task.FromResult<Class?>(null) : Module.GetClassAsync(ClassId, token);

    /// <summary>For a relation, the class it links to; otherwise <see langword="null"/>.</summary>
    /// <param name="token">Cancels the request.</param>
    public Task<Class?> GetRelatedClassAsync(CancellationToken token = default)
        => RelatedClassId == 0 ? Task.FromResult<Class?>(null) : Module.GetClassAsync(RelatedClassId, token);

    /// <summary>The data set that lists the attribute's allowed values, or <see langword="null"/> when it has none.</summary>
    /// <param name="token">Cancels the request.</param>
    public Task<DataSet?> GetDataSetAsync(CancellationToken token = default)
        => DataSetId == 0 ? Task.FromResult<DataSet?>(null) : Module.GetDataSetAsync(DataSetId.ToString(), token);

    /// <summary>Converts a value OnBase returned for this attribute to its .NET type.</summary>
    public object? Parse(string? value) => AttributeValueConverter.Parse(Item.DataType, value);

    /// <summary>Converts a value to the text OnBase expects for this attribute.</summary>
    /// <exception cref="FormatException"><paramref name="value"/> is not valid for the attribute's data type.</exception>
    public string? Format(object? value) => AttributeValueConverter.Format(Item.DataType, value);

    internal bool Matches(string identifier)
        => Item.Id == identifier
        || string.Equals(Item.Name, identifier, StringComparison.OrdinalIgnoreCase)
        || string.Equals(Item.SystemName, identifier, StringComparison.OrdinalIgnoreCase);

    internal static long ToId(string? value) => string.IsNullOrEmpty(value) ? 0 : value.ConvertTo<long>();

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
