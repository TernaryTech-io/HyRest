using System.Text.Json.Serialization;
using Ternary.Data.Conversion.Providers;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;
/// <summary>A keyword on a document: its type and its values, read-only. Use <see cref="EditableKeyword"/> to change values.</summary>
public class Keyword : OnBaseItemService<OnBaseCore, KeywordModel>, IKeyword
{
    /// <summary>Converts values to and from the keyword type's data type and mask.</summary>
    protected IDataTypeConversionProvider _handler => KeywordType.CreateKeywordDataTypeHandler();
    private KeywordType? _keyType { get; set; }    
    internal Keyword(OnBaseCore core, KeywordModel keyword) : base(core, keyword)
    {
        
    }
    /// <inheritdoc />
    public override string? TypeId => Item.Id;
    /// <inheritdoc />
    public override string? Name => KeywordType.Name;
    /// <inheritdoc />
    public override string? SystemName => KeywordType.SystemName;
    /// <summary>The keyword type's data type.</summary>
    [HyRestConverter<DataTypeToStringConverter>]
    public KeywordDataType DataType => KeywordType.DataType;
    /// <inheritdoc />
    public object? this[int i] => Values.ElementAt(i).Value;
    /// <inheritdoc />
    public object? this[object value] => Values.FirstOrDefault(v => Equals(v.Value, value) || v.FormattedValue == _handler.ToString(value));
    /// <inheritdoc />
    public string? AlphanumericValue(int index = 0) => Values.ElementAtOrDefault(index)?.AlphanumericValue;
    /// <inheritdoc />
    public long? Numeric9Value(int index = 0) => Values.ElementAtOrDefault(index)?.Numeric9Value;
    /// <inheritdoc />
    public decimal? Numeric20Value(int index = 0) => Values.ElementAtOrDefault(index)?.Numeric20Value;
    /// <inheritdoc />
    public decimal? CurrencyValue(int index = 0) => Values.ElementAtOrDefault(index)?.CurrencyValue;
    /// <inheritdoc />
    public double? FloatingPointValue(int index = 0) => Values.ElementAtOrDefault(index)?.FloatingPointValue;
    /// <inheritdoc />
    public DateOnly? DateValue(int index = 0) => Values.ElementAtOrDefault(index)?.DateValue;
    /// <inheritdoc />
    public DateTime? DateTimeValue(int index = 0) => Values.ElementAtOrDefault(index)?.DateTimeValue;
    /// <inheritdoc />
    public object? Value(int index = 0) => Values.ElementAtOrDefault(index)?.Value;
    /// <inheritdoc />
    [JsonIgnore]
    public int ValueCount => Item.Values.Count();
    /// <inheritdoc />
    [JsonIgnore]
    public bool HasValues => Item.Values.Count() > 0;
    /// <summary>The keyword's values.</summary>
    [HyRestConverter<KeywordValuesToStringConverter>]
    public KeywordValueCollection Values => new KeywordValueCollection(Module, Item.Values, _handler);
    /// <inheritdoc />
    [JsonIgnore]
    public KeywordType KeywordType
    {
        get
        {
            if (_keyType == null && Item.Id != null)
                _keyType = Module.KeywordTypes[Item.Id];
            return _keyType ?? throw new InvalidOperationException($"Keyword type {Item.Id} was not found in OnBase.");
        }
    }    
    internal KeywordModel GetModel() => Item;

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
    IReadOnlyCollection<KeywordValue> IKeyword.Values => Values;
}
/// <summary>A keyword on a document.</summary>
public interface IKeyword : IOnBaseItemService
{
    /// <summary>The value at <paramref name="i"/>, converted to the keyword type's data type.</summary>
    object? this[int i] { get; }
    /// <summary>The value equal to <paramref name="value"/>, compared raw or formatted, or <see langword="null"/>.</summary>
    public object? this[object value] { get; }
    /// <summary>How many values the keyword has.</summary>
    int ValueCount { get; }
    /// <summary>The keyword type. Throws <see cref="InvalidOperationException"/> if OnBase does not know it.</summary>
    KeywordType KeywordType { get; }
    /// <summary>The keyword's values.</summary>
    IReadOnlyCollection<KeywordValue> Values { get; }
    /// <summary>The value at <paramref name="index"/> as text, or <see langword="null"/> if there is none.</summary>
    string? AlphanumericValue(int index = 0);
    /// <summary>The value at <paramref name="index"/> as a whole number, or <see langword="null"/>.</summary>
    long? Numeric9Value(int index = 0);
    /// <summary>The value at <paramref name="index"/> as a decimal, or <see langword="null"/>.</summary>
    decimal? Numeric20Value(int index = 0);
    /// <summary>The value at <paramref name="index"/> as an amount, or <see langword="null"/>.</summary>
    decimal? CurrencyValue(int index = 0);
    /// <summary>The value at <paramref name="index"/> as a floating-point number, or <see langword="null"/>.</summary>
    double? FloatingPointValue(int index = 0);
    /// <summary>The value at <paramref name="index"/> as a date, or <see langword="null"/>.</summary>
    DateOnly? DateValue(int index = 0);
    /// <summary>The value at <paramref name="index"/> as a date and time, or <see langword="null"/>.</summary>
    DateTime? DateTimeValue(int index = 0);
    /// <summary>The value at <paramref name="index"/> in the keyword type's data type, or <see langword="null"/>.</summary>
    object? Value(int index = 0);
    /// <summary>Whether the keyword has any value.</summary>
    bool HasValues { get; }
}
