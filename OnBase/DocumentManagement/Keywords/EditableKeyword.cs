
using Microsoft.Extensions.Logging;

namespace HyRest.OnBase.Core;

/// <summary>
/// A keyword whose values can be changed. Values are converted and checked against the keyword type's data type and mask as they are added.
/// </summary>
/// <remarks>Changes are sent to OnBase when the owning collection is saved, for example by <see cref="Document.UpdateKeywords"/>.</remarks>
public sealed class EditableKeyword : Keyword, IEditableKeyword
{
    private readonly bool _keywordGroupMember;
    internal EditableKeyword(OnBaseCore core, KeywordModel keyword, bool keywordGroupMember) : base(core, keyword)
    {
        _keywordGroupMember = keywordGroupMember;
    }
    /// <summary>Adds values; throws <see cref="Ternary.Data.Conversion.ConversionException"/> on the first one that does not fit.</summary>
    public EditableKeyword AddRange(IEnumerable<object> values)
    {
        values.ToList().ForEach(v => Add(v));
        return this;
    }
    /// <summary>Adds the values that fit and returns the errors for the rest.</summary>
    public EditableKeyword TryAddRange(IEnumerable<object> values, out List<Exception> exceptions)
    {
        exceptions = [];
        Values.TryAddRange(values, _keywordGroupMember, out exceptions);
        return this;
    }
    /// <summary>Adds a value; throws <see cref="Ternary.Data.Conversion.ConversionException"/> if it does not fit the keyword type.</summary>
    public EditableKeyword Add(object value)
    {
        Values.Add(value, _keywordGroupMember);
        return this;
    }
    /// <summary>Adds a value if it fits the keyword type; otherwise returns the error.</summary>
    public EditableKeyword TryAdd(object value, out Exception? ex)
    {
        ex = null;
        Values.TryAdd(value, _keywordGroupMember, out ex);
        return this;
    }
    /// <summary>Replaces <paramref name="oldValue"/> with <paramref name="newValue"/>, or adds <paramref name="newValue"/> if <paramref name="oldValue"/> is not there.</summary>
    public EditableKeyword Update(object oldValue, object newValue)
    {
        Values.Update(oldValue, newValue, _keywordGroupMember);
        return this;
    }
    /// <summary>Removes a value, if present.</summary>
    public EditableKeyword Remove(object oldValue)
    {
        Values.Remove(oldValue);
        return this;
    }
    /// <summary>Removes every value.</summary>
    public EditableKeyword ClearValues()
    {
       Values.ClearValues();
        return this;
    }
    internal Keyword ToKeyword()
    {
        return new Keyword(Module, Item);
    }
    IEditableKeyword IEditableKeyword.AddRange(IEnumerable<object> values)
        => AddRange(values);
    IEditableKeyword IEditableKeyword.Add(object value)
        => Add(value);
    IEditableKeyword IEditableKeyword.Update(object oldValue, object newValue)
        => Update(oldValue, newValue);
    IEditableKeyword IEditableKeyword.ClearValues()
        => ClearValues();
}

/// <summary>A keyword whose values can be changed.</summary>
public interface IEditableKeyword : IKeyword
{
    /// <summary>Adds values.</summary>
    IEditableKeyword AddRange(IEnumerable<object> values);
    /// <summary>Adds a value.</summary>
    IEditableKeyword Add(object value);
    /// <summary>Replaces a value, or adds the new one if the old one is not there.</summary>
    IEditableKeyword Update(object oldValue, object newValue);
    /// <summary>Removes every value.</summary>
    IEditableKeyword ClearValues();
}