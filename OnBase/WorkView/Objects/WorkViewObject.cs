using HyRest.Utilities;
using System.Text.Json.Serialization;

namespace HyRest.OnBase.WorkView;

/// <summary>A WorkView object: one record of a class.</summary>
/// <remarks>
/// Read values with the indexer or <see cref="GetValue{T}"/>; change them with <see cref="SetValue"/>
/// and send the changes with <see cref="SaveAsync"/>. An object read from a query holds only the query's columns;
/// <see cref="ReloadAsync"/> reads all of its values.
/// </remarks>
public sealed class WorkViewObject : OnBaseRestService
{
    private readonly Dictionary<string, string?> _changes = [];
    private AttributeValueCollection _values;

    internal WorkViewObject(OnBaseWorkView module, string key, Class? cls, AttributeValueCollection values) : base(module)
    {
        Key = key;
        Class = cls;
        _values = values;
    }

    internal static async Task<WorkViewObject> FromModelAsync(OnBaseWorkView module, Class? cls, ObjectModel model,
        IReadOnlyDictionary<string, Attribute?>? known, CancellationToken token)
    {
        var values = new List<AttributeValue>(model.Values.Count);
        foreach (var (address, raw) in model.Values)
        {
            Attribute? attribute = null;
            if (known is not null && known.TryGetValue(address, out var k))
                attribute = k;
            else if (cls is not null)
                attribute = (await cls.ResolveAsync(address, token).ConfigureAwait(false)).Attribute;
            values.Add(new AttributeValue(address, raw, attribute));
        }
        return new WorkViewObject(module, model.Key ?? string.Empty, cls, new AttributeValueCollection(values));
    }

    private OnBaseWorkView WorkView => (OnBaseWorkView)Module;

    /// <summary>The object key OnBase uses to identify it.</summary>
    public string Key { get; }

    /// <summary>The object's class, or <see langword="null"/> when it was read by key alone.</summary>
    [JsonIgnore]
    public Class? Class { get; }

    /// <summary>The attribute values OnBase returned.</summary>
    public AttributeValueCollection Values => _values;

    /// <summary>The value of the attribute with this name, id or data address, typed by the attribute.</summary>
    public object? this[string identifier] => _values[identifier]?.Value;

    /// <summary>The value of an attribute converted to <typeparamref name="T"/>, or the default when it is empty or missing.</summary>
    /// <param name="identifier">The attribute name, id or data address.</param>
    public T? GetValue<T>(string identifier) => _values[identifier] is { } value ? value.GetValue<T>() : default;

    /// <summary>Whether values were set that <see cref="SaveAsync"/> has not sent yet.</summary>
    public bool HasChanges => _changes.Count > 0;

    /// <summary>
    /// Sets an attribute value, to be sent with <see cref="SaveAsync"/>. Pass <see langword="null"/> to clear it.
    /// </summary>
    /// <param name="identifier">The attribute name, id or data address. Names need the object's class.</param>
    /// <param name="value">A value of the attribute's type, or text OnBase can read as one.</param>
    /// <returns>This object, to chain calls.</returns>
    /// <exception cref="FormatException">The value is not valid for the attribute.</exception>
    /// <exception cref="InvalidOperationException">The attribute cannot be changed.</exception>
    public WorkViewObject SetValue(string identifier, object? value)
    {
        var (address, formatted) = Sync(ct => FormatAsync(Class, identifier, value, ct));
        _changes[address] = formatted;
        return this;
    }

    internal static async Task<(string Address, string? Value)> FormatAsync(Class? cls, string identifier, object? value, CancellationToken token)
    {
        if (cls is null)
        {
            if (!ResolvedAddress.IsAddress(identifier))
                throw new InvalidOperationException($"'{identifier}' is not a data address, and the object's class is not known. Read the object through its class to use attribute names.");
            return (identifier, value is null ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
        }
        var resolved = await cls.ResolveAsync(identifier, token).ConfigureAwait(false);
        if (resolved.Attribute is { IsMutable: false } || resolved.Address.Contains('.'))
            throw new InvalidOperationException($"Attribute '{identifier}' of class '{cls.Name}' cannot be changed.");
        var formatted = resolved.Attribute is { } attribute
            ? attribute.Format(value)
            : value is null ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        return (resolved.Address, formatted);
    }

    /// <summary>Sends the values set with <see cref="SetValue"/>.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns><see langword="false"/> if the object no longer exists; <see langword="true"/> otherwise, including when there was nothing to send.</returns>
    /// <exception cref="WorkViewValidationException">OnBase rejected a value.</exception>
    public async Task<bool> SaveAsync(CancellationToken token = default)
    {
        if (_changes.Count == 0)
            return true;
        var model = new ObjectUpdateModel();
        foreach (var (address, value) in _changes)
            model.Values[address] = value ?? string.Empty;
        if (!await WorkView.Service.UpdateObject(Key, model, token).ConfigureAwait(false))
            return false;
        _values = new AttributeValueCollection(Merge(_values, _changes));
        _changes.Clear();
        return true;
    }

    /// <inheritdoc cref="SaveAsync"/>
    public bool Save() => Sync(SaveAsync);

    /// <summary>Forgets the values set with <see cref="SetValue"/> that were not saved.</summary>
    public void DiscardChanges() => _changes.Clear();

    /// <summary>Marks the object as deleted.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns><see langword="false"/> if the object no longer exists.</returns>
    /// <exception cref="WorkViewValidationException">OnBase refused, for example because a script cancelled the delete.</exception>
    public Task<bool> DeleteAsync(CancellationToken token = default) => WorkView.Service.DeleteObject(Key, token);

    /// <inheritdoc cref="DeleteAsync"/>
    public bool Delete() => Sync(DeleteAsync);

    /// <summary>Reads all of the object's own attribute values again.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns>A fresh copy, or <see langword="null"/> if the object no longer exists.</returns>
    public Task<WorkViewObject?> ReloadAsync(CancellationToken token = default) => WorkView.GetObjectAsync(Key, Class, token);

    /// <inheritdoc cref="ReloadAsync"/>
    public WorkViewObject? Reload() => Sync(ReloadAsync);

    /// <summary>
    /// Reads chosen values, including values of related objects through dotted paths such as <c>Customer.Name</c>.
    /// </summary>
    /// <param name="identifiers">Attribute names, ids or data addresses. Names need the object's class.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<AttributeValueCollection> GetValuesAsync(IEnumerable<string> identifiers, CancellationToken token = default)
    {
        var columns = new List<ResolvedAddress>();
        foreach (var identifier in identifiers)
            columns.Add(Class is null ? new ResolvedAddress(identifier, null) : await Class.ResolveAsync(identifier, token).ConfigureAwait(false));
        if (columns.Count == 0)
            return new AttributeValueCollection([]);
        var query = new ObjectQueryModel { Columns = columns.Select(c => new ColumnModel { DataAddress = c.Address }).ToList() };
        var model = await WorkView.Service.GetViewData(Key, query, token).ConfigureAwait(false);
        if (model is null)
            return new AttributeValueCollection([]);
        var known = columns.GroupBy(c => c.Address).ToDictionary(g => g.Key, g => g.First().Attribute);
        var result = await FromModelAsync(WorkView, Class, model, known, token).ConfigureAwait(false);
        return result.Values;
    }

    /// <inheritdoc cref="GetValuesAsync"/>
    public AttributeValueCollection GetValues(params IEnumerable<string> identifiers) => Sync(ct => GetValuesAsync(identifiers, ct));

    private static IEnumerable<AttributeValue> Merge(AttributeValueCollection values, Dictionary<string, string?> changes)
    {
        foreach (var value in values)
            yield return changes.TryGetValue(value.DataAddress, out var changed)
                ? new AttributeValue(value.DataAddress, changed, value.Attribute)
                : value;
        foreach (var (address, changed) in changes)
            if (values.All(v => v.DataAddress != address))
                yield return new AttributeValue(address, changed, null);
    }

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);
}
