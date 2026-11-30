(**
---
title: Codecs and Serialization
category: MessagePack
categoryindex: 3
index: 3
---
*)

(**
# Codecs and Serialization

The `Codec` module registers manual encoders and decoders as one
`MessagePackConverter` inside a `MessagePackSerializer`.
Serializers are immutable, so each `Codec` function returns a new serializer.
The input serializer keeps its other settings.

## A Manual Codec
*)

(***hide***)
#r "../../src/JDeck.MessagePack/bin/Release/net10.0/JDeck.MessagePack.dll"
#r "nuget: Nerdbank.MessagePack, 1.4.104"

open Nerdbank.MessagePack
open PolyType.ReflectionProvider
open JDeck.MessagePack

type Coord = { X: int; Y: int }
(***show***)

let coordEncoder: Encoder<Coord> =
  fun coord -> Encode.array [| Encode.int coord.X; Encode.int coord.Y |]

let coordDecoder: Decoder<Coord> =
  fun value -> decode {
    let! x = Decode.decodeAt Required.int 0 value
    and! y = Decode.decodeAt Required.int 1 value
    return { X = x; Y = y }
  }

let serializer =
  Codec.useCodec (MessagePackSerializer()) (coordEncoder, coordDecoder)

let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Coord>()
let mutable outgoing = { X = 3; Y = 4 }
let bytes: byte array = serializer.Serialize(&outgoing, shape)
let back: Coord = serializer.Deserialize(System.ReadOnlyMemory(bytes), shape)

printfn $"Coord: %A{back}"

(**
Use `Codec.useEncoder` or `Codec.useDecoder` when only one direction needs help.
Use `Codec.useCodecWithContext` when a codec must read the active context.

Decoder failures raise `DecodingException` inside the converter.
`MessagePackSerializer` then wraps that error in `MessagePackSerializationException`.

## Manual and Automatic Together

`Decoding.auto` delegates a whole payload to `MessagePackSerializer`.
`Decoding.fromBytes` runs one manual decoder on the decoded value.
Both return `Result<'T, DecodeError>`, so call sites handle both the same way.

One upstream limit applies: runtime converters do not target FSharp unions.
Register codecs on records and other concrete types instead.
*)
