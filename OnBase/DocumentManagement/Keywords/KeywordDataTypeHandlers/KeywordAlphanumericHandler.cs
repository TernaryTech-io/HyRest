namespace HyRest.OnBase.Core;

public class KeywordAlphanumericProvider : KeywordDataTypeProvider
{
    public KeywordAlphanumericProvider(KeywordType keywordType, string formatString = "{0}", bool trimValues = true,
        IFormatProvider? optionalFormatProvider = null)
        : base(keywordType, formatString, optionalFormatProvider)
    {
        
    }
    public override string? Parse(object? value)
        => ToString(value);
    public override string? ToString(object? value)
    {
        if (value == null)
            throw new ConversionException("The value passed was null");
        string? result = base.ToString(value)?.Trim();
        if (result == null)
            throw new ConversionException("The value could not be converted to a string.");
        if (KeywordType.AlphanumericSettings != null)
        {
            if (KeywordType.AlphanumericSettings.CaseOptions == AlphanumericCaseOptions.Uppercase)
                result = result.ToUpper();
            if (result.Length > KeywordType.AlphanumericSettings.MaximumLength)
                result = result.Substring(0, (int)KeywordType.AlphanumericSettings.MaximumLength);
        }
        return ApplyMask(result);
    }
}
