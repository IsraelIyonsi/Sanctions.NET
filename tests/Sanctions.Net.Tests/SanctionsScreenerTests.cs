using Sanctions.Net.Matching;

namespace Sanctions.Net.Tests;

public class SanctionsScreenerTests
{
    private static Task<SanctionsScreener> CreateOfflineScreenerAsync(ScreeningOptions? options = null)
        => SanctionsScreener.CreateFromFilesAsync(
            new Dictionary<ListSource, string>
            {
                [ListSource.OfacSdn] = TestFixtures.PathOf(TestFixtures.OfacSdnSample),
                [ListSource.UnConsolidated] = TestFixtures.PathOf(TestFixtures.UnConsolidatedSample),
                [ListSource.EuConsolidated] = TestFixtures.PathOf(TestFixtures.EuConsolidatedSample),
            },
            options);

    [Fact]
    public async Task CreateFromFilesAsync_surfaces_parse_reports_per_source()
    {
        using var screener = await CreateOfflineScreenerAsync();

        Assert.Equal(3, screener.ParseReports.Count);
        Assert.Equal(2, screener.ParseReports[ListSource.OfacSdn].SkippedCount);
        Assert.Equal(2, screener.ParseReports[ListSource.UnConsolidated].SkippedCount);
        Assert.Equal(1, screener.ParseReports[ListSource.EuConsolidated].SkippedCount);
    }

    [Fact]
    public async Task Screen_matches_a_reordered_name_through_an_alias_at_full_score()
    {
        using var screener = await CreateOfflineScreenerAsync();

        var result = screener.Screen("Ayman al-Zawahiri");

        Assert.True(result.IsMatch);
        var ofacMatch = result.Matches.Single(m => m.ListEntryId == "2676");
        Assert.Equal(ScreeningDefaults.MaxScore, ofacMatch.Score);
        Assert.Equal(ListSource.OfacSdn, ofacMatch.ListSource);
        Assert.Equal(EntityType.Individual, ofacMatch.EntityType);
        Assert.Contains("ABU AL-MU'IZ", ofacMatch.Aliases);
    }

    [Theory]
    [InlineData("Jose Luis Nunez Santana", "6749")]
    [InlineData("José Luis NUÑEZ SANTANA", "6749")]
    [InlineData("NUÑEZ SANTANA, José Luis", "6749")]
    [InlineData("The Base", "QDe.004")]
    [InlineData("ROSOBORONEXPORT JSC", "EU.34.56")]
    [InlineData("rosoboroneksport oao", "EU.34.56")]
    [InlineData("O'Brien Shipping Ltd", "16123")]
    [InlineData("HERMANN", "7412")]
    [InlineData("أيمن محمد ربيع الظواهري", "QDi.006")]
    public async Task Screen_matches_diacritics_aliases_and_non_latin_variants(string query, string expectedId)
    {
        using var screener = await CreateOfflineScreenerAsync();

        var result = screener.Screen(query);

        Assert.True(result.IsMatch);
        Assert.Contains(result.Matches, m => m.ListEntryId == expectedId && m.Score == ScreeningDefaults.MaxScore);
    }

    [Fact]
    public async Task Screen_reports_the_specific_name_variant_that_matched()
    {
        using var screener = await CreateOfflineScreenerAsync();

        var match = screener.Screen("The Base").Matches.Single(m => m.ListEntryId == "QDe.004");

        Assert.Equal("The Base", match.MatchedName);
    }

    [Fact]
    public async Task Screen_scores_close_misspellings_between_threshold_and_full_score()
    {
        using var screener = await CreateOfflineScreenerAsync();

        var result = screener.Screen("Ayman al-Zawahiry");
        var match = result.Matches.Single(m => m.ListEntryId == "2676");

        Assert.InRange(match.Score, ScreeningDefaults.DefaultThreshold, ScreeningDefaults.MaxScore - double.Epsilon);
    }

    [Fact]
    public async Task Screen_orders_matches_by_score_descending()
    {
        using var screener = await CreateOfflineScreenerAsync();

        var result = screener.Screen("Ayman al-Zawahiri");

        Assert.True(result.Matches.Count >= 2);
        Assert.Equal(result.Matches.OrderByDescending(m => m.Score).Select(m => m.Score), result.Matches.Select(m => m.Score));
    }

    [Theory]
    [InlineData("John Doe")]
    [InlineData("Completely Unrelated Name")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    public async Task Screen_returns_no_match_for_unrelated_or_empty_queries(string query)
    {
        using var screener = await CreateOfflineScreenerAsync();

        var result = screener.Screen(query);

        Assert.False(result.IsMatch);
        Assert.Empty(result.Matches);
    }

    [Fact]
    public async Task Screen_handles_very_long_names_without_throwing()
    {
        using var screener = await CreateOfflineScreenerAsync();
        var longName = string.Join(" ", Enumerable.Repeat("Wolfeschlegelsteinhausenbergerdorff", 60));

        var result = screener.Screen(longName);

        Assert.False(result.IsMatch);
    }

    [Fact]
    public async Task Custom_threshold_filters_out_fuzzy_matches()
    {
        using var screener = await CreateOfflineScreenerAsync(new ScreeningOptions { Threshold = ScreeningDefaults.MaxScore });

        var result = screener.Screen("Ayman al-Zawahiry");

        Assert.False(result.IsMatch);
    }

    [Fact]
    public async Task Exact_only_matcher_configuration_misses_reordered_names()
    {
        var exactOnly = new ScreeningOptions { Matchers = [new ExactNormalizedMatcher()] };
        using var exactScreener = await CreateOfflineScreenerAsync(exactOnly);
        using var defaultScreener = await CreateOfflineScreenerAsync();

        Assert.False(exactScreener.Screen("Ayman Zawahiri").IsMatch);
        Assert.True(defaultScreener.Screen("Ayman Zawahiri").IsMatch);
    }

    [Fact]
    public async Task UpdateAsync_picks_up_changes_to_the_underlying_files()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"sanctions-net-{Guid.NewGuid():N}.csv");
        const string originalRow = "1001,\"DOE, John\",\"individual\",\"TEST\",-0- ,-0- ,-0- ,-0- ,-0- ,-0- ,-0- ,-0-";
        const string addedRow = "1002,\"ROE, Jane\",\"individual\",\"TEST\",-0- ,-0- ,-0- ,-0- ,-0- ,-0- ,-0- ,-0-";

        try
        {
            await File.WriteAllLinesAsync(tempPath, [originalRow]);
            using var screener = await SanctionsScreener.CreateFromFilesAsync(
                new Dictionary<ListSource, string> { [ListSource.OfacSdn] = tempPath });

            Assert.True(screener.Screen("John Doe").IsMatch);
            Assert.False(screener.Screen("Jane Roe").IsMatch);

            await File.WriteAllLinesAsync(tempPath, [originalRow, addedRow]);
            await screener.UpdateAsync();

            Assert.True(screener.Screen("Jane Roe").IsMatch);
            Assert.Equal(2, screener.ParseReports[ListSource.OfacSdn].ParsedCount);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    [Fact]
    public async Task CreateAsync_downloads_every_enabled_source_and_screens_across_them()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacSdn, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample))
            .Map(SanctionsListUrls.OfacSdnAlt, TestFixtures.ReadBytes(TestFixtures.OfacAltSample))
            .Map(SanctionsListUrls.UnConsolidated, TestFixtures.ReadBytes(TestFixtures.UnConsolidatedSample))
            .Map(SanctionsListUrls.EuConsolidated, TestFixtures.ReadBytes(TestFixtures.EuConsolidatedSample));
        using var httpClient = new HttpClient(handler);
        var options = new ScreeningOptions
        {
            HttpClient = httpClient,
            Sources = [ListSource.OfacSdn, ListSource.UnConsolidated, ListSource.EuConsolidated],
        };

        using var screener = await SanctionsScreener.CreateAsync(options);

        Assert.Equal(3, screener.ParseReports.Count);
        Assert.True(screener.Screen("Aisha Muammar QADHAFI").IsMatch);
        Assert.Contains(SanctionsListUrls.OfacSdn, handler.RequestedUrls);
        Assert.Contains(SanctionsListUrls.UnConsolidated, handler.RequestedUrls);
        Assert.Contains(SanctionsListUrls.EuConsolidated, handler.RequestedUrls);
    }

    [Fact]
    public async Task CreateAsync_defaults_to_all_four_sources()
    {
        var sample = TestFixtures.ReadBytes(TestFixtures.OfacSdnSample);
        var altSample = TestFixtures.ReadBytes(TestFixtures.OfacAltSample);
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacSdn, sample)
            .Map(SanctionsListUrls.OfacSdnAlt, altSample)
            .Map(SanctionsListUrls.OfacConsolidated, sample)
            .Map(SanctionsListUrls.OfacConsolidatedAlt, altSample)
            .Map(SanctionsListUrls.UnConsolidated, TestFixtures.ReadBytes(TestFixtures.UnConsolidatedSample))
            .Map(SanctionsListUrls.EuConsolidated, TestFixtures.ReadBytes(TestFixtures.EuConsolidatedSample));
        using var httpClient = new HttpClient(handler);

        using var screener = await SanctionsScreener.CreateAsync(new ScreeningOptions { HttpClient = httpClient });

        Assert.Equal(4, screener.ParseReports.Count);
    }

    [Fact]
    public async Task UpdateAsync_refreshes_downloaded_lists()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacSdn, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample))
            .Map(SanctionsListUrls.OfacSdnAlt, TestFixtures.ReadBytes(TestFixtures.OfacAltSample));
        using var httpClient = new HttpClient(handler);
        var options = new ScreeningOptions { HttpClient = httpClient, Sources = [ListSource.OfacSdn] };

        using var screener = await SanctionsScreener.CreateAsync(options);
        await screener.UpdateAsync();

        Assert.Equal(2, handler.RequestedUrls.Count(url => url == SanctionsListUrls.OfacSdn));
    }

    [Fact]
    public async Task Construction_rejects_an_empty_matcher_set()
    {
        var options = new ScreeningOptions { Matchers = [] };

        await Assert.ThrowsAsync<ArgumentException>(() => CreateOfflineScreenerAsync(options));
    }

    [Fact]
    public async Task Construction_rejects_null_matchers()
    {
        var options = new ScreeningOptions { Matchers = null! };

        await Assert.ThrowsAsync<ArgumentNullException>(() => CreateOfflineScreenerAsync(options));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(100.1)]
    [InlineData(1000)]
    public async Task Construction_rejects_thresholds_outside_the_score_range(double threshold)
    {
        var options = new ScreeningOptions { Threshold = threshold };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => CreateOfflineScreenerAsync(options));
    }

    [Theory]
    [InlineData(ScreeningDefaults.MinScore)]
    [InlineData(ScreeningDefaults.MaxScore)]
    public async Task Construction_accepts_boundary_thresholds(double threshold)
    {
        using var screener = await CreateOfflineScreenerAsync(new ScreeningOptions { Threshold = threshold });

        Assert.NotNull(screener);
    }

    [Fact]
    public async Task CreateAsync_rejects_an_empty_source_set()
    {
        using var httpClient = new HttpClient(new FakeHttpMessageHandler());
        var options = new ScreeningOptions { HttpClient = httpClient, Sources = [] };

        await Assert.ThrowsAsync<ArgumentException>(() => SanctionsScreener.CreateAsync(options));
    }

    [Fact]
    public async Task CreateFromFilesAsync_rejects_an_empty_file_set()
        => await Assert.ThrowsAsync<ArgumentException>(
            () => SanctionsScreener.CreateFromFilesAsync(new Dictionary<ListSource, string>()));

    [Fact]
    public async Task CreateFromFilesAsync_refuses_a_file_that_parses_to_zero_entities()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"sanctions-net-empty-{Guid.NewGuid():N}.csv");

        try
        {
            await File.WriteAllLinesAsync(tempPath, ["garbage row", "another,short"]);

            var exception = await Assert.ThrowsAsync<Sanctions.Net.Providers.EmptySanctionsListException>(
                () => SanctionsScreener.CreateFromFilesAsync(
                    new Dictionary<ListSource, string> { [ListSource.OfacSdn] = tempPath }));

            Assert.Equal(ListSource.OfacSdn, exception.List);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    [Fact]
    public async Task Screener_is_immune_to_later_mutation_of_the_matcher_list()
    {
        var matchers = new List<Sanctions.Net.Matching.INameMatcher> { new ExactNormalizedMatcher() };
        using var screener = await CreateOfflineScreenerAsync(new ScreeningOptions { Matchers = matchers });

        matchers.Clear();

        Assert.True(screener.Screen("HERMANN").IsMatch);
    }

    [Fact]
    public async Task UpdateAsync_throws_after_dispose()
    {
        var screener = await CreateOfflineScreenerAsync();
        screener.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => screener.UpdateAsync());
    }

    [Fact]
    public async Task Screen_matches_an_alt_only_alias_end_to_end_at_full_score()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacSdn, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample))
            .Map(SanctionsListUrls.OfacSdnAlt, TestFixtures.ReadBytes(TestFixtures.OfacAltSample));
        using var httpClient = new HttpClient(handler);
        var options = new ScreeningOptions { HttpClient = httpClient, Sources = [ListSource.OfacSdn] };

        using var screener = await SanctionsScreener.CreateAsync(options);

        var result = screener.Screen("ANGLO CARIBBEAN COMPANY");

        Assert.True(result.IsMatch);
        var match = result.Matches.Single(m => m.ListEntryId == "173");
        Assert.Equal(ScreeningDefaults.MaxScore, match.Score);
        Assert.Equal("ANGLO CARIBBEAN COMPANY", match.MatchedName);
        Assert.Contains("ANGLO CARIBBEAN COMPANY", match.Aliases);
    }

    [Fact]
    public async Task Screen_stays_correct_while_the_index_is_refreshed_concurrently()
    {
        using var screener = await CreateOfflineScreenerAsync();
        using var cancellation = new CancellationTokenSource();

        var refresher = Task.Run(async () =>
        {
            for (var i = 0; i < 25; i++)
            {
                await screener.UpdateAsync();
            }

            cancellation.Cancel();
        });

        var screeners = Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            while (!cancellation.IsCancellationRequested)
            {
                var result = screener.Screen("Ayman al-Zawahiri");

                Assert.Contains(result.Matches, m => m.ListEntryId == "2676" && m.Score == ScreeningDefaults.MaxScore);
            }
        })).ToArray();

        await refresher;
        await Task.WhenAll(screeners);
    }
}
