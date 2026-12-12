using System.Globalization;

namespace HyRest.OnBase.Core;

/// <summary>Converts values for currency keyword types.</summary>
public class KeywordCurrencyProvider : KeywordDataTypeProvider
{
    /// <summary>Creates a converter for <paramref name="keywordType"/>.</summary>
    public KeywordCurrencyProvider(KeywordType keywordType, string formatString = "{0:#.00}", IFormatProvider? optionalFormatProvider = null)
        : base(keywordType, formatString, optionalFormatProvider, NumberStyles.Currency)
    {

    }    
    /// <summary>The number format for the keyword type's currency format, or <see langword="null"/> if it has none.</summary>
    public static IFormatProvider? CreateCurrencyProvider(KeywordType keyType)
    {
        if (keyType.CurrencyFormat != null)
            return keyType.CurrencyFormat.FormatProvider;
        else return null;
    }
    /// <inheritdoc />
    public override object? Parse(object? value)
        =>  base.ToDecimal(value);
    /// <inheritdoc />
    public override string? ToString(object? value)
    {
        if (value == null)
            throw new ConversionException("The value passed was null");
        var result = base.ToString(value);
        if (result == null)
            throw new ConversionException("The value failed to convert to string.");
        return result;
    }
}