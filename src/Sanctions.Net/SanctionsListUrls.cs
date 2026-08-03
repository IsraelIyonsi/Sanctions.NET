namespace Sanctions.Net;

/// <summary>Default download URLs for the supported public sanctions lists.</summary>
public static class SanctionsListUrls
{
    /// <summary>OFAC Specially Designated Nationals list (CSV).</summary>
    public const string OfacSdn = "https://www.treasury.gov/ofac/downloads/sdn.csv";

    /// <summary>OFAC Consolidated non-SDN list, primary names file (CSV).</summary>
    public const string OfacConsolidated = "https://www.treasury.gov/ofac/downloads/consolidated/cons_prim.csv";

    /// <summary>UN Security Council Consolidated List (XML).</summary>
    public const string UnConsolidated = "https://scsanctions.un.org/resources/xml/en/consolidated.xml";

    /// <summary>
    /// EU Consolidated Financial Sanctions List (XML) using the public shared token.
    /// Organisations registered with DG FISMA should override this with their own token
    /// via <see cref="ScreeningOptions.EuConsolidatedUrl"/>.
    /// </summary>
    public const string EuConsolidated = "https://webgate.ec.europa.eu/fsd/fsf/public/files/xmlFullSanctionsList_1_1/content?token=dG9rZW4tMjAxNw";
}
