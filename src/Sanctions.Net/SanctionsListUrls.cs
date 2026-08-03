namespace Sanctions.Net;

/// <summary>Default download URLs for the supported public sanctions lists.</summary>
public static class SanctionsListUrls
{
    /// <summary>OFAC Specially Designated Nationals list, primary names file (CSV), served by the Sanctions List Service.</summary>
    public const string OfacSdn = "https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/SDN.CSV";

    /// <summary>OFAC SDN alternate names file (ALT.CSV), joined onto SDN entries by entity number.</summary>
    public const string OfacSdnAlt = "https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/ALT.CSV";

    /// <summary>OFAC Consolidated non-SDN list, primary names file (CSV).</summary>
    public const string OfacConsolidated = "https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/CONS_PRIM.CSV";

    /// <summary>OFAC Consolidated alternate names file (CONS_ALT.CSV), joined onto consolidated entries by entity number.</summary>
    public const string OfacConsolidatedAlt = "https://sanctionslistservice.ofac.treas.gov/api/PublicationPreview/exports/CONS_ALT.CSV";

    /// <summary>UN Security Council Consolidated List (XML).</summary>
    public const string UnConsolidated = "https://scsanctions.un.org/resources/xml/en/consolidated.xml";

    /// <summary>
    /// EU Consolidated Financial Sanctions List (XML) using the DG FISMA public shared token.
    /// Organisations registered with DG FISMA can supply their own token
    /// via <see cref="ScreeningOptions.EuConsolidatedUrl"/>.
    /// </summary>
    public const string EuConsolidated = "https://webgate.ec.europa.eu/fsd/fsf/public/files/xmlFullSanctionsList_1_1/content?token=dG9rZW4tMjAxNw";
}
