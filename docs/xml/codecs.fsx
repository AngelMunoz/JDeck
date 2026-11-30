(**
---
title: Codecs and Serialization
category: XML
categoryindex: 2
index: 3
---
*)

(**
# Codecs and Serialization

The `Codec` module registers manual encoders and decoders as one
`XmlConverter` inside `XmlSerializerOptions`. Automatic serialization then
uses the manual codec only for the registered type.

## A Manual Union Codec
*)

(***hide***)
#r "../../src/JDeck.Xml/bin/Release/net10.0/JDeck.Xml.dll"
#r "nuget: XmlEssentials, 1.0.0"

open CloudNimble.Text.Xml
open JDeck.Xml
(***show***)

type Shape =
  | Circle of float
  | Square of float

  static member Encoder: Encoder<Shape> =
    function
    | Circle r -> Encode.element "Circle" [ Encode.float r ]
    | Square s -> Encode.element "Square" [ Encode.float s ]

  static member Decoder: Decoder<Shape> =
    Decode.oneOf [
      fun el -> decode {
        let! r = Required.Element.get ("Circle", Required.float) el
        return Circle r
      }
      fun el -> decode {
        let! s = Required.Element.get ("Square", Required.float) el
        return Square s
      }
    ]

let options =
  XmlSerializerOptions() |> Codec.useCodec(Shape.Encoder, Shape.Decoder)

let xml = XmlSerializer.Serialize(Circle 1.5, options)
printfn $"%s{xml}"

let shapeBack = XmlSerializer.Deserialize<Shape>(xml, options)
printfn $"%A{shapeBack}"

(**
Use `Codec.useEncoder` or `Codec.useDecoder` when only one direction needs help.
Use `Codec.useCodecWithOptions` when a codec must read the active options.

## Manual and Automatic Together

`Decoding.auto` delegates a whole payload to `XmlSerializer`.
`Decoding.fromString` runs one manual decoder on the root element.
Both return `Result<'T, DecodeError>`, so call sites handle both the same way.
*)

[<CLIMutable>]
type Person = { Name: string; Age: int }

let autoResult =
  Decoding.auto<Person>("<Person><Name>Ada</Name><Age>36</Age></Person>")

printfn $"Auto: %A{autoResult}"

(**
## Attributes Are a Manual Choice

The automatic serializer maps every property to a child element. A field
becomes an attribute only when the manual codec says so: the encoder writes it
with `Encode.attribute`, and the decoder reads it with `Required.Attribute.get`
or `Optional.Attribute.get`.
*)

let taggedCircle =
  Encode.element "Circle" [ Encode.float 1.5 ]
  |> Encode.attribute("unit", "m")

let taggedUnit =
  Decoding.fromString(taggedCircle.ToString(), Required.Attribute.get("unit", Required.string))

printfn $"Unit: %A{taggedUnit}"
