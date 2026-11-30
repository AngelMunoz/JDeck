# Changelog

## [Unreleased]

## [1.0.0] - 2026-11-30

### Added

- **JDeck.Xml:** DOM decoder and encoder package over XmlEssentials (`XmlDocument`/`XmlElement`/`XmlNode`) with required, optional, and value-optional decoders, element and attribute navigation, collection and error-collecting forms, full encoders, a `decode` computation builder, and `Codec` registration for automatic serialization.
- **JDeck.Xml:** Namespace-aware decoding and encoding. `Element.get` and `Attribute.get` overloads on `Required`, `Optional`, and `VOptional` take a namespace URI plus a local name and match that URI exactly, and `Decode.decodeAtKeyInNamespace` / `tryDecodeAtKeyInNamespace` give the same match directly. `Encode.elementNS`, `textElementNS`, `attributeNS`, and `namespaceDeclaration` build namespaced elements and attributes. The local-name overloads keep matching any namespace, and an unprefixed attribute is in no namespace.
