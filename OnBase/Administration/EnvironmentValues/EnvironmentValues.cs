namespace HyRest.OnBase.Administration;

/// <summary>
/// Environment Value Management (EVM): sets of values, such as server paths and connection strings, that change
/// when configuration moves from one OnBase environment to another.
/// </summary>
public sealed class EnvironmentValues : OnBaseRestService
{
    private readonly OnBaseAdministration _module;

    internal EnvironmentValues(OnBaseAdministration module) : base(module)
    {
        _module = module;
    }

    private OnBaseAdministrationService Service => _module.Service;

    /// <summary>The configuration types EVM can set values for.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<EvConfigType>> GetConfigTypesAsync(CancellationToken token = default)
        => await Service.GetEvConfigTypes(token).ConfigureAwait(false) ?? [];

    /// <summary>The current (source) values of one configuration type.</summary>
    /// <param name="configurationTypeId">The configuration type id, from <see cref="GetConfigTypesAsync"/>.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<SourceValue>> GetSourceValuesAsync(string configurationTypeId, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(configurationTypeId);
        return await Service.GetSourceValues(configurationTypeId, token).ConfigureAwait(false) ?? [];
    }

    /// <summary>The value sets.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<ValueSetModel>> GetValueSetsAsync(CancellationToken token = default)
        => (await Service.GetValueSets(token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>Creates a value set.</summary>
    /// <param name="name">The value set name.</param>
    /// <param name="copySourceId">The id of a value set to copy values from, if any.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<ValueSetModel> CreateValueSetAsync(string name, string? copySourceId = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return await Service.CreateValueSet(new ValueSetModel { Name = name, CopySource = copySourceId }, token).ConfigureAwait(false)
            ?? throw new InvalidOperationException("OnBase did not return the new value set.");
    }

    /// <summary>Replaces a value set.</summary>
    /// <param name="valueSet">The value set, with its id.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The value set as OnBase saved it, or <see langword="null"/> if OnBase has no such value set.</returns>
    public Task<ValueSetModel?> UpdateValueSetAsync(ValueSetModel valueSet, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(valueSet);
        ArgumentException.ThrowIfNullOrEmpty(valueSet.Id);
        return Service.UpdateValueSet(valueSet.Id, valueSet, token);
    }

    /// <summary>Deletes a value set.</summary>
    /// <param name="valueSetId">The value set id.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns><see langword="false"/> if OnBase had no such value set.</returns>
    public Task<bool> DeleteValueSetAsync(string valueSetId, CancellationToken token = default)
        => Service.DeleteValueSet(valueSetId, token);

    /// <summary>The destination values in a value set: what each configuration item becomes in that environment.</summary>
    /// <param name="valueSetId">The value set id.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<IReadOnlyList<DestinationValueModel>> GetDestinationValuesAsync(string valueSetId, CancellationToken token = default)
        => (await Service.GetDestinationValues(valueSetId, token).ConfigureAwait(false))?.Items.ToList() ?? [];

    /// <summary>Creates a destination value.</summary>
    /// <param name="value">The destination value.</param>
    /// <param name="token">Cancels the request.</param>
    public async Task<DestinationValueModel> CreateDestinationValueAsync(DestinationValueModel value, CancellationToken token = default)
        => await Service.CreateDestinationValue(value, token).ConfigureAwait(false)
           ?? throw new InvalidOperationException("OnBase did not return the new destination value.");

    /// <summary>Replaces a destination value.</summary>
    /// <param name="destinationValueId">The destination value id.</param>
    /// <param name="value">The new value.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The value as OnBase saved it, or <see langword="null"/> if OnBase has no such value.</returns>
    public Task<DestinationValueModel?> UpdateDestinationValueAsync(string destinationValueId, DestinationValueModel value, CancellationToken token = default)
        => Service.UpdateDestinationValue(destinationValueId, value, token);

    /// <summary>Deletes a destination value.</summary>
    /// <param name="destinationValueId">The destination value id.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns><see langword="false"/> if OnBase had no such value.</returns>
    public Task<bool> DeleteDestinationValueAsync(string destinationValueId, CancellationToken token = default)
        => Service.DeleteDestinationValue(destinationValueId, token);
}
