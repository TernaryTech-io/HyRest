using System.Globalization;
using Ternary.Data.Conversion.Providers;

namespace HyRest.OnBase.Core;

public abstract class KeywordDataTypeProvider : DataTypeConversionProvider
{
    private readonly KeywordType _keywordType;
    public KeywordDataTypeProvider(KeywordType keywordType, 
        string formatString = "{0}",
        IFormatProvider? optionalProvider = null,
        NumberStyles numberStyles = NumberStyles.None,
        DateTimeStyles dateTimeStyles = DateTimeStyles.None,
        string[]? dateFormatStrings = null)
        : base(formatString, optionalProvider ?? keywordType.Culture, numberStyles, dateTimeStyles,dateFormatStrings)
    {
        _keywordType = keywordType;
    }
    /// <summary>The keyword type whose settings drive the conversion.</summary>
    public KeywordType KeywordType => _keywordType;

    /// <summary>
    /// Fits <paramref name="value"/> to the keyword type's mask, if it has one.
    /// </summary>
    /// <returns>The masked value, or <paramref name="value"/> unchanged when the keyword type has no mask.</returns>
    /// <exception cref="ConversionException">The value does not fit the mask.</exception>
    protected string ApplyMask(string value)
    {
        var settings = _keywordType.MaskSettings;
        if (settings?.MaskString is not { Length: > 0 } maskString)
            return value;
        var mask = new OnBaseKeywordMask(maskString, settings.StaticCharacters, settings.FullFieldRequired);
        return mask.TryApplyMask(value, out var masked)
            ? masked
            : throw new ConversionException($"The value does not fit the mask of keyword type {_keywordType.Id}: {masked}");
    }
}