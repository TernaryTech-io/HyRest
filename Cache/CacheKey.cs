namespace HyRest.Cache;

/// <summary>The key an item is cached under: an optional prefix, the item's type and its id or name.</summary>
public readonly record struct CacheKey(string? Prefix, string TypeOf, string IdOf)
{
    /// <inheritdoc />
    public override string ToString()
        => Prefix is null ? $"{TypeOf}-{IdOf}" : $"{Prefix}-{TypeOf}-{IdOf}";

    /// <summary>The key for <typeparamref name="T"/> with the given id or name.</summary>
    public static CacheKey Create<T>(string idOrName, string? prefix = null)
        => new(prefix, typeof(T).Name, idOrName);

    /// <summary>The key for <paramref name="type"/> with the given id or name.</summary>
    public static CacheKey Create(string idOrName, Type type, string? prefix = null)
        => new(prefix, type.Name, idOrName);
}
