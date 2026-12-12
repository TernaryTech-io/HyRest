
using Ternary.Data.Conversion.Providers;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>One value of a keyword, readable in each data type.</summary>
public class KeywordValue : OnBaseItemService<OnBaseCore, KeywordValueModel>
{
    private readonly IDataTypeConversionProvider _handler;
    internal KeywordValue(OnBaseCore core, KeywordValueModel value, IDataTypeConversionProvider handler) : base(core,value)
    {
        _handler = handler;
    }
    /// <summary>The value as OnBase formats it for display, mask applied.</summary>
    public string? FormattedValue => Item.FormattedValue;
    /// <summary>The value in the keyword type's data type.</summary>
    public object? Value => _handler.Parse(Item.Value);
    /// <summary>The value as text.</summary>
    public string? AlphanumericValue => _handler.ToString(Value);
    /// <summary>The value as a date and time.</summary>
    public DateTime? DateTimeValue => _handler.ToDateTime(Value);
    /// <summary>The value as a date.</summary>
    public DateOnly? DateValue => _handler.ToDateOnly(Value);
    /// <summary>The value as a decimal.</summary>
    public decimal? Numeric20Value => _handler.ToDecimal(Value);
    /// <summary>The value as a whole number.</summary>
    public long? Numeric9Value => _handler.ToLong(Value);
    /// <summary>The value as an amount.</summary>
    public decimal? CurrencyValue => _handler.ToDecimal(Value);
    /// <summary>The value as a floating-point number.</summary>
    public double? FloatingPointValue => _handler.ToDouble(Value);
    /// <inheritdoc />
    public override string? ToString()
    {
        return _handler.ToString(Value);
    }
    internal KeywordValueModel GetModel()
        => Item;
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}