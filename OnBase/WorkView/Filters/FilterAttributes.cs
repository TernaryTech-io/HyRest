using System.Text.Json.Serialization;

namespace HyRest.OnBase.WorkView;

/// <summary>An attribute a filter refers to: a column, a constraint or a sort key.</summary>
public abstract class FilterAttribute
{
    private protected FilterAttribute(Filter filter, string? dataAddress, Attribute? attribute)
    {
        Filter = filter;
        DataAddress = dataAddress;
        Attribute = attribute;
    }

    /// <summary>The filter.</summary>
    [JsonIgnore]
    public Filter Filter { get; }

    /// <summary>The attribute's data address; dotted when it goes through relations.</summary>
    public string? DataAddress { get; }

    /// <summary>The attribute, or <see langword="null"/> when the filter's class is not known.</summary>
    [JsonIgnore]
    public Attribute? Attribute { get; }

    /// <summary>The attribute name, or the data address when the attribute is not known.</summary>
    public string? AttributeName => Attribute?.Name ?? DataAddress;
}

/// <summary>A column a filter displays.</summary>
public sealed class ColumnAttribute : FilterAttribute
{
    private readonly ViewAttributeModel _item;

    internal ColumnAttribute(Filter filter, ViewAttributeModel item, Attribute? attribute)
        : base(filter, item.DataAddress, attribute) => _item = item;

    /// <summary>The column heading.</summary>
    public string? Heading => _item.Heading;

    /// <summary>The column's data type.</summary>
    public AttributeDataType DataType => Attribute?.DataType ?? AttributeDataType.Get(_item.DataType);

    /// <summary>The column width in a grid, or 0.</summary>
    public int Width => int.TryParse(_item.Width, out var width) ? width : 0;

    /// <summary>How values are aligned in the column.</summary>
    public HorizontalAlignment HorizontalAlignment => _item.HorizontalAlignment;
}

/// <summary>A constraint the user fills in when running a filter.</summary>
public sealed class EntryConstraintAttribute : FilterAttribute
{
    private readonly OnBaseWorkView _module;
    private readonly EntryConstraintModel _item;

    internal EntryConstraintAttribute(OnBaseWorkView module, Filter filter, EntryConstraintModel item, Attribute? attribute)
        : base(filter, item.DataAddress, attribute)
    {
        _module = module;
        _item = item;
    }

    /// <summary>The prompt shown to the user.</summary>
    public string? Prompt => _item.Prompt;

    /// <summary>The value's data type.</summary>
    public AttributeDataType DataType => Attribute?.DataType ?? AttributeDataType.Get(_item.DataType);

    /// <summary>How the constraint compares the value.</summary>
    public Operator Operator => _item.Operator;

    /// <summary>Whether, and how, the constraint offers a list of values.</summary>
    public DataSetOptions DataSetOptions => _item.DataSetOptions;

    /// <summary>The id of the data set that lists the values, or 0.</summary>
    public long DataSetId => Attribute.ToId(_item.DataSetId);

    /// <summary>
    /// Gets the values the user can choose for this constraint.
    /// </summary>
    /// <param name="searchTerm">Narrows the values.</param>
    /// <param name="context">The object the filter runs for, if any.</param>
    /// <param name="maxResults">The most values to return.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The values; empty when the constraint has no data set.</returns>
    public async Task<DataSetValues> GetDataSetValuesAsync(string? searchTerm = null, WorkViewObject? context = null,
        int? maxResults = null, CancellationToken token = default)
    {
        if (DataSetId == 0)
            return DataSetValues.Empty;
        var query = new FilterDataSetModel
        {
            Key = context?.Key,
            SearchTerm = searchTerm,
            MaxResults = maxResults?.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        var col = await _module.Service.QueryFilterDataSet(Filter.Id.ToString(), DataSetId.ToString(), query, token).ConfigureAwait(false);
        return new DataSetValues(col);
    }
}

/// <summary>A constraint a filter always applies.</summary>
public sealed class FixedConstraintAttribute : FilterAttribute
{
    private readonly ConstraintModel _item;

    internal FixedConstraintAttribute(Filter filter, ConstraintModel item, Attribute? attribute)
        : base(filter, item.DataAddress, attribute) => _item = item;

    /// <summary>The value's data type, when the attribute is known.</summary>
    public AttributeDataType? DataType => Attribute?.DataType;

    /// <summary>The value compared against; may be a macro such as <c>%U</c>.</summary>
    public string? Value => _item.Value;

    /// <summary>How the constraint compares the value.</summary>
    public Operator Operator => _item.Operator;

    /// <summary>How the constraint is joined to the next one.</summary>
    public Connector Connector => _item.Connector;

    /// <summary>Whether a parenthesis opens before the constraint.</summary>
    public bool LeftParenthesis => (int)_item.LeftParenthesisCount > 0;

    /// <summary>Whether a parenthesis closes after the constraint.</summary>
    public bool RightParenthesis => (int)_item.RightParenthesisCount > 0;
}

/// <summary>A sort key of a filter.</summary>
public sealed class SortAttribute : FilterAttribute
{
    private readonly SortModel _item;

    internal SortAttribute(Filter filter, SortModel item, Attribute? attribute)
        : base(filter, item.DataAddress, attribute) => _item = item;

    /// <summary>The key's data type, when the attribute is known.</summary>
    public AttributeDataType? DataType => Attribute?.DataType;

    /// <summary>Ascending or descending.</summary>
    public SortOrder SortOrder => _item.SortOrder;
}
