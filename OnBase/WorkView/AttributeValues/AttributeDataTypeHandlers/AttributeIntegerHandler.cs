using System.Globalization;
using Ternary.Data.Conversion;

namespace HyRest.OnBase.WorkView;

public class AttributeIntegerHandler : AttributeDataTypeProvider
{
    public AttributeIntegerHandler(Attribute attribute, 
        string formatString = "{0:#}", IFormatProvider? 
        optionalProvider = null) 
        : base(attribute, formatString, optionalProvider)
    {

    }
    /// <inheritdoc />
    public override long? ToLong(object? value)
    {
        if (value == null)
            throw new ConversionException("The value passed was null");
        var str = value?.ToString() ?? string.Empty;
        return base.ToLong(value);
    }
    /// <inheritdoc />
    public override object? Parse(object? value)
        => ToLong(value);
}
