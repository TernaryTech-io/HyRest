using System.Globalization;

namespace HyRest.OnBase.Core;

/// <summary>Converts values for floating-point keyword types.</summary>
public class KeywordFloatingPointProvider : KeywordDataTypeProvider
{
    /// <summary>Creates a converter for <paramref name="keywordType"/>.</summary>
    public KeywordFloatingPointProvider(KeywordType keywordType, string formatString = "{0:0.000000}", IFormatProvider? optionalFormatProvider = null)
        : base(keywordType, formatString, optionalFormatProvider ?? CreateFloatingPointFormat())
    {

    }   
    /// <summary>The invariant number format OnBase uses for floating-point values.</summary>
    public static CultureInfo CreateFloatingPointFormat()
    {
        var culture = (CultureInfo)CultureInfo.CurrentCulture.Clone();
        var nfi = (NumberFormatInfo)culture.NumberFormat.Clone();
        nfi.CurrencyDecimalDigits = 6;
        nfi.NumberDecimalDigits = 6;
        nfi.PercentDecimalDigits = 6;
        culture.NumberFormat = nfi;
        return culture;
    }
    /// <inheritdoc />
    public override double? ToDouble(object? value)
    {
        return base.ToDouble(value);
    }
    /// <inheritdoc />
    public override object? Parse(object? value)
        => ToDouble(value);
}