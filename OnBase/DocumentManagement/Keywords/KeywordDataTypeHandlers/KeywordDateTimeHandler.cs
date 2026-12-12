namespace HyRest.OnBase.Core;
/// <summary>Converts values for date and time keyword types.</summary>
public class KeywordDateTimeProvider : KeywordDataTypeProvider
{
    /// <summary>Creates a converter for <paramref name="keywordType"/>.</summary>
    public KeywordDateTimeProvider(KeywordType keywordType, string formatString = "{0:yyyy-MM-ddTHH:mm:ss}", IFormatProvider? optionalFormatProvider = null)
        : base(keywordType, formatString, optionalFormatProvider)
    {

    }
    /// <inheritdoc />
    public override object? Parse(object? value)
        => ToDateTime(value);
}
