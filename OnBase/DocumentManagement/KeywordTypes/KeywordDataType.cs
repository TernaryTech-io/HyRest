using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Ternary.Data.Conversion.Providers;
using HyRest.Utilities;

namespace HyRest.OnBase.Core;

/// <summary>A keyword type's data type, with the .NET type its values convert to.</summary>
public struct KeywordDataType : IEquatable<KeywordDataType>
{
    /// <summary>Text.</summary>
    public static KeywordDataType Alphanumeric => new KeywordDataType
    {
        DataType = KeywordTypeDataType.Alphanumeric
    };
    /// <summary>An amount in the default currency.</summary>
    public static KeywordDataType Currency => new KeywordDataType
    {
        DataType = KeywordTypeDataType.Currency
    };
    /// <summary>An amount in a currency the keyword type names.</summary>
    public static KeywordDataType SpecificCurrency => new KeywordDataType
    {
        DataType = KeywordTypeDataType.SpecificCurrency
    };
    /// <summary>A date.</summary>
    public static KeywordDataType Date => new KeywordDataType
    {
        DataType = KeywordTypeDataType.Date
    };
    /// <summary>A date and time.</summary>
    public static KeywordDataType DateTime => new KeywordDataType
    {
        DataType = KeywordTypeDataType.DateTime
    };
    /// <summary>A whole number of up to 9 digits.</summary>
    public static KeywordDataType Numeric9 => new KeywordDataType
    {
        DataType = KeywordTypeDataType.Numeric9
    };
    /// <summary>A number of up to 20 digits.</summary>
    public static KeywordDataType Numeric20 => new KeywordDataType
    {
        DataType = KeywordTypeDataType.Numeric20
    };
    /// <summary>A floating-point number.</summary>
    public static KeywordDataType FloatingPoint => new KeywordDataType
    {
        DataType = KeywordTypeDataType.FloatingPoint
    };
    /// <summary>The data type with this name.</summary>
    public static KeywordDataType Get(string DataType)
    {
        if (DataType ==  "Currency")
            return KeywordDataType.Currency;
        if (DataType == "SpecificCurrency")
            return KeywordDataType.SpecificCurrency;
        if (DataType == "Numeric20")
            return KeywordDataType.Numeric20;
        if (DataType == "Numeric9")
            return KeywordDataType.Numeric9;
        if (DataType == "Date")
            return KeywordDataType.Date;
        if (DataType == "DateTime")
            return KeywordDataType.DateTime;
        if (DataType == "FloatingPoint")
            return KeywordDataType.FloatingPoint;
        if (DataType == "Alphanumeric")
            return KeywordDataType.Alphanumeric;
        throw new Exception("The datatype has not been implemented.");
    }
    /// <summary>The data type for an API data type value.</summary>
    public static KeywordDataType Get(KeywordTypeDataType DataType)
    {
        if (DataType == KeywordTypeDataType.Currency)
            return KeywordDataType.Currency;
        if (DataType == KeywordTypeDataType.SpecificCurrency)
            return KeywordDataType.SpecificCurrency;
        if (DataType == KeywordTypeDataType.Numeric20)
            return KeywordDataType.Numeric20;
        if (DataType == KeywordTypeDataType.Numeric9)
            return KeywordDataType.Numeric9;
        if (DataType == KeywordTypeDataType.Date)
            return KeywordDataType.Date;
        if (DataType == KeywordTypeDataType.DateTime)
            return KeywordDataType.DateTime;
        if (DataType == KeywordTypeDataType.FloatingPoint)
            return KeywordDataType.FloatingPoint;
        if (DataType == KeywordTypeDataType.Alphanumeric)
            return KeywordDataType.Alphanumeric;
        throw new Exception("The datatype has not been implemented.");
    }
    /// <summary>The API data type value.</summary>
    [HyRestConverter<JsonStringEnumConverter>]
    public KeywordTypeDataType DataType { get; set; }
    /// <summary>The .NET type values convert to.</summary>
    [HyRestConverter<TypeToStringConverter>]
    public Type CommonType
    {
        get => DataType switch
        {
            KeywordTypeDataType.SpecificCurrency => typeof(decimal),
            KeywordTypeDataType.Currency => typeof(decimal),
            KeywordTypeDataType.Numeric20 => typeof(decimal),
            KeywordTypeDataType.Numeric9 => typeof(long),
            KeywordTypeDataType.DateTime => typeof(DateTime),
            KeywordTypeDataType.Date => typeof(DateOnly),
            KeywordTypeDataType.FloatingPoint => typeof(double),
            KeywordTypeDataType.Alphanumeric => typeof(string),
            _ => throw new NotImplementedException("This datatype has not been implemented.")
        };
    }
    /// <summary>The converter for values of <paramref name="type"/>.</summary>
    public IDataTypeConversionProvider GetProvider(KeywordType type)
    {
        if (DataType == KeywordTypeDataType.Currency
            || DataType == KeywordTypeDataType.SpecificCurrency)
            return new KeywordCurrencyProvider(type);
        if (DataType == KeywordTypeDataType.Numeric20)
            return new KeywordNumeric20Provider(type);
        if (DataType == KeywordTypeDataType.Numeric9)
            return new KeywordNumeric9Provider(type);
        if (DataType == KeywordTypeDataType.Date)
            return new KeywordDateProvider(type);
        if (DataType == KeywordTypeDataType.DateTime)
            return new KeywordDateTimeProvider(type);
        if (DataType == KeywordTypeDataType.FloatingPoint)
            return new KeywordFloatingPointProvider(type);
        if (DataType == KeywordTypeDataType.Alphanumeric)
            return new KeywordAlphanumericProvider(type);
        throw new Exception("The datatype has not been implemented.");
    }

    bool IEquatable<KeywordDataType>.Equals(KeywordDataType other)
        => Equals(other);
    /// <inheritdoc />
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        if (obj is KeywordDataType kdt)
            return kdt.DataType == this.DataType;
        else if (obj is KeywordTypeDataType ktdt)
            return ktdt == this.DataType;
        else if (obj is Type type)
            return type == CommonType;
        else
            return false;
    }
    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(DataType, CommonType);
    /// <summary>Whether two data types are the same.</summary>
    public static bool operator ==(KeywordDataType left, KeywordDataType right) => left.Equals(right);
    /// <summary>Whether two data types differ.</summary>
    public static bool operator !=(KeywordDataType left, KeywordDataType right) => !left.Equals(right);
    /// <summary>Whether a data type equals an object.</summary>
    public static bool operator ==(KeywordDataType left, object? right) => left.Equals(right);
    /// <summary>Whether a data type differs from an object.</summary>
    public static bool operator !=(KeywordDataType left, object? right) => !left.Equals(right);
}