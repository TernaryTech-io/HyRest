using Ternary.Data.Conversion.Providers;

namespace HyRest.OnBase.Core;

/// <summary>
/// The values of one keyword. Values are converted and validated against the keyword type (data type,
/// length, case and mask) before they are stored.
/// </summary>
public class KeywordValueCollection : ValueCollection<KeywordValue, KeywordValueModel>
{
    private readonly OnBaseCore _core;

    /// <summary>Converts and validates values for the keyword type.</summary>
    protected readonly IDataTypeConversionProvider _handler;

    internal KeywordValueCollection(OnBaseCore core, ICollection<KeywordValueModel> values, IDataTypeConversionProvider handler) : base(values)
    {
        _core = core;
        _handler = handler;
    }

    /// <inheritdoc />
    protected override KeywordValue? FromModel(KeywordValueModel? model)
        => model is null ? null : new KeywordValue(_core, model, _handler);

    /// <inheritdoc />
    protected override KeywordValueModel ToModel(KeywordValue item)
        => item.GetModel();

    internal void AddRange(IEnumerable<object> values, bool keywordGroupMember)
    {
        foreach (var value in values.ToList())
            Add(value, keywordGroupMember);
    }

    internal void TryAddRange(IEnumerable<object> values, bool keywordGroupMember, out List<Exception> exceptions)
    {
        exceptions = [];
        foreach (var value in values.ToList())
        {
            if (!TryAdd(value, keywordGroupMember, out Exception? ex))
                exceptions.Add(ex!);
        }
    }

    internal void Add(object value, bool keywordGroupMember)
    {
        if (!TryAdd(value, keywordGroupMember, out Exception? ex))
            throw ex!;
    }

    /// <summary>Adds a value. A keyword in a keyword group holds one value, so adding replaces it.</summary>
    internal bool TryAdd(object value, bool keywordGroupMember, out Exception? ex)
    {
        ex = null;
        try
        {
            string text = Convert(value);
            lock (_lock)
            {
                if (_items.Any(v => v.Value == text))
                    return true;
                if (keywordGroupMember)
                    _items.Clear();
                _items.Add(new KeywordValueModel { Value = text });
            }
            return true;
        }
        catch (Exception e)
        {
            ex = e;
            return false;
        }
    }

    /// <summary>
    /// Replaces <paramref name="oldValue"/> with <paramref name="newValue"/>. When the keyword has no such
    /// value, <paramref name="newValue"/> is added instead.
    /// </summary>
    internal void Update(object oldValue, object newValue, bool keywordGroupMember = false)
    {
        string newText = Convert(newValue);
        lock (_lock)
        {
            var existing = FindExisting(oldValue);
            if (existing != null)
            {
                existing.Value = newText;
                existing.FormattedValue = null;
                return;
            }
            if (_items.Any(v => v.Value == newText))
                return;
            if (keywordGroupMember)
                _items.Clear();
            _items.Add(new KeywordValueModel { Value = newText });
        }
    }

    /// <summary>Removes <paramref name="oldValue"/> if the keyword has it.</summary>
    internal void Remove(object oldValue)
    {
        lock (_lock)
        {
            var existing = FindExisting(oldValue);
            if (existing != null)
                _items.Remove(existing);
        }
    }

    internal void ClearValues()
    {
        lock (_lock)
            _items.Clear();
    }

    private string Convert(object value)
        => _handler.ToString(_handler.Parse(value))
           ?? throw new ConversionException($"The value '{value}' could not be converted for this keyword.", _handler.Exception);

    // Matches the stored text first, so a stored value that no longer converts (say, one saved before a mask
    // was added) can still be found; then the value as the keyword type would store it.
    private KeywordValueModel? FindExisting(object value)
    {
        string? raw = value.ToString();
        var match = _items.FirstOrDefault(v => string.Equals(v.Value, raw, StringComparison.OrdinalIgnoreCase));
        if (match != null)
            return match;
        string? converted;
        try { converted = _handler.ToString(_handler.Parse(value)); }
        catch (ConversionException) { return null; }
        return _items.FirstOrDefault(v => string.Equals(v.Value, converted, StringComparison.OrdinalIgnoreCase));
    }
}
