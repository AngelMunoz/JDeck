# Changelog

## [Unreleased]

## [2.0.0] - 2026-11-30

### Changed

- **Breaking:** **JDeck:** Dropped the `net8.0` and `net9.0` targets. The package now targets `netstandard2.0` and `net10.0`.
- **JDeck:** Upgraded dependencies to the 10.x line: FSharp.Core 10.0.100, and System.Text.Json 10.0.0 for the `netstandard2.0` target.

## [1.1.0] - 2026-01-31

### Added

- **JDeck:** `mixedSeq` function for encoding sequences of `JsonNode`.
- **JDeck:** Additional missing types added to the decoders and encoders.

## [1.0.0] - 2025-11-19

### Added

- **JDeck:** Initial release. A Thoth.Json-like JSON decoder built on `System.Text.Json`, with automatic decoding (`Decode.auto`), manual `Decoder<'T>` builders, encoders, and serialization helpers.
