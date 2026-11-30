---
title: JDeck.MessagePack
category: MessagePack
categoryindex: 3
index: 0
---

# JDeck.MessagePack a Nerdbank.MessagePack wrapper

JDeck.MessagePack is a [Thoth.Json]-like MessagePack decoder based on `Nerdbank.MessagePack`. The API mirrors JDeck for JSON: automatic decoding for plain records through PolyType shapes, manual `Decoder<'T>` values over `MessagePackValue` for unions and irregular payloads, and `Encoder<'T>` values plus a `Codec` bridge for the automatic path.

MessagePack is a binary format, so payloads are `byte array` values, not strings. There is no `fromString`.

## Usage

```fsharp

open JDeck.MessagePack

let value = Encode.entryMap [ "name", Encode.string "Alice"; "age", Encode.int 30 ]

let nameResult = Required.Map.get ("name", Required.string) value
```

Guides:

- [Decoding](decoding.html)
- [Encoding](encoding.html)
- [Codecs and Serialization](codecs.html)
- [Using with FsToolkit](using-with-fstoolkit.html)

[Thoth.Json]: https://github.com/thoth-org/Thoth.Json
