using System.Globalization;

namespace HyRest.OnBase.WorkView;

/// <summary>
/// Converts WorkView attribute values between the strings the REST API exchanges and .NET values.
/// </summary>
/// <remarks>
/// The API uses culture-invariant text: <c>1995-06-29</c> for dates, <c>2018-02-21T21:17:28</c> for
/// date-times, a dot as the decimal separator.
/// </remarks>
public static class AttributeValueConverter
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly string[] DateFormats = ["yyyy-MM-dd", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFFFFFF", "yyyy-MM-ddTHH:mm:ssK", "yyyy-MM-ddTHH:mm:ss.FFFFFFFK"];

    /// <summary>
    /// Converts a value OnBase returned to the attribute's .NET type (see <see cref="AttributeDataType.CommonType"/>).
    /// </summary>
    /// <returns><see langword="null"/> for an empty value. A value that cannot be read as the type is returned as the original string.</returns>
    public static object? Parse(AttributeTypeDataType dataType, string? value)
    {
        if (string.IsNullOrEmpty(value))
            return null;
        return dataType switch
        {
            AttributeTypeDataType.LargeInteger or AttributeTypeDataType.Relation or AttributeTypeDataType.Document
                => long.TryParse(value, NumberStyles.Integer, Invariant, out var l) ? l : value,
            AttributeTypeDataType.Currency or AttributeTypeDataType.Decimal
                => decimal.TryParse(value, NumberStyles.Number, Invariant, out var m) ? m : value,
            AttributeTypeDataType.Float
                => double.TryParse(value, NumberStyles.Float, Invariant, out var d) ? d : value,
            AttributeTypeDataType.Date
                => TryParseDateTime(value, out var date) ? DateOnly.FromDateTime(date) : value,
            AttributeTypeDataType.DateTime
                => TryParseDateTime(value, out var dateTime) ? dateTime : value,
            AttributeTypeDataType.Boolean
                => TryParseBoolean(value, out var b) ? b : value,
            _ => value,
        };
    }

    /// <summary>
    /// Converts a .NET value to the text OnBase expects for the attribute's data type.
    /// </summary>
    /// <param name="dataType">The attribute's data type.</param>
    /// <param name="value">A value of the attribute's type, something convertible to it, or its text.</param>
    /// <returns>The text to send; <see langword="null"/> or empty to clear the value.</returns>
    /// <exception cref="FormatException"><paramref name="value"/> cannot be read as <paramref name="dataType"/>.</exception>
    public static string? Format(AttributeTypeDataType dataType, object? value)
    {
        if (value is null)
            return null;
        if (value is string { Length: 0 })
            return string.Empty;
        try
        {
            return dataType switch
            {
                AttributeTypeDataType.LargeInteger or AttributeTypeDataType.Relation or AttributeTypeDataType.Document
                    => ToLong(value).ToString(Invariant),
                AttributeTypeDataType.Currency or AttributeTypeDataType.Decimal
                    => ToDecimal(value).ToString(Invariant),
                AttributeTypeDataType.Float
                    => ToDouble(value).ToString("R", Invariant),
                AttributeTypeDataType.Date
                    => ToDate(value).ToString("yyyy-MM-dd", Invariant),
                AttributeTypeDataType.DateTime
                    => ToDateTime(value).ToString("yyyy-MM-ddTHH:mm:ss", Invariant),
                AttributeTypeDataType.Boolean
                    => ToBoolean(value) ? "true" : "false",
                _ => Convert.ToString(value, Invariant),
            };
        }
        catch (Exception ex) when (ex is InvalidCastException or OverflowException or FormatException)
        {
            throw new FormatException($"'{value}' is not a valid {dataType} value.", ex);
        }
    }

    private static long ToLong(object value) => value is string s
        ? long.Parse(s, NumberStyles.Integer, Invariant)
        : Convert.ToInt64(value, Invariant);

    private static decimal ToDecimal(object value) => value is string s
        ? decimal.Parse(s, NumberStyles.Number, Invariant)
        : Convert.ToDecimal(value, Invariant);

    private static double ToDouble(object value) => value is string s
        ? double.Parse(s, NumberStyles.Float, Invariant)
        : Convert.ToDouble(value, Invariant);

    private static DateOnly ToDate(object value) => value switch
    {
        DateOnly d => d,
        DateTime dt => DateOnly.FromDateTime(dt),
        DateTimeOffset dto => DateOnly.FromDateTime(dto.DateTime),
        string s when TryParseDateTime(s, out var parsed) => DateOnly.FromDateTime(parsed),
        _ => throw new FormatException(),
    };

    private static DateTime ToDateTime(object value) => value switch
    {
        DateTime dt => dt,
        DateTimeOffset dto => dto.DateTime,
        DateOnly d => d.ToDateTime(TimeOnly.MinValue),
        string s when TryParseDateTime(s, out var parsed) => parsed,
        _ => throw new FormatException(),
    };

    private static bool ToBoolean(object value) => value switch
    {
        bool b => b,
        string s when TryParseBoolean(s, out var parsed) => parsed,
        string => throw new FormatException(),
        _ => Convert.ToInt64(value, Invariant) != 0,
    };

    private static bool TryParseDateTime(string value, out DateTime result)
        => DateTime.TryParseExact(value, DateFormats, Invariant, DateTimeStyles.AllowWhiteSpaces, out result)
        || DateTime.TryParse(value, Invariant, DateTimeStyles.AllowWhiteSpaces, out result);

    private static bool TryParseBoolean(string value, out bool result)
    {
        switch (value.Trim().ToLowerInvariant())
        {
            case "true" or "1" or "yes" or "y" or "t":
                result = true;
                return true;
            case "false" or "0" or "no" or "n" or "f":
                result = false;
                return true;
            default:
                result = false;
                return false;
        }
    }
}
