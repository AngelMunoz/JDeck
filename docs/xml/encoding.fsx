(**
---
title: Encoding Guide
category: XML
categoryindex: 2
index: 2
---
*)

(**
# Encoding Guide

An encoder is defined as:
*)

(***hide***)
#r "../../src/JDeck.Xml/bin/Release/net10.0/JDeck.Xml.dll"
#r "nuget: XmlEssentials, 1.0.0"

open System
open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Nodes
open JDeck.Xml
(***show***)

type Encoder<'T> = 'T -> XmlNode

(**
`Encode` provides encoders for the same primitive set as the decoders:
`string`, `boolean`, `char`, `guid`, numeric widths, `decimal`, `dateTime`,
`dateTimeOffset`, and `timeSpan`, plus the `Exact` and `With` format variants.
Each primitive produces one text node with invariant formatting.

Build elements with `Encode.element` and `Encode.textElement`.
Set attributes with `Encode.attribute`.
*)

type Address = {
  street: string
  city: string
  zip: string option
} with

  static member Encoder: Encoder<Address> =
    fun address ->
      Encode.element "address" [
        Encode.textElement "street" (Encode.string address.street)
        Encode.textElement "city" (Encode.string address.city)
        match address.zip with
        | Some zip -> Encode.textElement "zip" (Encode.string zip)
        | None -> ()
      ]

type Person = { name: string; age: int; address: Address } with

  static member Encoder: Encoder<Person> =
    fun person ->
      Encode.element "person" [
        Encode.textElement "name" (Encode.string person.name)
        Encode.textElement "age" (Encode.int person.age)
        Address.Encoder person.address
      ]
      |> Encode.attribute("version", "1")

(***hide***)
let person = {
  name = "John Doe"
  age = 42
  address = { street = "21 2nd Street"; city = "New York"; zip = Some "10021" }
}
(***show***)

let encodedPerson = Person.Encoder person
printfn $"%s{encodedPerson.ToString()}"

(**
The encoded node prints as one XML element with an attribute and child elements.

## Collections and Maps

`Encode.sequence` encodes each value with an encoder for use as children.
`Encode.map` encodes each dictionary entry as one child element.
*)

let scores =
  Encode.element "scores" (Encode.sequence([ 1; 2; 3 ], Encode.int))

printfn $"%s{scores.ToString()}"

(**
`Encode.Null()` writes an empty text node, because XML has no null literal.
To emit `xsi:nil`, build the element and set the nil attribute on it manually.

## Encoding a Full Document

The encoder for the order from the decoding guide mirrors its decoder:
attributes come from `Encode.attribute`, repeated rows from `Encode.sequence`.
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

let invariant = Globalization.CultureInfo.InvariantCulture

let encodeCustomer (customer: Customer) =
  let email =
    match customer.email with
    | Some address -> [ Encode.textElement "email" (Encode.string address) ]
    | None -> []

  Encode.element "customer" email
  |> Encode.attribute("name", customer.name)

let encodeLine (line: Line) =
  Encode.element "line" []
  |> Encode.attribute("sku", line.sku)
  |> Encode.attribute("qty", line.qty.ToString(invariant))
  |> Encode.attribute("price", line.price.ToString(invariant))

let encodeOrder (order: Order) =
  let note =
    match order.note with
    | Some text -> [ Encode.textElement "note" (Encode.string text) ]
    | None -> []

  Encode.element "order" [
    encodeCustomer order.customer
    Encode.element "lines" (Encode.sequence(order.lines, encodeLine))
    yield! note
  ]
  |> Encode.attribute("id", order.id.ToString(invariant))

let order = {
  id = 1042
  customer = { name = "Ada"; email = Some "ada@x.io" }
  lines = [
    { sku = "KB-1"; qty = 2; price = 49.90m }
    { sku = "MS-2"; qty = 1; price = 29.90m }
  ]
  note = None
}

let encodedOrder = encodeOrder order
printfn $"%s{encodedOrder.ToString()}"

(**
A `None` note encodes as a missing element, and `Optional.Element.get` decodes
both a missing child and an `xsi:nil` child as `None`, so the round trip holds.
`Encode.attribute` takes only plain names: prefixed names such as `xsi:nil`
fail when the node renders, so a literal nil attribute stays a manual step.
This is deliberate: nil is a user decision, and the library will not guess
it from an empty value.
*)

let orderText = encodedOrder.ToString()

let roundTrip = Decoding.fromString (orderText, orderDecoder)

printfn $"Round-trip equal: %b{roundTrip = Ok order}"

(**
## Namespaces

`Encode.elementNS` and `Encode.textElementNS` build namespaced elements.
The tuple is namespace URI, prefix, and local name.
An empty prefix writes the namespace as the default namespace.
`Encode.attributeNS` sets a namespaced attribute.
`Encode.namespaceDeclaration` declares one prefix on a root element.
*)

let feedNode =
  Encode.elementNS ("urn:shop", "s", "feed") [
    Encode.textElementNS ("urn:shop", "s", "name") (Encode.string "Shop")
    Encode.textElementNS ("urn:other", "o", "name") (Encode.string "Other")
  ]
  |> Encode.namespaceDeclaration ("o", "urn:other")
  |> Encode.attributeNS ("urn:meta", "m", "id", "7")
  |> Encode.namespaceDeclaration ("m", "urn:meta")

printfn $"%s{feedNode.ToString()}"

let feedDecoder: Decoder<string * string * int> =
  fun el -> decode {
    let! shop = Required.Element.get ("urn:shop", "name", Required.string) el
    and! other = Required.Element.get ("urn:other", "name", Required.string) el
    and! id = Required.Attribute.get ("urn:meta", "id", Required.int) el
    return shop, other, id
  }

let feedRoundTrip = Decoding.fromString (feedNode.ToString(), feedDecoder)

printfn $"Feed round-trip: %A{feedRoundTrip}"
