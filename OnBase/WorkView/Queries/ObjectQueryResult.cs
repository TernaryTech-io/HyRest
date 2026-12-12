using System.Text.Json.Serialization;

namespace HyRest.OnBase.WorkView;

/// <summary>The objects a query or filter returned, with the columns it asked for.</summary>
public sealed class ObjectQueryResult
{
    internal ObjectQueryResult(Class? cls, IReadOnlyList<QueryColumn> columns, IReadOnlyList<WorkViewObject> objects, bool allowDirectCreate)
    {
        Class = cls;
        Columns = columns;
        Objects = objects;
        AllowDirectCreate = allowDirectCreate;
    }

    internal static async Task<ObjectQueryResult> CreateAsync(OnBaseWorkView module, Class? cls, IReadOnlyList<QueryColumn> columns,
        FilterResultCollectionModel? model, CancellationToken token)
    {
        var known = columns.GroupBy(c => c.DataAddress).ToDictionary(g => g.Key, g => g.First().Attribute);
        var objects = new List<WorkViewObject>();
        foreach (var result in model?.Results ?? [])
            objects.Add(await WorkViewObject.FromModelAsync(module, cls, result, known, token).ConfigureAwait(false));
        return new ObjectQueryResult(cls, columns, objects, model?.AllowDirectCreate ?? false);
    }

    /// <summary>The class queried, or <see langword="null"/> when it is not known.</summary>
    [JsonIgnore]
    public Class? Class { get; }

    /// <summary>The columns each object holds values for.</summary>
    public IReadOnlyList<QueryColumn> Columns { get; }

    /// <summary>The objects. Each holds only the query's columns; <see cref="WorkViewObject.ReloadAsync"/> reads the rest.</summary>
    public IReadOnlyList<WorkViewObject> Objects { get; }

    /// <summary>Whether the user may create objects from these results (the WorkView client's Create button).</summary>
    public bool AllowDirectCreate { get; }
}

/// <summary>A column of a query or filter.</summary>
/// <param name="DataAddress">The attribute's data address; dotted when it goes through relations.</param>
/// <param name="Heading">The heading the filter shows, or <see langword="null"/> for a query.</param>
/// <param name="Attribute">The attribute, or <see langword="null"/> when it is not known.</param>
public sealed record QueryColumn(string DataAddress, string? Heading, [property: JsonIgnore] Attribute? Attribute)
{
    /// <summary>The heading, or the attribute name, or the data address.</summary>
    public string Title => Heading ?? Attribute?.Name ?? DataAddress;
}
