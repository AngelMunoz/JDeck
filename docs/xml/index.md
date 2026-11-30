---
title: JDeck.Xml
category: XML
categoryindex: 2
index: 0
---

# JDeck.Xml a XmlEssentials wrapper

JDeck.Xml is a [Thoth.Json]-like Xml decoder based on `XmlEssentials` (`CloudNimble.Text.Xml`). The API mirrors JDeck for JSON: automatic decoding for plain records, manual `Decoder<'T>` values for unions and irregular payloads, and `Encoder<'T>` values plus a `Codec` bridge for the automatic path.

The package targets `net10.0`, the minimum target of XmlEssentials.

## Usage

```fsharp

open JDeck.Xml

[<CLIMutable>]
type Person = { Name: string; Age: int }

let xml = """<Person><Name>Alice</Name><Age>30</Age></Person>"""

let result: Result<Person, DecodeError> = Decoding.auto(xml)
```

Guides:

- [Decoding](decoding.html)
- [Encoding](encoding.html)
- [Codecs and Serialization](codecs.html)
- [Using with FsToolkit](using-with-fstoolkit.html)

[Thoth.Json]: https://github.com/thoth-org/Thoth.Json
