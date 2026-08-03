namespace Sanctions.Net.Providers;

/// <summary>Loads one sanctions list from its feed.</summary>
public interface ISanctionsListProvider
{
    /// <summary>The list this provider serves.</summary>
    ListSource Source { get; }

    /// <summary>Downloads and parses the list.</summary>
    Task<SanctionsList> LoadAsync(CancellationToken cancellationToken = default);
}
