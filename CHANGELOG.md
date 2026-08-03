# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-08-03

### Added

- `SanctionsScreener` facade: `CreateAsync` (download), `CreateFromFilesAsync` (offline/air-gapped), `Screen`, `UpdateAsync`, `ParseReports`.
- Providers for OFAC SDN, OFAC Consolidated (non-SDN), UN Security Council Consolidated and EU Consolidated Financial Sanctions lists, with pluggable URLs and injected `HttpClient`.
- Tolerant parsers: hand-rolled CSV reader for the OFAC format, namespace-agnostic XML parsers for the UN and EU feeds; malformed rows are skipped and counted, never thrown on.
- Normalization pipeline: casing, diacritic folding, apostrophe removal, punctuation stripping, whitespace collapse, token sorting; non-Latin scripts pass through.
- Matchers: `ExactNormalizedMatcher`, `TokenSortMatcher`, `JaroWinklerMatcher` (own Jaro-Winkler implementation), composable via `ScreeningOptions`.
- Scoring 0-100, best-of-enabled-matchers, default threshold 85, matches ordered by score descending.
