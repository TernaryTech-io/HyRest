using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HyRest.OnBase.WorkView;

public class AttributeDateProvider : AttributeDataTypeProvider
{
    public AttributeDateProvider(Attribute attribute, string formatString = "{0:yyyy-MM-dd}", IFormatProvider? optionalFormatProvider = null)
        : base(attribute, formatString, optionalFormatProvider)
    {

    }
    /// <inheritdoc />
    public override object? Parse(object? value)
        => ToDateOnly(value);
}
