using System.Net;
using Sanctions.Net.Providers;

namespace Sanctions.Net.Tests.Providers;

public class SanctionsListProviderTests
{
    private static FakeHttpMessageHandler OfacSdnHandler()
        => new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacSdn, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample))
            .Map(SanctionsListUrls.OfacSdnAlt, TestFixtures.ReadBytes(TestFixtures.OfacAltSample));

    [Fact]
    public async Task OfacSdnProvider_downloads_primary_and_alt_files_from_the_default_urls()
    {
        var handler = OfacSdnHandler();
        using var httpClient = new HttpClient(handler);

        var list = await new OfacSdnProvider(httpClient).LoadAsync();

        Assert.Equal([SanctionsListUrls.OfacSdn, SanctionsListUrls.OfacSdnAlt], handler.RequestedUrls);
        Assert.Equal(ListSource.OfacSdn, list.Source);
        Assert.Equal(10, list.Entities.Count);
    }

    [Fact]
    public async Task OfacSdnProvider_joins_alt_names_onto_entities_without_remarks_aliases()
    {
        using var httpClient = new HttpClient(OfacSdnHandler());

        var list = await new OfacSdnProvider(httpClient).LoadAsync();
        var angloCaribbean = list.Entities.Single(e => e.ListEntryId == "173");

        Assert.Equal(new[] { "ANGLO CARIBBEAN COMPANY" }, angloCaribbean.Aliases);
    }

    [Fact]
    public async Task OfacSdnProvider_merges_alt_names_with_remarks_aliases_and_deduplicates()
    {
        using var httpClient = new HttpClient(OfacSdnHandler());

        var list = await new OfacSdnProvider(httpClient).LoadAsync();
        var aerocaribbean = list.Entities.Single(e => e.ListEntryId == "36");
        var zawahiri = list.Entities.Single(e => e.ListEntryId == "2676");

        Assert.Equal(new[] { "AERO-CARIBBEAN", "EMPRESA AEROCARIBBEAN" }, aerocaribbean.Aliases);
        Assert.Equal(
            new[] { "ABU MUHAMMAD", "ABU AL-MU'IZ", "THE DOCTOR", "AL ZAWAHIRI, Ayman", "ABDEL MUAZ" },
            zawahiri.Aliases);
    }

    [Fact]
    public async Task OfacSdnProvider_counts_skipped_alt_rows_in_the_parse_report()
    {
        using var httpClient = new HttpClient(OfacSdnHandler());

        var list = await new OfacSdnProvider(httpClient).LoadAsync();

        Assert.Equal(10, list.Report.ParsedCount);
        Assert.Equal(5, list.Report.SkippedCount);
    }

    [Fact]
    public async Task OfacSdnProvider_ignores_alt_rows_for_unknown_entity_numbers()
    {
        using var httpClient = new HttpClient(OfacSdnHandler());

        var list = await new OfacSdnProvider(httpClient).LoadAsync();

        Assert.DoesNotContain(list.Entities, e => e.Aliases.Contains("GHOST ENTRY"));
    }

    [Fact]
    public async Task OfacConsolidatedProvider_uses_the_consolidated_urls_and_source()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacConsolidated, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample))
            .Map(SanctionsListUrls.OfacConsolidatedAlt, TestFixtures.ReadBytes(TestFixtures.OfacAltSample));
        using var httpClient = new HttpClient(handler);

        var list = await new OfacConsolidatedProvider(httpClient).LoadAsync();

        Assert.Equal([SanctionsListUrls.OfacConsolidated, SanctionsListUrls.OfacConsolidatedAlt], handler.RequestedUrls);
        Assert.Equal(ListSource.OfacConsolidated, list.Source);
        Assert.All(list.Entities, e => Assert.Equal(ListSource.OfacConsolidated, e.Source));
    }

    [Fact]
    public async Task UnConsolidatedProvider_downloads_and_parses_the_un_xml()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.UnConsolidated, TestFixtures.ReadBytes(TestFixtures.UnConsolidatedSample));
        using var httpClient = new HttpClient(handler);

        var list = await new UnConsolidatedProvider(httpClient).LoadAsync();

        Assert.Equal(ListSource.UnConsolidated, list.Source);
        Assert.Equal(5, list.Entities.Count);
    }

    [Fact]
    public async Task EuConsolidatedProvider_supports_a_pluggable_url()
    {
        const string customUrl = "https://example.org/eu-feed.xml?token=my-org-token";
        var handler = new FakeHttpMessageHandler()
            .Map(customUrl, TestFixtures.ReadBytes(TestFixtures.EuConsolidatedSample));
        using var httpClient = new HttpClient(handler);

        var list = await new EuConsolidatedProvider(httpClient, customUrl).LoadAsync();

        Assert.Equal([customUrl], handler.RequestedUrls);
        Assert.Equal(ListSource.EuConsolidated, list.Source);
        Assert.Equal(4, list.Entities.Count);
    }

    [Fact]
    public async Task Provider_sends_a_user_agent_because_the_ofac_service_rejects_anonymous_clients()
    {
        var handler = OfacSdnHandler();
        using var httpClient = new HttpClient(handler);

        await new OfacSdnProvider(httpClient).LoadAsync();

        Assert.All(handler.RequestedUserAgents, userAgent => Assert.Contains("Sanctions.NET", userAgent));
    }

    [Fact]
    public async Task Provider_respects_a_user_agent_already_configured_on_the_client()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.UnConsolidated, TestFixtures.ReadBytes(TestFixtures.UnConsolidatedSample));
        using var httpClient = new HttpClient(handler);
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("MyBank-Screening/2.0");

        await new UnConsolidatedProvider(httpClient).LoadAsync();

        Assert.All(handler.RequestedUserAgents, userAgent => Assert.DoesNotContain("Sanctions.NET", userAgent));
    }

    [Fact]
    public async Task Provider_wraps_http_failures_naming_the_list_and_url()
    {
        var handler = new FakeHttpMessageHandler()
            .MapFailure(SanctionsListUrls.UnConsolidated, HttpStatusCode.ServiceUnavailable);
        using var httpClient = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<SanctionsListDownloadException>(
            () => new UnConsolidatedProvider(httpClient).LoadAsync());

        Assert.Equal(ListSource.UnConsolidated, exception.List);
        Assert.Contains(SanctionsListUrls.UnConsolidated, exception.Message);
        Assert.Equal(SanctionsListUrls.UnConsolidated, exception.Url);
    }

    [Fact]
    public async Task Provider_failure_messages_do_not_leak_url_query_strings()
    {
        var handler = new FakeHttpMessageHandler()
            .MapFailure(SanctionsListUrls.EuConsolidated, HttpStatusCode.Forbidden);
        using var httpClient = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<SanctionsListDownloadException>(
            () => new EuConsolidatedProvider(httpClient).LoadAsync());

        Assert.DoesNotContain("token", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("?", exception.Message);
        Assert.Contains("https://webgate.ec.europa.eu/fsd/fsf/public/files/xmlFullSanctionsList_1_1/content", exception.Message);
        Assert.Contains("token", exception.Url);
    }

    [Fact]
    public async Task Provider_wraps_timeouts_as_download_failures()
    {
        var handler = new ThrowingHttpMessageHandler(new TaskCanceledException("simulated timeout"));
        using var httpClient = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<SanctionsListDownloadException>(
            () => new UnConsolidatedProvider(httpClient).LoadAsync());

        Assert.Equal(ListSource.UnConsolidated, exception.List);
        Assert.IsType<TaskCanceledException>(exception.InnerException);
    }

    [Fact]
    public async Task Provider_rethrows_caller_cancellation_unwrapped()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = new ThrowingHttpMessageHandler(new TaskCanceledException("cancelled"));
        using var httpClient = new HttpClient(handler);
        cancellation.Cancel();

        await Assert.ThrowsAsync<TaskCanceledException>(
            () => new UnConsolidatedProvider(httpClient).LoadAsync(cancellation.Token));
    }

    [Fact]
    public async Task Provider_wraps_malformed_xml_as_download_failure()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.UnConsolidated, "this is not xml"u8.ToArray());
        using var httpClient = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<SanctionsListDownloadException>(
            () => new UnConsolidatedProvider(httpClient).LoadAsync());

        Assert.Equal(ListSource.UnConsolidated, exception.List);
        Assert.IsType<System.Xml.XmlException>(exception.InnerException);
    }

    [Fact]
    public async Task Provider_rejects_feeds_that_declare_more_than_the_size_limit()
    {
        var content = new ByteArrayContent(TestFixtures.ReadBytes(TestFixtures.UnConsolidatedSample));
        content.Headers.ContentLength = HttpSanctionsListProvider.MaxFeedBytes + 1;
        var handler = new FakeHttpMessageHandler().Map(SanctionsListUrls.UnConsolidated, content);
        using var httpClient = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<SanctionsListDownloadException>(
            () => new UnConsolidatedProvider(httpClient).LoadAsync());

        Assert.Equal(ListSource.UnConsolidated, exception.List);
        Assert.Contains("limit", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Provider_refuses_to_return_an_empty_list()
    {
        const string emptyDocument = "<?xml version=\"1.0\"?><CONSOLIDATED_LIST><INDIVIDUALS></INDIVIDUALS><ENTITIES></ENTITIES></CONSOLIDATED_LIST>";
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.UnConsolidated, System.Text.Encoding.UTF8.GetBytes(emptyDocument));
        using var httpClient = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<EmptySanctionsListException>(
            () => new UnConsolidatedProvider(httpClient).LoadAsync());

        Assert.Equal(ListSource.UnConsolidated, exception.List);
        Assert.Contains(SanctionsListUrls.UnConsolidated, exception.Message);
    }

    [Theory]
    [InlineData(ListSource.OfacSdn, typeof(OfacSdnProvider))]
    [InlineData(ListSource.OfacConsolidated, typeof(OfacConsolidatedProvider))]
    [InlineData(ListSource.UnConsolidated, typeof(UnConsolidatedProvider))]
    [InlineData(ListSource.EuConsolidated, typeof(EuConsolidatedProvider))]
    public void Factory_creates_the_provider_for_each_source(ListSource source, Type expectedType)
    {
        using var httpClient = new HttpClient(new FakeHttpMessageHandler());

        var provider = SanctionsListProviderFactory.Create(source, httpClient, new ScreeningOptions());

        Assert.IsType(expectedType, provider);
        Assert.Equal(source, provider.Source);
    }

    [Fact]
    public async Task Factory_honours_url_overrides_from_options()
    {
        const string overrideUrl = "https://mirror.internal/sdn.csv";
        const string overrideAltUrl = "https://mirror.internal/alt.csv";
        var handler = new FakeHttpMessageHandler()
            .Map(overrideUrl, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample))
            .Map(overrideAltUrl, TestFixtures.ReadBytes(TestFixtures.OfacAltSample));
        using var httpClient = new HttpClient(handler);
        var options = new ScreeningOptions { OfacSdnUrl = overrideUrl, OfacSdnAltUrl = overrideAltUrl };

        var provider = SanctionsListProviderFactory.Create(ListSource.OfacSdn, httpClient, options);
        await provider.LoadAsync();

        Assert.Equal([overrideUrl, overrideAltUrl], handler.RequestedUrls);
    }
}
