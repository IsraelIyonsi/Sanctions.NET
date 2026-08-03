using Sanctions.Net.Matching;
using Sanctions.Net.Normalization;
using Sanctions.Net.Providers;

namespace Sanctions.Net;

/// <summary>Screens names against the configured sanctions lists.</summary>
public sealed class SanctionsScreener : IDisposable
{
    private const int FileBufferSize = 81920;

    private readonly INameMatcher[] _matchers;
    private readonly double _threshold;
    private readonly Func<CancellationToken, Task<IReadOnlyList<SanctionsList>>> _loader;
    private readonly HttpClient? _ownedHttpClient;
    private volatile ScreeningIndex _index;
    private bool _disposed;

    private SanctionsScreener(
        ScreeningOptions options,
        Func<CancellationToken, Task<IReadOnlyList<SanctionsList>>> loader,
        HttpClient? ownedHttpClient,
        IReadOnlyList<SanctionsList> lists)
    {
        _matchers = options.Matchers.ToArray();
        _threshold = options.Threshold;
        _loader = loader;
        _ownedHttpClient = ownedHttpClient;
        _index = ScreeningIndex.Build(lists);
    }

    /// <summary>How many rows parsed and skipped per loaded list.</summary>
    public IReadOnlyDictionary<ListSource, ParseReport> ParseReports => _index.ParseReports;

    /// <summary>Downloads the configured lists and builds a screener over them.</summary>
    public static async Task<SanctionsScreener> CreateAsync(ScreeningOptions? options = null, CancellationToken cancellationToken = default)
    {
        var effectiveOptions = options ?? new ScreeningOptions();
        ValidateOptions(effectiveOptions);

        if (effectiveOptions.Sources is not { Count: > 0 })
        {
            throw new ArgumentException("At least one list source is required to screen.", nameof(ScreeningOptions.Sources));
        }

        var ownedHttpClient = effectiveOptions.HttpClient is null ? new HttpClient() : null;
        var httpClient = effectiveOptions.HttpClient ?? ownedHttpClient!;

        async Task<IReadOnlyList<SanctionsList>> LoadAllAsync(CancellationToken ct)
            => await Task.WhenAll(effectiveOptions.Sources
                .Select(source => SanctionsListProviderFactory.Create(source, httpClient, effectiveOptions).LoadAsync(ct))).ConfigureAwait(false);

        try
        {
            var lists = await LoadAllAsync(cancellationToken).ConfigureAwait(false);

            return new SanctionsScreener(effectiveOptions, LoadAllAsync, ownedHttpClient, lists);
        }
        catch
        {
            ownedHttpClient?.Dispose();
            throw;
        }
    }

    /// <summary>Builds a screener from local list files for offline or air-gapped use.</summary>
    public static async Task<SanctionsScreener> CreateFromFilesAsync(
        IReadOnlyDictionary<ListSource, string> files,
        ScreeningOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);

        if (files.Count == 0)
        {
            throw new ArgumentException("At least one list file is required to screen.", nameof(files));
        }

        var effectiveOptions = options ?? new ScreeningOptions();
        ValidateOptions(effectiveOptions);

        async Task<IReadOnlyList<SanctionsList>> LoadAllAsync(CancellationToken ct)
            => await Task.WhenAll(files.Select(file => ParseFileAsync(file.Key, file.Value, ct))).ConfigureAwait(false);

        var parsed = await LoadAllAsync(cancellationToken).ConfigureAwait(false);

        return new SanctionsScreener(effectiveOptions, LoadAllAsync, ownedHttpClient: null, parsed);
    }

    /// <summary>Reloads every list from its original source and swaps the index atomically.</summary>
    public async Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var lists = await _loader(cancellationToken).ConfigureAwait(false);

        _index = ScreeningIndex.Build(lists);
    }

    /// <summary>Screens a person or entity name and returns matches at or above the threshold.</summary>
    public ScreeningResult Screen(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var query = NormalizedName.Create(name);

        if (query.IsEmpty)
        {
            return new ScreeningResult(name, []);
        }

        var matches = new List<ScreeningMatch>();

        foreach (var candidate in _index.Candidates)
        {
            var (score, matchedName) = BestScore(query, candidate);

            if (score >= _threshold)
            {
                matches.Add(new ScreeningMatch(
                    candidate.Entity.Source,
                    matchedName,
                    score,
                    candidate.Entity.Type,
                    candidate.Entity.ListEntryId,
                    candidate.Entity.Aliases));
            }
        }

        var ordered = matches
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.ListSource)
            .ThenBy(match => match.ListEntryId, StringComparer.Ordinal)
            .ToArray();

        return new ScreeningResult(name, ordered);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _ownedHttpClient?.Dispose();
        GC.SuppressFinalize(this);
    }

    private static void ValidateOptions(ScreeningOptions options)
    {
        if (options.Matchers is null)
        {
            throw new ArgumentNullException(nameof(ScreeningOptions.Matchers), "Matchers must not be null.");
        }

        if (options.Matchers.Count == 0)
        {
            throw new ArgumentException("At least one matcher is required to screen.", nameof(ScreeningOptions.Matchers));
        }

        if (options.Threshold is < ScreeningDefaults.MinScore or > ScreeningDefaults.MaxScore)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ScreeningOptions.Threshold),
                options.Threshold,
                $"Threshold must be between {ScreeningDefaults.MinScore} and {ScreeningDefaults.MaxScore}.");
        }
    }

    private (double Score, string MatchedName) BestScore(NormalizedName query, ScreeningCandidate candidate)
    {
        var bestScore = ScreeningDefaults.MinScore;
        var bestName = candidate.Entity.PrimaryName;

        foreach (var candidateName in candidate.Names)
        {
            foreach (var matcher in _matchers)
            {
                var score = matcher.Score(query, candidateName);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestName = candidateName.Original;

                    if (bestScore >= ScreeningDefaults.MaxScore)
                    {
                        return (bestScore, bestName);
                    }
                }
            }
        }

        return (bestScore, bestName);
    }

    private static async Task<SanctionsList> ParseFileAsync(ListSource source, string path, CancellationToken cancellationToken)
    {
        var buffer = new MemoryStream();

        var fileStream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            FileBufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        await using (fileStream.ConfigureAwait(false))
        {
            await fileStream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        }

        buffer.Position = 0;
        var list = SanctionsListProviderFactory.CreateParser(source).Parse(buffer, source);

        return list.Entities.Count == 0
            ? throw new EmptySanctionsListException(source, path)
            : list;
    }

    private sealed record ScreeningCandidate(SanctionedEntity Entity, NormalizedName[] Names);

    private sealed class ScreeningIndex
    {
        private ScreeningIndex(IReadOnlyList<ScreeningCandidate> candidates, IReadOnlyDictionary<ListSource, ParseReport> parseReports)
        {
            Candidates = candidates;
            ParseReports = parseReports;
        }

        internal IReadOnlyList<ScreeningCandidate> Candidates { get; }

        internal IReadOnlyDictionary<ListSource, ParseReport> ParseReports { get; }

        internal static ScreeningIndex Build(IReadOnlyList<SanctionsList> lists)
        {
            var candidates = lists
                .SelectMany(list => list.Entities)
                .Select(entity => new ScreeningCandidate(
                    entity,
                    entity.AllNames.Select(NormalizedName.Create).ToArray()))
                .ToArray();

            var reports = lists.ToDictionary(list => list.Source, list => list.Report);

            return new ScreeningIndex(candidates, reports);
        }
    }
}
