using System.Net;
using Sanctions.Net.Providers;

namespace Sanctions.Net.Tests.Providers;

public class SanctionsListProviderTests
{
    [Fact]
    public async Task OfacSdnProvider_downloads_from_the_default_url_and_parses()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacSdn, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample));
        using var httpClient = new HttpClient(handler);

        var list = await new OfacSdnProvider(httpClient).LoadAsync();

        Assert.Equal([SanctionsListUrls.OfacSdn], handler.RequestedUrls);
        Assert.Equal(ListSource.OfacSdn, list.Source);
        Assert.Equal(10, list.Entities.Count);
        Assert.Equal(2, list.Report.SkippedCount);
    }

    [Fact]
    public async Task OfacConsolidatedProvider_uses_the_consolidated_url_and_source()
    {
        var handler = new FakeHttpMessageHandler()
            .Map(SanctionsListUrls.OfacConsolidated, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample));
        using var httpClient = new HttpClient(handler);

        var list = await new OfacConsolidatedProvider(httpClient).LoadAsync();

        Assert.Equal([SanctionsListUrls.OfacConsolidated], handler.RequestedUrls);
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
    public async Task Provider_wraps_http_failures_in_a_download_exception_naming_the_source()
    {
        var handler = new FakeHttpMessageHandler()
            .MapFailure(SanctionsListUrls.UnConsolidated, HttpStatusCode.ServiceUnavailable);
        using var httpClient = new HttpClient(handler);

        var exception = await Assert.ThrowsAsync<SanctionsListDownloadException>(
            () => new UnConsolidatedProvider(httpClient).LoadAsync());

        Assert.Equal(ListSource.UnConsolidated, exception.Source);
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
        var handler = new FakeHttpMessageHandler()
            .Map(overrideUrl, TestFixtures.ReadBytes(TestFixtures.OfacSdnSample));
        using var httpClient = new HttpClient(handler);
        var options = new ScreeningOptions { OfacSdnUrl = overrideUrl };

        var provider = SanctionsListProviderFactory.Create(ListSource.OfacSdn, httpClient, options);
        await provider.LoadAsync();

        Assert.Equal([overrideUrl], handler.RequestedUrls);
    }
}
