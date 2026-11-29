# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 0.2.0

### Added

- .NET 10 support: the package now multi-targets `net8.0` and `net10.0`. Existing .NET 8 consumers are unaffected.

## [0.1.1] - 2026-08-07

### Security

- Invisible and format characters are now stripped during name normalization instead of being converted to token separators. Zero-width space (U+200B), ZWNJ (U+200C), ZWJ (U+200D), BOM/ZWNBSP (U+FEFF), soft hyphen (U+00AD), word joiner (U+2060), the LRM/RLM marks and the LRE/RLE/PDF/LRO/RLO bidirectional controls, NUL and other non-whitespace control characters no longer split a name. Also stripped are BMP Default_Ignorable code points that render blank but are not format or control characters, including the Hangul fillers (U+115F, U+1160, U+3164, U+FFA0) and reserved ignorables (U+2065, U+FFF0..U+FFF8). Previously a hidden character injected into a name (for example `Vladi<ZWSP>mir` or `HER<U+3164>MANN`) normalized to `vladi mir` / `her<U+3164>mann` and scored 0 under the exact-normalized and token-sort matchers, a silent false negative and a sanctions-evasion vector. Exact and token-sort matching now resist injection via zero-width, format, bidi, control, combining-mark, and invisible-filler (including Hangul filler) BMP code points. Astral-plane invisible characters (tag characters U+E0000..U+E007F, variation-selector supplement U+E0100..U+E01EF) remain a known limitation tracked for 0.2. Genuine whitespace control characters (tab, newline) still separate tokens.

### Added

- Table-driven normalization and matcher tests covering each invisible, format and control character end to end through the exact-normalized, token-sort and Jaro-Winkler matchers.
- A screener-level test that an OFAC alternate-name (ALT.CSV) alias, carried only by the ALT feed, matches through the public `Screen` API at full score in download mode.
- A concurrency test that screens on eight tasks while the in-memory index is refreshed repeatedly via `UpdateAsync`, asserting no exceptions and no lost matches.

## [0.1.0] - 2026-08-03

### Added

- `SanctionsScreener` facade: `CreateAsync` (download), `CreateFromFilesAsync` (offline/air-gapped), `Screen`, `UpdateAsync`, `ParseReports`.
- Providers for OFAC SDN, OFAC Consolidated (non-SDN), UN Security Council Consolidated and EU Consolidated Financial Sanctions lists, with pluggable URLs and injected `HttpClient`.
- OFAC alias coverage from the canonical alternate names files: providers download ALT.CSV / CONS_ALT.CSV alongside the primary files and join alternate names onto entities by entity number, merged and deduplicated with the `a.k.a.` aliases from remarks.
- Default OFAC URLs point at the official Sanctions List Service (`sanctionslistservice.ofac.treas.gov`) rather than the retired treasury.gov download paths.
- Tolerant parsers: hand-rolled CSV reader for the OFAC format, namespace-agnostic XML parsers for the UN and EU feeds; malformed rows are skipped and counted, never thrown on.
- Fail-loud construction: empty matcher sets, empty source sets, empty file sets and out-of-range thresholds throw immediately; a list that parses to zero entities throws `EmptySanctionsListException` instead of silently screening nothing.
- Hardened feed handling: XML parsed with DTD processing prohibited, no external resolver and a document size cap; downloads capped at 512 MB via Content-Length checks and a length-limited stream; transport, timeout and document-format failures wrapped as `SanctionsListDownloadException` naming the list and URL; exception messages strip URL query strings so EU tokens never reach logs.
- Normalization pipeline: casing, diacritic folding (including Turkish dotless i), apostrophe removal, punctuation stripping, whitespace collapse, token sorting; unpaired surrogates dropped safely; non-Latin scripts pass through; culture-invariant under any `CurrentCulture`.
- Matchers: `ExactNormalizedMatcher`, `TokenSortMatcher`, `JaroWinklerMatcher` (own Jaro-Winkler implementation), composable via `ScreeningOptions`.
- Scoring 0-100, best-of-enabled-matchers, default threshold 85, matches ordered by score descending.
- SourceLink (GitHub), deterministic CI builds and `.snupkg` symbol packages.
