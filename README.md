# Sanctions.NET

Sanctions name-screening for .NET against the OFAC, UN and EU consolidated lists. Zero dependencies, offline-capable, built for fintech compliance teams.

There is no good open-source sanctions screening library in .NET. Compliance engineers either pay for a vendor platform or hand-roll CSV downloads and string comparisons inside their payment services. Sanctions.NET packages the boring, correctness-critical parts: tolerant feed parsers, a tested normalization pipeline and composable fuzzy matchers, behind a four-line API.

## Quickstart

```csharp
var screener = await SanctionsScreener.CreateAsync(); // downloads the lists
ScreeningResult result = screener.Screen("Ayman al-Zawahiri");

if (result.IsMatch)
{
    foreach (var match in result.Matches) // ordered by score, best first
    {
        Console.WriteLine($"{match.Score:F1} {match.ListSource} {match.ListEntryId} {match.MatchedName}");
    }
}
```

Each `ScreeningMatch` carries `ListSource`, `MatchedName`, `Score` (0-100), `EntityType`, `ListEntryId` and `Aliases`.

## List sources

| List | Format | Default URL | Update cadence |
|---|---|---|---|
| OFAC SDN | CSV | `https://www.treasury.gov/ofac/downloads/sdn.csv` | As designations are made, often several times a week |
| OFAC Consolidated (non-SDN) | CSV | `https://www.treasury.gov/ofac/downloads/consolidated/cons_prim.csv` | Same cadence as SDN actions |
| UN Security Council Consolidated | XML | `https://scsanctions.un.org/resources/xml/en/consolidated.xml` | When sanctions committees list or delist |
| EU Consolidated Financial Sanctions | XML | `https://webgate.ec.europa.eu/fsd/fsf/public/files/xmlFullSanctionsList_1_1/content?token=...` | Regenerated whenever EU restrictive measures change |

The EU default URL uses the public shared token. If your organisation is registered with DG FISMA, plug in your own tokenised URL:

```csharp
var options = new ScreeningOptions
{
    EuConsolidatedUrl = "https://webgate.ec.europa.eu/fsd/fsf/public/files/xmlFullSanctionsList_1_1/content?token=YOUR-TOKEN",
};
```

Every feed URL is overridable the same way (`OfacSdnUrl`, `OfacConsolidatedUrl`, `UnConsolidatedUrl`), which also makes internal mirrors easy.

Parsers are tolerant by design: malformed rows are skipped, never thrown on, and the counts are surfaced per list through `screener.ParseReports`.

## Matchers

Scoring is the best result across the enabled matchers, per name variant (primary name and every alias).

| Matcher | Catches | Score |
|---|---|---|
| `ExactNormalizedMatcher` | Casing, diacritics, punctuation and spacing differences (`NÚÑEZ, José` vs `Nunez Jose`) | 100 or 0 |
| `TokenSortMatcher` | Reordered names (`AL-ZAWAHIRI AYMAN` vs `Ayman al-Zawahiri`) | 100 or 0 |
| `JaroWinklerMatcher` | Misspellings and transliteration drift (`Zawahiry` vs `Zawahiri`), also on the token-sorted form | 0-100 |

All three run by default. Compose your own set:

```csharp
var options = new ScreeningOptions
{
    Matchers = [new ExactNormalizedMatcher(), new TokenSortMatcher()],
    Threshold = 90,
};
```

Normalization (shared by every matcher) lowercases, folds diacritics and combining marks, removes apostrophes, converts remaining punctuation to spaces and collapses whitespace. Non-Latin scripts (Arabic, Cyrillic, CJK) pass through and match exactly against original-script aliases carried on the lists.

## Offline / air-gapped mode

Screen from files you distribute yourself, with no network access:

```csharp
var screener = await SanctionsScreener.CreateFromFilesAsync(new Dictionary<ListSource, string>
{
    [ListSource.OfacSdn] = "/data/sdn.csv",
    [ListSource.UnConsolidated] = "/data/un-consolidated.xml",
    [ListSource.EuConsolidated] = "/data/eu-consolidated.xml",
});
```

`await screener.UpdateAsync()` refreshes from the original source in both modes (re-downloads, or re-reads the files) and swaps the index atomically, so in-flight `Screen` calls are never disrupted.

`HttpClient` is injected via `ScreeningOptions.HttpClient`, so `IHttpClientFactory`-managed clients work naturally. Lists are downloaded once at startup and held in memory; screening itself never touches the network.

## Threshold guidance

The default threshold is 85 (`ScreeningDefaults.DefaultThreshold`).

- **85** is a sensible onboarding/KYC default: it catches one-character misspellings and transliteration variants of multi-token names.
- **90-95** suits high-volume payment screening where analysts review every hit and false positives are costly.
- **100** means exact-after-normalization only (including reordering via token sort). Use it only when you accept missing misspellings.
- Short queries deserve care: Jaro-Winkler rewards shared prefixes, so a single-token query can score in the high 80s against short list names. If you screen single tokens, consider a higher threshold or an exact/token-sort-only matcher set.

Screen both directions of doubt: a false negative is a regulatory breach, a false positive is an analyst review. Tune toward the cheaper failure.

## Disclaimer

Sanctions.NET is a screening aid, not legal or compliance advice. Matching a name is not a sanctions determination, and not matching is not clearance. Screening programs need qualified compliance oversight, list-update monitoring and documented review procedures.

## Roadmap

- Fuzzy date-of-birth matching to cut false positives on common names
- PEP (politically exposed persons) feed support
- Delta updates instead of full re-downloads
- Phonetic matchers (Soundex/Metaphone) and candidate blocking for large-scale throughput

## License

MIT, copyright Israel Iyonsi.
