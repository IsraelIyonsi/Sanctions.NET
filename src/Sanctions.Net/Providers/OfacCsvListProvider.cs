using Sanctions.Net.Parsing;

namespace Sanctions.Net.Providers;

/// <summary>
/// Shared behaviour for the OFAC CSV lists: downloads the primary names file and the
/// alternate names file, then joins alternate names onto entities by entity number.
/// </summary>
public abstract class OfacCsvListProvider : HttpSanctionsListProvider
{
    private readonly OfacAltCsvParser _altParser = new();

    /// <summary>Wires the provider to the primary and alternate names feed URLs.</summary>
    protected OfacCsvListProvider(HttpClient httpClient, ListSource source, string url, string altUrl)
        : base(httpClient, source, url, new OfacCsvParser())
    {
        AltUrl = altUrl;
    }

    /// <summary>The alternate names (ALT) feed URL this provider downloads from.</summary>
    public string AltUrl { get; }

    /// <inheritdoc />
    public override async Task<SanctionsList> LoadAsync(CancellationToken cancellationToken = default)
    {
        using var primaryFeed = await DownloadAsync(Url, cancellationToken).ConfigureAwait(false);
        using var altFeed = await DownloadAsync(AltUrl, cancellationToken).ConfigureAwait(false);

        var list = ParseFeed(primaryFeed);
        var altNames = _altParser.Parse(altFeed);
        var merged = MergeAltNames(list, altNames);
        EnsureNotEmpty(merged);

        return merged;
    }

    private static SanctionsList MergeAltNames(SanctionsList list, OfacAltParseResult altNames)
    {
        var entities = list.Entities
            .Select(entity => WithMergedAliases(entity, altNames))
            .ToArray();

        var report = new ParseReport(list.Report.ParsedCount, list.Report.SkippedCount + altNames.SkippedCount);

        return list with { Entities = entities, Report = report };
    }

    private static SanctionedEntity WithMergedAliases(SanctionedEntity entity, OfacAltParseResult altNames)
    {
        if (!altNames.AliasesByEntityNumber.TryGetValue(entity.ListEntryId, out var names))
        {
            return entity;
        }

        var merged = new List<string>(entity.Aliases);
        var seen = new HashSet<string>(entity.Aliases, StringComparer.Ordinal);

        foreach (var name in names)
        {
            if (seen.Add(name))
            {
                merged.Add(name);
            }
        }

        return merged.Count == entity.Aliases.Count ? entity : entity with { Aliases = merged };
    }
}
