(**
---
title: Decoding Guide
category: MessagePack
categoryindex: 3
index: 1
---
*)

(**
# Decoding Guide

JDeck.MessagePack mirrors the JDeck decoding API over `MessagePackValue` instead of `JsonElement`.

## Automatic Decoding

Automatic decoding needs a PolyType shape. `Decoding.auto` uses the reflection
shape provider, which suits desktop and server apps. AOT apps should pass a
shape with `Decoding.autoWithShape` instead.
*)

(***hide***)
#r "../../src/JDeck.MessagePack/bin/Release/net10.0/JDeck.MessagePack.dll"
#r "nuget: Nerdbank.MessagePack, 1.4.104"

open Nerdbank.MessagePack
open PolyType.ReflectionProvider
open JDeck.MessagePack

type MeterReading = { Name: string; Value: int }

let toBytes (value: MessagePackValue) =
  let serializer = MessagePackSerializer()
  let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()
  let mutable outgoing = value
  serializer.Serialize(&outgoing, shape)
(***show***)

let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<MeterReading>()
let serializer = MessagePackSerializer()
let mutable reading = { Name = "temp"; Value = 21 }
let payload = serializer.Serialize(&reading, shape)

let autoResult = Decoding.auto<MeterReading>(payload)
printfn $"Auto: %A{autoResult}"

(**
A decoder is defined as:
*)

type Decoder<'TResult> = MessagePackValue -> Result<'TResult, DecodeError>

(**
Use `Required` decoders when a value must exist and must match.
Use `Optional` decoders when a value can be `Nil` or a key can be missing.
Use `VOptional` decoders for the same cases with `voption` results.

## Available Decoders

Both `Required` and `Optional` provide the same primitive set:

- Text and boolean: `string`, `boolean`, `char`, `guid`, `unit`, `binary`
- Numeric: `byte`, `sbyte`, `int16`, `uint16`, `int`, `uint32`, `int64`, `uint64`, `single`, `float`, `decimal`
- Date and time: `dateTime`, `dateTimeOffset`, `timeSpan`, in the native
  timestamp, extension, and array forms the automatic serializer uses

Records decode from maps by default, so navigation mirrors JSON properties:

- `Required.Map.get` / `Optional.Map.get` read one named entry
- `Map.seq`, `Map.list`, `Map.array`, `Map.map`, and `Map.dict` read one named collection or map
- `Required.Array.at` reads one positional entry

## Decoding MessagePack Maps
*)

type Person = {
  name: string
  age: int
  email: string option
}

let personDecoder: Decoder<Person> =
  fun value -> decode {
    let! name = Required.Map.get ("name", Required.string) value
    and! age = Required.Map.get ("age", Required.int) value
    and! email = Optional.Map.get ("email", Required.string) value

    return { name = name; age = age; email = email }
  }

let personValue =
  Encode.entryMap [
    "name", Encode.string "Ada"
    "age", Encode.int 36
  ]

let personResult = personDecoder personValue
printfn $"Person: %A{personResult}"

(**
## Decoding Discriminated Unions

Use `Decode.oneOf` when one value can hold several shapes.
The positional form below reads a string tag at index 0.
*)

type Shape =
  | Circle of float
  | Square of float

let shapeDecoder: Decoder<Shape> =
  fun value -> decode {
    let! tag = Decode.decodeAt Required.string 0 value

    match tag with
    | "circle" ->
      let! radius = Decode.decodeAt Required.float 1 value
      return Circle radius
    | _ ->
      let! side = Decode.decodeAt Required.float 1 value
      return Square side
  }

let shapeValue =
  Encode.array [| Encode.string "circle"; Encode.float 1.5 |]

printfn $"Shape: %A{shapeDecoder shapeValue}"

(**
## Decoding a Full Document

One document is one top-level map.
Nested records are nested maps.
Collections are arrays inside the map.
A missing or `Nil` field decodes through `Optional.Map.get`.
Native fields use the forms from the encoding guide.
*)

type Customer = { CustomerName: string; Email: string option }

type Line = { Sku: string; Qty: int; Price: decimal }

type Shipment = {
  Id: System.Guid
  Customer: Customer
  Lines: Line array
  Note: string option
  Placed: System.DateTimeOffset
}

let customerDecoder: Decoder<Customer> =
  fun value -> decode {
    let! name = Required.Map.get ("CustomerName", Required.string) value
    and! email = Optional.Map.get ("Email", Required.string) value
    return { CustomerName = name; Email = email }
  }

let lineDecoder: Decoder<Line> =
  fun value -> decode {
    let! sku = Required.Map.get ("Sku", Required.string) value
    and! qty = Required.Map.get ("Qty", Required.int) value
    and! price = Required.Map.get ("Price", Required.decimal) value
    return { Sku = sku; Qty = qty; Price = price }
  }

let shipmentDecoder: Decoder<Shipment> =
  fun value -> decode {
    let! id = Required.Map.get ("Id", Required.guid) value
    and! customer = Required.Map.get ("Customer", customerDecoder) value
    and! lines = Required.Map.array ("Lines", lineDecoder) value
    and! note = Optional.Map.get ("Note", Required.string) value
    and! placed = Required.Map.get ("Placed", Required.dateTimeOffset) value

    return {
      Id = id
      Customer = customer
      Lines = lines
      Note = note
      Placed = placed
    }
  }

let shipment: Shipment = {
  Id = System.Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301")
  Customer = { CustomerName = "Ada"; Email = Some "ada@x.io" }
  Lines = [|
    { Sku = "KB-1"; Qty = 2; Price = 49.90m }
    { Sku = "MS-2"; Qty = 1; Price = 29.90m }
  |]
  Note = None
  Placed = System.DateTimeOffset(2026, 6, 26, 3, 20, 11, System.TimeSpan.FromHours 2)
}

let shipmentBytes = Serializing.auto shipment

let shipmentResult = Decoding.fromBytes (shipmentBytes, shipmentDecoder)
printfn $"Shipment from auto bytes: %A{shipmentResult}"

(**
The automatic writer produced those bytes.
The manual decoder reads them field by field.
The test suite proves the reverse direction too.
One manual encoder writes the same document.
`Decoding.auto` then reads it as the same record.

## Entry Points

- `Decoding.fromValue` runs a decoder on one decoded `MessagePackValue`.
- `Decoding.fromBytes` reads one `MessagePackValue`, then runs a decoder.
- `Decoding.fromMemory` and `Decoding.fromSequence` do the same for buffers.
- `Decoding.fromStream` buffers one stream, then runs a decoder.
- `Decoding.fromBytesCol` collects every error instead of the first one.
- The `Col` forms exist for values, memory, sequences, and streams too.
- `Decoding.auto` and `Decoding.autoWithShape` delegate to `MessagePackSerializer`.
- `Decoding.auto` also reads a stream.
- `Decoding.autoFromMemory` reads one memory buffer with one serializer.
*)

let streamResult =
  use stream = new System.IO.MemoryStream(shipmentBytes)
  Decoding.fromStream (stream, shipmentDecoder)

printfn $"Shipment from stream: %A{streamResult}"
