using System.Diagnostics.CodeAnalysis;

namespace HyRest.OnBase.WorkView;

/// <summary>The data type of a WorkView attribute, and the .NET type its values convert to.</summary>
public readonly struct AttributeDataType : IEquatable<AttributeDataType>
{
    private AttributeDataType(AttributeTypeDataType dataType) => DataType = dataType;

    /// <summary>A whole number; values are <see cref="long"/>.</summary>
    public static AttributeDataType LargeInteger => new(AttributeTypeDataType.LargeInteger);
    /// <summary>A currency amount; values are <see cref="decimal"/>.</summary>
    public static AttributeDataType Currency => new(AttributeTypeDataType.Currency);
    /// <summary>A floating point number; values are <see cref="double"/>.</summary>
    public static AttributeDataType Float => new(AttributeTypeDataType.Float);
    /// <summary>A date; values are <see cref="DateOnly"/>.</summary>
    public static AttributeDataType Date => new(AttributeTypeDataType.Date);
    /// <summary>A date and time; values are <see cref="System.DateTime"/>.</summary>
    public static AttributeDataType DateTime => new(AttributeTypeDataType.DateTime);
    /// <summary>Short text; values are <see cref="string"/>.</summary>
    public static AttributeDataType Alphanumeric => new(AttributeTypeDataType.Alphanumeric);
    /// <summary>Long text; values are <see cref="string"/>.</summary>
    public static AttributeDataType Text => new(AttributeTypeDataType.Text);
    /// <summary>A link to an object of another class; values are the related object's id, a <see cref="long"/>.</summary>
    public static AttributeDataType Relation => new(AttributeTypeDataType.Relation);
    /// <summary>A yes/no value; values are <see cref="bool"/>.</summary>
    public static AttributeDataType Boolean => new(AttributeTypeDataType.Boolean);
    /// <summary>A link to a document; values are the document handle, a <see cref="long"/>.</summary>
    public static AttributeDataType Document => new(AttributeTypeDataType.Document);
    /// <summary>Formatted text; values are <see cref="string"/>.</summary>
    public static AttributeDataType FormattedText => new(AttributeTypeDataType.FormattedText);
    /// <summary>A decimal number; values are <see cref="decimal"/>.</summary>
    public static AttributeDataType Decimal => new(AttributeTypeDataType.Decimal);
    /// <summary>Encrypted short text; values are <see cref="string"/>.</summary>
    public static AttributeDataType EncryptedAlphanumeric => new(AttributeTypeDataType.EncryptedAlphanumeric);

    /// <summary>The data type for <paramref name="dataType"/>.</summary>
    public static AttributeDataType Get(AttributeTypeDataType dataType) => new(dataType);

    /// <summary>The data type as OnBase names it.</summary>
    public AttributeTypeDataType DataType { get; }

    /// <summary>The .NET type values of this data type convert to.</summary>
    public Type CommonType => DataType switch
    {
        AttributeTypeDataType.LargeInteger or AttributeTypeDataType.Relation or AttributeTypeDataType.Document => typeof(long),
        AttributeTypeDataType.DateTime => typeof(System.DateTime),
        AttributeTypeDataType.Date => typeof(DateOnly),
        AttributeTypeDataType.Currency or AttributeTypeDataType.Decimal => typeof(decimal),
        AttributeTypeDataType.Float => typeof(double),
        AttributeTypeDataType.Boolean => typeof(bool),
        _ => typeof(string),
    };

    /// <inheritdoc />
    public bool Equals(AttributeDataType other) => other.DataType == DataType;

    /// <inheritdoc />
    public override bool Equals([NotNullWhen(true)] object? obj) => obj switch
    {
        AttributeDataType other => Equals(other),
        AttributeTypeDataType dataType => dataType == DataType,
        Type type => type == CommonType,
        _ => false,
    };

    /// <inheritdoc />
    public override int GetHashCode() => DataType.GetHashCode();

    /// <summary>Whether the two data types are the same.</summary>
    public static bool operator ==(AttributeDataType left, AttributeDataType right) => left.Equals(right);
    /// <summary>Whether the two data types differ.</summary>
    public static bool operator !=(AttributeDataType left, AttributeDataType right) => !left.Equals(right);

    /// <inheritdoc />
    public override string ToString() => DataType.ToString();
}
