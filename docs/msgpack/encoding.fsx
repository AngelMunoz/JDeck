(**
---
title: Encoding Guide
category: MessagePack
categoryindex: 3
index: 2
---
*)

(**
# Encoding Guide

An encoder is defined as:
*)

(***hide***)
#r "../../src/JDeck.MessagePack/bin/Release/net10.0/JDeck.MessagePack.dll"
#r "nuget: Nerdbank.MessagePack, 1.4.104"

open System
open Nerdbank.MessagePack
open PolyType.ReflectionProvider
open JDeck.MessagePack
(***show***)

type Encoder<'T> = 'T -> MessagePackValue

(**
`Encode` provides encoders for the same primitive set as the decoders:
`string`, `boolean`, `char`, `guid`, `binary`, numeric widths, `decimal`,
`dateTime`, `dateTimeOffset`, and `timeSpan`.

Maps are the default record form. `Encode.entryMap` builds a map from string
keys. `Encode.array` builds one positional array. `Encode.sequence` encodes
each element of a sequence with one encoder.
*)

type Coord = { X: int; Y: int } with

  static member Encoder: Encoder<Coord> =
    fun coord -> Encode.array [| Encode.int coord.X; Encode.int coord.Y |]

type Person = { name: string; age: int } with

  static member Encoder: Encoder<Person> =
    fun person ->
      Encode.entryMap [
        "name", Encode.string person.name
        "age", Encode.int person.age
      ]

let encodedPerson = Person.Encoder { name = "Ada"; age = 36 }
printfn $"Kind: %A{encodedPerson.Kind}"

let encodedCoord = Coord.Encoder { X = 3; Y = 4 }
printfn $"Coord kind: %A{encodedCoord.Kind}"

(**
## Wire Forms

The library uses the same native forms as the automatic serializer, so
manual and automatic code agree on one choice per type:

- `char` uses one unsigned 16-bit integer.
- `guid` uses extension type 2 with 16 big-endian bytes.
- `decimal` uses extension type 4 with 16 little-endian `DECIMAL` bytes.
- `dateTime` uses the timestamp extension (type code -1, 4, 8, or 12 bytes).
- `dateTimeOffset` uses a two-item array of the timestamp extension of the
  UTC instant and the offset in whole minutes.
- `timeSpan` uses integer ticks.
- `unit` uses `Nil`.

Decoders stay lenient: `guid`, `decimal`, `dateTime`, and `dateTimeOffset`
also read their old invariant string forms, and `decimal` also reads a
16-byte binary value with the same `DECIMAL` layout.

For default serializers this costs nothing and needs no action. One
exception matters: `guid` and `decimal` use serializer-reserved codes.
Remapping `LibraryExtensionTypeCodes` on your serializer changes those
codes, and manual payloads then stop matching that serializer. Keep the
default codes when you mix manual and automatic paths.

The value then travels through `MessagePackSerializer` as one `MessagePackValue`.

## Inspecting Payloads

`MessagePackSerializer.ConvertToJson` prints real bytes as JSON, which
shows the native forms above without guessing at raw bytes:
*)

let inspectSerializer = MessagePackSerializer()

let inspectShape =
  ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

let mutable inspectOutgoing = Encode.decimal 1234.56m
let inspectBytes: byte array = inspectSerializer.Serialize(&inspectOutgoing, inspectShape)
printfn "%s" (inspectSerializer.ConvertToJson(System.ReadOnlyMemory(inspectBytes)))

(**
## F# Values to Bytes

`Serializing` is the byte-level counterpart of `Decoding`.
Three paths cover the F# serialization cases:

- `Serializing.auto` writes one F# value with the reflection shape.
- `Serializing.autoWithShape` writes one value with an explicit shape.
  AOT apps use this path with a source-generated shape.
- `Serializing.toBytes` runs one manual `Encoder<'T>` first.
  It then writes the resulting `MessagePackValue`.

Every path returns `byte array`.
`Serializing.toStream` and `Serializing.autoToStream` write to a stream.
Pass a serializer as the first argument when codecs or custom settings apply.
*)

type Reading = { Name: string; Value: int }

let autoBytes = Serializing.auto { Name = "temp"; Value = 21 }
printfn $"Auto bytes: %d{autoBytes.Length}"

let manualBytes =
  Serializing.toBytes(
    { name = "Ada"; age = 36 },
    fun person ->
      Encode.entryMap [
        "name", Encode.string person.name
        "age", Encode.int person.age
      ]
  )

printfn $"Manual bytes: %d{manualBytes.Length}"

let manualBack = Decoding.fromBytes (manualBytes, fun value -> decode {
  let! name = Required.Map.get ("name", Required.string) value
  and! age = Required.Map.get ("age", Required.int) value
  return name, age
})

printfn $"Manual round-trip: %A{manualBack}"
