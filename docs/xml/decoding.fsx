(**
---
title: Decoding Guide
category: XML
categoryindex: 2
index: 1
---
*)

(**
# Decoding Guide

JDeck.Xml mirrors the JDeck decoding API over `XmlElement` instead of `JsonElement`.

## Automatic Decoding
*)

(***hide***)
#r "../../src/JDeck.Xml/bin/Release/net10.0/JDeck.Xml.dll"
#r "nuget: XmlEssentials, 1.0.0"

open CloudNimble.Text.Xml
open JDeck.Xml

type MyType = { id: string }
(***show***)

let myobj =
  Decoding.auto<MyType>("<MyType><id>a1b2c3d4</id></MyType>")

(**
A decoder is defined as:
*)

type Decoder<'TResult> = XmlElement -> Result<'TResult, DecodeError>

(**
Where `XmlElement` is the immutable cursor into an `XmlDocument`.
Use `Required` decoders when a value must exist and must parse.
Use `Optional` decoders when a child or attribute can be missing or `xsi:nil`.
Use `VOptional` decoders for the same cases with `voption` results.

## Available Decoders

Both `Required` and `Optional` provide the same primitive set:

- Text and boolean: `string`, `boolean`, `char`, `guid`, `unit`
- Numeric: `byte`, `sbyte`, `int16`, `uint16`, `int`, `uint32`, `int64`, `uint64`, `single`, `float`, `decimal`
- Date and time: `dateTime`, `dateTimeOffset`, `timeSpan`, plus `dateTimeExact`, `dateTimeOffsetExact`, and `timeSpanExact`

XML has two named channels, so navigation splits in two:

- `Required.Element.get` / `Optional.Element.get` read child elements
- `Required.Attribute.get` / `Optional.Attribute.get` read attributes
- `Element.seq`, `Element.list`, `Element.array`, `Element.map`, and `Element.dict` read collections and maps from one child element

## Decoding XML Objects
*)

type Person = {
  name: string
  age: int
  email: string option
}

let objectDecoder: Decoder<Person> =
  fun el -> decode {
    let! name = Required.Element.get ("name", Required.string) el
    and! age = Required.Element.get ("age", Required.int) el
    and! email = Optional.Element.get ("email", Required.string) el

    return { name = name; age = age; email = email }
  }

let personResult =
  Decoding.fromString(
    "<person><name>Ada</name><age>36</age></person>",
    objectDecoder
  )

printfn $"Person: %A{personResult}"

(**
Attributes decode through the same primitive decoders:
*)

let idResult =
  Decoding.fromString(
    "<person id=\"7\"><name>Ada</name></person>",
    Required.Attribute.get("id", Required.int)
  )

printfn $"Id: %A{idResult}"

(**
## Decoding Discriminated Unions

Use `Decode.oneOf` when one element can hold several shapes.
*)

type Shape =
  | Circle of float
  | Square of float

let shapeDecoder: Decoder<Shape> =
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

let shapeResult =
  Decoding.fromString("<shape><Circle>1.5</Circle></shape>", shapeDecoder)

printfn $"Shape: %A{shapeResult}"

(**
## Entry Points

- `Decoding.fromString` parses text, then runs a decoder on the root element.
- `Decoding.fromBytes` and `Decoding.fromStream` do the same for bytes and streams.
- `Decoding.fromStringCol` collects every error instead of the first one.
- `Decoding.auto` delegates to `XmlSerializer` for plain records.

## Decoding a Full Document

Real documents mix both channels: the order id is an attribute, the customer
mixes an attribute with a child element, each line carries only attributes,
and a missing note arrives as `xsi:nil`. One decoder composes all of them:
*)

type Customer = { name: string; email: string option }

type Line = { sku: string; qty: int; price: decimal }

type Order = {
  id: int
  customer: Customer
  lines: Line list
  note: string option
}

let customerDecoder: Decoder<Customer> =
  fun el -> decode {
    let! name = Required.Attribute.get ("name", Required.string) el
    and! email = Optional.Element.get ("email", Required.string) el

    return { name = name; email = email }
  }

let lineDecoder: Decoder<Line> =
  fun el -> decode {
    let! sku = Required.Attribute.get ("sku", Required.string) el
    and! qty = Required.Attribute.get ("qty", Required.int) el
    and! price = Required.Attribute.get ("price", Required.decimal) el

    return { sku = sku; qty = qty; price = price }
  }

let orderDecoder: Decoder<Order> =
  fun el -> decode {
    let! id = Required.Attribute.get ("id", Required.int) el
    and! customer = Required.Element.get ("customer", customerDecoder) el
    and! lines = Required.Element.list ("lines", lineDecoder) el
    and! note = Optional.Element.get ("note", Required.string) el

    return {
      id = id
      customer = customer
      lines = lines
      note = note
    }
  }

let orderXml =
  """<order id="1042"><customer name="Ada"><email>ada@x.io</email></customer><lines><line sku="KB-1" qty="2" price="49.90"/><line sku="MS-2" qty="1" price="29.90"/></lines><note xsi:nil="true" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"/></order>"""

let orderResult = Decoding.fromString (orderXml, orderDecoder)

printfn $"Order: %A{orderResult}"

(**
`Required.Element.list` reads the `<lines>` wrapper and decodes each `<line>`
child from its attributes. `Optional.Element.get` maps both a missing child
and an `xsi:nil` child to `None`, so `note` decodes to `None` here.

## Namespaces

Namespaces are part of an XML element identity.
Two elements can share one local name in different namespaces.
The namespace-aware overloads take the namespace URI first.
They match that URI exactly.
An empty URI matches an element or attribute in no namespace.
*)

let shopNs = "urn:shop"
let otherNs = "urn:other"

let feedDecoder: Decoder<string * string> =
  fun el -> decode {
    let! shop = Required.Element.get (shopNs, "name", Required.string) el
    and! other = Required.Element.get (otherNs, "name", Required.string) el
    return shop, other
  }

let feedResult =
  Decoding.fromString(
    """<feed xmlns:s="urn:shop" xmlns:o="urn:other"><s:name>Shop</s:name><o:name>Other</o:name></feed>""",
    feedDecoder
  )

printfn $"Namespaced names: %A{feedResult}"

(**
The same overload set exists on `Optional.Element` and `VOptional.Element`.
It also exists on `Required.Attribute`, `Optional.Attribute`, and
`VOptional.Attribute`.
Attributes need one rule: an unprefixed attribute is in no namespace.
Pass an empty URI for it.
A prefixed attribute carries the URI its prefix binds to.

`Decode.decodeAtKeyInNamespace` and `Decode.tryDecodeAtKeyInNamespace`
give the same exact match without a wrapper type.

The local-name overloads stay available.
They match any namespace.
Use them only when the document has one vocabulary.
The order decoder from this guide does that:
*)

let namespacedResult =
  Decoding.fromString(
    """<order xmlns="urn:shop" id="1042"><customer name="Ada"><email>ada@x.io</email></customer><lines><line sku="KB-1" qty="2" price="49.90"/></lines></order>""",
    orderDecoder
  )

printfn $"Namespaced order: %A{namespacedResult}"