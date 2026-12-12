namespace HyRest.OnBase.WorkView;

/// <summary>A WorkView object to create: set its values, then call <see cref="CreateAsync"/>.</summary>
public sealed class NewWorkViewObject : OnBaseRestService
{
    private readonly Dictionary<string, string?> _values = [];

    internal NewWorkViewObject(OnBaseWorkView module, Class cls) : base(module) => Class = cls;

    private OnBaseWorkView WorkView => (OnBaseWorkView)Module;

    /// <summary>The class the object will be created in.</summary>
    public Class Class { get; }

    /// <summary>
    /// Whether the object is active once created. Defaults to <see langword="true"/>, so it shows up in filters;
    /// OnBase's own default is inactive.
    /// </summary>
    public bool Activate { get; set; } = true;

    /// <summary>Sets an attribute value.</summary>
    /// <param name="identifier">The attribute name, id or data address.</param>
    /// <param name="value">A value of the attribute's type, or text OnBase can read as one.</param>
    /// <returns>This object, to chain calls.</returns>
    /// <exception cref="FormatException">The value is not valid for the attribute.</exception>
    /// <exception cref="InvalidOperationException">The attribute cannot be set.</exception>
    public NewWorkViewObject SetValue(string identifier, object? value)
    {
        var (address, formatted) = Sync(ct => WorkViewObject.FormatAsync(Class, identifier, value, ct));
        _values[address] = formatted;
        return this;
    }

    /// <summary>Creates the object.</summary>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The object as OnBase stored it, or <see langword="null"/> if the class no longer exists.</returns>
    /// <exception cref="WorkViewValidationException">OnBase rejected a value, or a unique attribute was duplicated.</exception>
    public async Task<WorkViewObject?> CreateAsync(CancellationToken token = default)
    {
        var model = new ObjectCreateModel { ActivateObject = Activate };
        foreach (var (address, value) in _values)
            model.Values[address] = value ?? string.Empty;
        var created = await WorkView.Service.CreateObject(Class.Id.ToString(), model, token).ConfigureAwait(false);
        if (string.IsNullOrEmpty(created?.Key))
            return null;
        return await Class.GetObjectAsync(created.Key, token).ConfigureAwait(false)
            ?? new WorkViewObject(WorkView, created.Key, Class,
                new AttributeValueCollection(_values.Select(v => new AttributeValue(v.Key, v.Value, Class.FindAttribute(v.Key)))));
    }

    /// <inheritdoc cref="CreateAsync"/>
    public WorkViewObject? Create() => Sync(CreateAsync);
}
