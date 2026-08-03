namespace Sanctions.Net;

/// <summary>The sanctions list an entry originates from.</summary>
public enum ListSource
{
    /// <summary>OFAC Specially Designated Nationals list.</summary>
    OfacSdn,

    /// <summary>OFAC Consolidated (non-SDN) list.</summary>
    OfacConsolidated,

    /// <summary>UN Security Council Consolidated List.</summary>
    UnConsolidated,

    /// <summary>EU Consolidated Financial Sanctions List.</summary>
    EuConsolidated,
}
