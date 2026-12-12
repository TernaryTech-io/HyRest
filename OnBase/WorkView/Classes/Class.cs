using HyRest.Utilities;
using System.Text.Json.Serialization;
using Ternary.Data.Conversion.Extensions;

namespace HyRest.OnBase.WorkView;

/// <summary>A WorkView class: a kind of object, with its attributes and filters.</summary>
public class Class : OnBaseItemTypeService<OnBaseWorkView, ClassModel>
{
    private readonly AsyncLazyList<Attribute> _attributes;
    private readonly AsyncLazyList<Filter> _filters;
    private ClassAccessRightsFlags? _accessRights;

    /// <summary>Wraps a class OnBase returned.</summary>
    public Class(OnBaseWorkView module, ClassModel item) : base(module, item)
    {
        _attributes = new(async token =>
        {
            var col = await Module.Service.GetAttributes(Item.Id, token).ConfigureAwait(false);
            return col?.Items.Select(a => new Attribute(Module, a)).ToList() ?? [];
        });
        _filters = new(async token =>
        {
            var col = await Module.Service.GetFilters(Item.Id, token).ConfigureAwait(false);
            return col?.Items.Select(f => new Filter(Module, f)).ToList() ?? [];
        });
    }

    // Filled while Classes loads, read only after it has.
    internal HashSet<long> ApplicationIds { get; } = [];

    /// <summary>The id of the class at the root of this class's inheritance, or 0.</summary>
    public long RootClassId => string.IsNullOrEmpty(Item.RootClassId) ? 0 : Item.RootClassId.ConvertTo<long>();

    /// <summary>The class's attributes.</summary>
    [JsonIgnore]
    public IReadOnlyList<Attribute> Attributes => Sync(GetAttributesAsync);

    /// <inheritdoc cref="Attributes"/>
    /// <param name="token">Cancels the request.</param>
    public Task<IReadOnlyList<Attribute>> GetAttributesAsync(CancellationToken token = default) => _attributes.GetAsync(token);

    /// <summary>The attribute with this id, name or system name, or <see langword="null"/>.</summary>
    public Attribute? FindAttribute(string identifier) => Attributes.FirstOrDefault(a => a.Matches(identifier));

    /// <summary>The class's filters.</summary>
    [JsonIgnore]
    public IReadOnlyList<Filter> Filters => Sync(GetFiltersAsync);

    /// <inheritdoc cref="Filters"/>
    /// <param name="token">Cancels the request.</param>
    public Task<IReadOnlyList<Filter>> GetFiltersAsync(CancellationToken token = default) => _filters.GetAsync(token);

    /// <summary>What the user may do with objects of the class, or <see langword="null"/> if OnBase did not say.</summary>
    [JsonIgnore]
    public ClassAccessRightsFlags? AccessRights => Sync(GetAccessRightsAsync);

    /// <inheritdoc cref="AccessRights"/>
    /// <param name="token">Cancels the request.</param>
    public async Task<ClassAccessRightsFlags?> GetAccessRightsAsync(CancellationToken token = default)
        => _accessRights ??= (await Module.Service.GetAccessRights(Item.Id, token).ConfigureAwait(false))?.AccessRights;

    /// <summary>Starts a query for objects of the class.</summary>
    public ObjectQuery CreateQuery() => new(Module, this);

    /// <summary>Starts a new object of the class; set its values, then call <see cref="NewWorkViewObject.CreateAsync"/>.</summary>
    public NewWorkViewObject CreateObject() => new(Module, this);

    /// <summary>Gets an object of this class by key, with its values typed by the class's attributes.</summary>
    /// <param name="key">The object key.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The object, or <see langword="null"/> if it does not exist or the user cannot see it.</returns>
    public Task<WorkViewObject?> GetObjectAsync(string key, CancellationToken token = default)
        => Module.GetObjectAsync(key, this, token);

    /// <inheritdoc cref="GetObjectAsync"/>
    public WorkViewObject? GetObject(string key) => Sync(ct => GetObjectAsync(key, ct));

    /// <summary>
    /// Turns an attribute name, id or data address into a data address on this class. A dotted path such as
    /// <c>Customer.Name</c> or <c>1001.2001</c> follows relations.
    /// </summary>
    internal async Task<ResolvedAddress> ResolveAsync(string target, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        var own = await GetAttributesAsync(token).ConfigureAwait(false);
        if (own.FirstOrDefault(a => a.Matches(target)) is { } direct)
            return new(direct.DataAddress, direct);

        var parts = target.Split('.');
        if (parts.Length > 1)
        {
            Class? current = this;
            var address = new List<string>(parts.Length);
            Attribute? attribute = null;
            for (int i = 0; i < parts.Length && current is not null; i++)
            {
                var attributes = await current.GetAttributesAsync(token).ConfigureAwait(false);
                attribute = attributes.FirstOrDefault(a => a.Matches(parts[i]));
                if (attribute is null)
                    break;
                address.Add(attribute.DataAddress);
                current = i < parts.Length - 1 ? await attribute.GetRelatedClassAsync(token).ConfigureAwait(false) : null;
            }
            if (attribute is not null && address.Count == parts.Length)
                return new(string.Join('.', address), attribute);
        }

        if (ResolvedAddress.IsAddress(target))
            return new(target, null);
        throw new ArgumentException($"WorkView class '{Name}' has no attribute '{target}'.", nameof(target));
    }

    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);

}

/// <summary>An attribute's data address, and the attribute when it is known.</summary>
internal readonly record struct ResolvedAddress(string Address, Attribute? Attribute)
{
    public static bool IsAddress(string value)
        => value.Split('.').All(p => p.Length > 0 && p.All(char.IsAsciiDigit));
}
