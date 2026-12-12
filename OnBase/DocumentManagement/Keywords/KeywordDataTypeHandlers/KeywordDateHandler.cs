namespace HyRest.OnBase.Core;

/// <summary>Converts values for date keyword types.</summary>
public class KeywordDateProvider : KeywordDataTypeProvider
{
    /// <summary>Creates a converter for <paramref name="keywordType"/>.</summary>
    public KeywordDateProvider(KeywordType keywordType, string formatString = "{0:yyyy-MM-dd}", IFormatProvider? optionalFormatProvider = null)
        : base(keywordType, formatString, optionalFormatProvider)
    {

    }
    /// <inheritdoc />
    public override object? Parse(object? value)
        => ToDateOnly(value);
}