using System.Globalization;

namespace HyRest.OnBase.Administration;

/// <summary>Narrows a search of the configuration change log. Every property is optional.</summary>
public sealed record ChangeEventFilter
{
    /// <summary>The format OnBase uses for change log times.</summary>
    public const string DateFormat = "yyyy-MM-dd HH:mm:ss.fff";

    /// <summary>Only changes made before this time.</summary>
    public DateTime? Before { get; init; }

    /// <summary>Only changes made after this time.</summary>
    public DateTime? After { get; init; }

    /// <summary>Only changes made by the user with this id.</summary>
    public string? AuthorId { get; init; }

    /// <summary>Only changes to this item type number. <see cref="OnBaseAdministration.GetChangeItemTypesAsync"/> lists them.</summary>
    public string? ItemType { get; init; }

    /// <summary>Only changes to items with this name.</summary>
    public string? ItemName { get; init; }

    /// <summary>Only changes to the item with this id.</summary>
    public string? ItemId { get; init; }

    /// <summary>Only creates, updates or deletes.</summary>
    public ChangeType? ChangeType { get; init; }

    internal static string? Format(DateTime? time) => time?.ToString(DateFormat, CultureInfo.InvariantCulture);
}
