namespace Sanctions.Net.Tests;

public static class TestFixtures
{
    public const string OfacSdnSample = "ofac_sdn_sample.csv";
    public const string OfacAltSample = "ofac_alt_sample.csv";
    public const string UnConsolidatedSample = "un_consolidated_sample.xml";
    public const string EuConsolidatedSample = "eu_consolidated_sample.xml";

    public static string PathOf(string fixtureName)
        => Path.Combine(AppContext.BaseDirectory, "fixtures", fixtureName);

    public static FileStream OpenRead(string fixtureName)
        => File.OpenRead(PathOf(fixtureName));

    public static byte[] ReadBytes(string fixtureName)
        => File.ReadAllBytes(PathOf(fixtureName));
}
