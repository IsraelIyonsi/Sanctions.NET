# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
