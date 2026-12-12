using System.Globalization;
using Ternary.Data.Conversion;

namespace HyRest.OnBase.Core;

/// <summary>Converts values for Numeric 20 (decimal) keyword types.</summary>
public class KeywordNumeric20Provider: KeywordDataTypeProvider
{
    /// <summary>Creates a converter for <paramref name="keywordType"/>.</summary>
    public KeywordNumeric20Provider(KeywordType keywordType, string formatString = "{0:#}", IFormatProvider? optionalFormatProvider = null) 
        : base(keywordType, formatString, optionalFormatProvider ?? CreateNumericFormat())
    {

    }
    /// <inheritdoc />
    public override object? Parse(object? value)
        => ToDecimal(value);
    /// <inheritdoc />
    public override decimal? ToDecimal(object? value)
    {
        var str = value?.ToString() ?? string.Empty;
        if (str.Length > 20)
            throw new ConversionException("The value was over the alloted 20 character limit");
        return base.ToDecimal(value);
    }
    /// <inheritdoc />
    public override string? ToString(object? value)
    {
        if (value == null)
            throw new ConversionException("The value passed was null");
        string? result = base.ToString(value)?.Trim();
        if(result == null)
            throw new ConversionException("The converted value was null");
        if (result.Length > 20)
            throw new ConversionException("The value was over the alloted 20 character limit");
        return ApplyMask(result);
    }
    /// <summary>The invariant number format OnBase uses for numeric values.</summary>
    public static CultureInfo CreateNumericFormat()
    {
        var culture = (CultureInfo)CultureInfo.CurrentCulture.Clone();
        var nfi = (NumberFormatInfo)culture.NumberFormat.Clone();
        nfi.CurrencyDecimalDigits = 0;
        nfi.NumberDecimalDigits = 0;
        nfi.PercentDecimalDigits = 0;
        culture.NumberFormat = nfi;
        return culture;
    }
}
