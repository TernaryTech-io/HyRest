using System.Collections;
using System.Globalization;

namespace HyRest.OnBase.WorkView;

/// <summary>The value of one attribute of a WorkView object.</summary>
public sealed class AttributeValue
{
    internal AttributeValue(string dataAddress, string? rawValue, Attribute? attribute)
    {
        DataAddress = dataAddress;
        RawValue = rawValue;
        Attribute = attribute;
        Value = attribute is null ? rawValue : attribute.Parse(rawValue);
    }

    /// <summary>The data address: the attribute id, or a dotted path through relations.</summary>
    public string DataAddress { get; }

    /// <summary>The attribute, or <see langword="null"/> when the object's class is not known.</summary>
    public Attribute? Attribute { get; }

    /// <summary>The attribute name, or the data address when the attribute is not known.</summary>
    public string Name => Attribute?.Name ?? DataAddress;

    /// <summary>The value as OnBase returned it.</summary>
    public string? RawValue { get; }

    /// <summary>
    /// The value converted to the attribute's type (see <see cref="AttributeDataType.CommonType"/>);
    /// the raw text when the attribute is not known.
    /// </summary>
    public object? Value { get; }

    /// <summary>Whether the attribute has no value.</summary>
    public bool IsEmpty => string.IsNullOrEmpty(RawValue);

    /// <summary>The value converted to <typeparamref name="T"/>, or the default when it is empty.</summary>
    /// <exception cref="InvalidCastException">The value cannot be converted to <typeparamref name="T"/>.</exception>
    public T? GetValue<T>() => ConvertTo<T>(Value);

    /// <inheritdoc />
    public override string ToString() => $"{Name}: {RawValue}";

    internal static T? ConvertTo<T>(object? value)
    {
        if (value is null)
            return default;
        if (value is T typed)
            return typed;
        var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        object? converted = (value, target) switch
        {
            (DateOnly d, _) when target == typeof(DateTime) => d.ToDateTime(TimeOnly.MinValue),
            (DateTime dt, _) when target == typeof(DateOnly) => DateOnly.FromDateTime(dt),
            (string s, _) when target == typeof(DateOnly) => DateOnly.Parse(s, CultureInfo.InvariantCulture),
            (_, _) when target == typeof(string) => Convert.ToString(value, CultureInfo.InvariantCulture),
            _ => Convert.ChangeType(value, target, CultureInfo.InvariantCulture),
        };
        return (T?)converted;
    }
}

/// <summary>The attribute values of a WorkView object. Look a value up by attribute name, id or data address.</summary>
public sealed class AttributeValueCollection : IReadOnlyList<AttributeValue>
{
    private readonly List<AttributeValue> _values;

    internal AttributeValueCollection(IEnumerable<AttributeValue> values) => _values = values.ToList();

    /// <summary>The value with this data address, attribute id, name or system name, or <see langword="null"/>.</summary>
    public AttributeValue? this[string identifier]
        => _values.FirstOrDefault(v => v.DataAddress == identifier)
        ?? _values.FirstOrDefault(v => v.Attribute?.Matches(identifier) == true);

    /// <inheritdoc />
    public AttributeValue this[int index] => _values[index];

    /// <inheritdoc />
    public int Count => _values.Count;

    /// <inheritdoc />
    public IEnumerator<AttributeValue> GetEnumerator() => _values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
