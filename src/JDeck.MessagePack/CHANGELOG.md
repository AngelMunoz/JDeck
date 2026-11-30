# Changelog

## [Unreleased]

## [1.0.0] - 2026-11-30

### Added

- **JDeck.MessagePack:** Decoder and encoder package over `Nerdbank.MessagePack.MessagePackValue`, with required, optional, and value-optional decoders, map and array navigation, collection and error-collecting forms, full encoders, a `decode` computation builder, and `Codec` registration for automatic serialization.
- **JDeck.MessagePack:** Native automatic-compatible wire forms for `guid`, `decimal`, `dateTime`, and `dateTimeOffset` (extension, timestamp, and array forms that interop both ways with `MessagePackSerializer`).
- **JDeck.MessagePack:** Full-document and byte-level entry points. `Decoding.fromValue`, `fromMemory`, `fromSequence`, and `fromStream` (plus `Col` forms) run manual decoders on whole documents from each source, `Decoding.auto` reads streams, `Decoding.autoFromMemory` reads one buffer with one serializer, and `Serializing.toBytes` / `toStream` / `auto` / `autoWithShape` / `autoToStream` write F# values and manual encoder output to bytes and streams. `Optional.Map.get` and `Optional.Array.at` return `None` / `ValueNone` for a present `Nil` entry or element, matching their collect-errors overloads, and stream decoding buffers input so extension payloads stay valid.
