namespace JDeck.Xml.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Serialization
open JDeck.Xml

[<TestClass>]
type EncodingTests() =

  [<TestMethod>]
  member _.``Encode can encode a string``() =
    let node = Encode.element "v" [ Encode.string "Hello, World!" ]

    Assert.AreEqual<string>("<v>Hello, World!</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a boolean``() =
    let node = Encode.element "v" [ Encode.boolean true ]

    Assert.AreEqual<string>("<v>true</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a char``() =
    let node = Encode.element "v" [ Encode.char 'a' ]

    Assert.AreEqual<string>("<v>a</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a guid``() =
    let node =
      Encode.element "v" [
        Encode.guid(Guid("3F2504E0-4F89-11D3-9A0C-0305E82C3301"))
      ]

    Assert.AreEqual<string>(
      "<v>3f2504e0-4f89-11d3-9a0c-0305e82c3301</v>",
      node.ToString()
    )

  [<TestMethod>]
  member _.``Encode can encode a byte``() =
    let node = Encode.element "v" [ Encode.byte 255uy ]

    Assert.AreEqual<string>("<v>255</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode an int``() =
    let node = Encode.element "v" [ Encode.int 42 ]

    Assert.AreEqual<string>("<v>42</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode an int64``() =
    let node = Encode.element "v" [ Encode.int64 42L ]

    Assert.AreEqual<string>("<v>42</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a float``() =
    let node = Encode.element "v" [ Encode.float 42.5 ]

    Assert.AreEqual<string>("<v>42.5</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a single``() =
    let node = Encode.element "v" [ Encode.single 3.14f ]

    Assert.AreEqual<string>("<v>3.14</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode an int16``() =
    let node = Encode.element "v" [ Encode.int16 1000s ]

    Assert.AreEqual<string>("<v>1000</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a uint16``() =
    let node = Encode.element "v" [ Encode.uint16 5000us ]

    Assert.AreEqual<string>("<v>5000</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a uint32``() =
    let node = Encode.element "v" [ Encode.uint32 4000000u ]

    Assert.AreEqual<string>("<v>4000000</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a uint64``() =
    let node = Encode.element "v" [ Encode.uint64 9000000000UL ]

    Assert.AreEqual<string>("<v>9000000000</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a sbyte``() =
    let node = Encode.element "v" [ Encode.sbyte 50y ]

    Assert.AreEqual<string>("<v>50</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a decimal``() =
    let node = Encode.element "v" [ Encode.decimal 1234.56m ]

    Assert.AreEqual<string>("<v>1234.56</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a DateTime``() =
    let value = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Unspecified)
    let node = Encode.element "v" [ Encode.dateTime value ]

    Assert.AreEqual<string>(
      "<v>2026-06-26T03:20:11.0000000</v>",
      node.ToString()
    )

  [<TestMethod>]
  member _.``Encode can encode a DateTimeOffset``() =
    let value = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours(2.0))

    let node = Encode.element "v" [ Encode.dateTimeOffset value ]

    Assert.AreEqual<string>(
      "<v>2026-06-26T03:20:11.0000000+02:00</v>",
      node.ToString()
    )

  [<TestMethod>]
  member _.``Encode can encode a TimeSpan``() =
    let node = Encode.element "v" [ Encode.timeSpan(TimeSpan(1, 2, 3)) ]

    Assert.AreEqual<string>("<v>01:02:03</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a DateTime with an exact format``() =
    let node =
      Encode.element "v" [
        Encode.dateTimeExact "yyyyMMdd" (DateTime(2024, 5, 6))
      ]

    Assert.AreEqual<string>("<v>20240506</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a DateTimeOffset with an exact format``() =
    let value = DateTimeOffset(2023, 1, 2, 0, 0, 0, TimeSpan.Zero)

    let node =
      Encode.element "v" [ Encode.dateTimeOffsetExact "yyyy/MM/dd zzz" value ]

    Assert.AreEqual<string>("<v>2023/01/02 +00:00</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a TimeSpan with an exact format``() =
    let node =
      Encode.element "v" [
        Encode.timeSpanExact @"hh\:mm\:ss" (TimeSpan(1, 2, 3))
      ]

    Assert.AreEqual<string>("<v>01:02:03</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode can encode a DateTime with an exact format and culture``() =
    let culture = System.Globalization.CultureInfo.GetCultureInfo("fr-FR")

    let node =
      Encode.element "v" [
        Encode.dateTimeExactWith "dd MMMM yyyy" culture (DateTime(2024, 5, 6))
      ]

    Assert.AreEqual<string>("<v>06 mai 2024</v>", node.ToString())

  [<TestMethod>]
  member _.``Encode renders null as empty content``() =
    let node = Encode.element "v" [ Encode.Null() ]

    Assert.AreEqual<string>("<v></v>", node.ToString())

  [<TestMethod>]
  member _.``Encode renders an empty element``() =
    let node = Encode.element "e" []

    Assert.AreEqual<string>("<e/>", node.ToString())

  [<TestMethod>]
  member _.``Encode renders nested elements``() =
    let node =
      Encode.element "person" [
        Encode.element "name" [ Encode.string "Ada" ]
        Encode.element "age" [ Encode.int 36 ]
      ]

    Assert.AreEqual<string>(
      "<person><name>Ada</name><age>36</age></person>",
      node.ToString()
    )

  [<TestMethod>]
  member _.``Encode renders heterogeneous children``() =
    let node =
      Encode.element "row" [
        Encode.textElement "a" (Encode.int 1)
        Encode.textElement "b" (Encode.string "x")
      ]

    Assert.AreEqual<string>("<row><a>1</a><b>x</b></row>", node.ToString())

    use doc = XmlDocument.Parse(node.ToString())

    let result = decode {
      let! a = Required.Element.get ("a", Required.int) doc.RootElement
      let! b = Required.Element.get ("b", Required.string) doc.RootElement
      return (a, b)
    }

    match result with
    | Ok(1, "x") -> ()
    | Ok _ -> Assert.Fail("Expecting (1, x).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode.map can encode IDictionary entries``() =
    let values = System.Collections.Generic.Dictionary<string, int>()
    values.Add("one", 1)
    values.Add("two", 2)
    values.Add("three", 3)

    let rendered =
      Encode.map(values, fun (key, value) -> key, Encode.int value)
      |> Seq.map(_.ToString())
      |> Seq.sort
      |> Seq.toArray

    CollectionAssert.AreEqual(
      [| "<one>1</one>"; "<three>3</three>"; "<two>2</two>" |],
      rendered
    )

  [<TestMethod>]
  member _.``Encode.map can encode an F# map``() =
    let values = Map.ofList [ ("one", 1); ("two", 2); ("three", 3) ]

    let rendered =
      Encode.map(values, fun (key, value) -> key, Encode.int value)
      |> Seq.map(_.ToString())
      |> String.concat ""

    Assert.AreEqual<string>(
      "<one>1</one><three>3</three><two>2</two>",
      rendered
    )

  [<TestMethod>]
  member _.``JDeck.Xml encodes the primitive set``() =
    let render node =
      Encode.element "v" [ node ] |> _.ToString()

    Assert.AreEqual<string>("<v></v>", render(Encode.Null()))
    Assert.AreEqual<string>("<v>true</v>", render(Encode.boolean true))
    Assert.AreEqual<string>("<v>a</v>", render(Encode.char 'a'))

    Assert.AreEqual<string>(
      "<v>20240506</v>",
      render(Encode.dateTimeExact "yyyyMMdd" (DateTime(2024, 5, 6)))
    )

    Assert.AreEqual<string>(
      "<n>1</n>",
      Encode.textElement "n" (Encode.int 1) |> _.ToString()
    )

    Assert.AreEqual<int>(2, Encode.sequence([ 1; 2 ], Encode.int) |> Seq.length)

  [<TestMethod>]
  member _.``JDeck.Xml round-trips a manual encoder``() =
    let node =
      Encode.element "person" [
        Encode.element "name" [ Encode.string "Ada" ]
        Encode.element "age" [ Encode.int 36 ]
      ]
      |> Encode.attribute("id", "7")

    use doc = XmlDocument.Parse(node.ToString())

    let result = decode {
      let! id = Required.Attribute.get ("id", Required.int) doc.RootElement
      let! name = Required.Element.get ("name", Required.string) doc.RootElement
      let! age = Required.Element.get ("age", Required.int) doc.RootElement
      return (id, name, age)
    }

    match result with
    | Ok(7, "Ada", 36) -> ()
    | Ok _ -> Assert.Fail("Expecting (7, Ada, 36).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml round-trips an encoded value``() =
    let node =
      Encode.element "person" [ Encode.element "age" [ Encode.int 36 ] ]

    use doc = XmlDocument.Parse(node.ToString())

    match Required.Element.get ("age", Required.int) doc.RootElement with
    | Ok value -> Assert.AreEqual<int>(36, value)
    | Error err -> Assert.Fail(err.message)

type EncShape =
  | Circle of float
  | Square of float

[<CLIMutable>]
type EncWrapper = { V: int }

[<TestClass>]
type SerializationTests() =

  [<TestMethod>]
  member _.``Codec useEncoder registers the encoder``() =
    let encoder: Encoder<EncShape> =
      function
      | Circle r -> Encode.element "Circle" [ Encode.float r ]
      | Square s -> Encode.element "Square" [ Encode.float s ]

    let options = XmlSerializerOptions() |> Codec.useEncoder encoder
    let encoded = XmlSerializer.Serialize(Circle 1.5, options)

    Assert.AreEqual<string>(
      """<?xml version="1.0" encoding="utf-8"?><EncShape><Circle>1.5</Circle></EncShape>""",
      encoded
    )

  [<TestMethod>]
  member _.``encoding fails when encoder is not registered``() =
    Assert.ThrowsException<NotSupportedException>(fun _ ->
      XmlSerializer.Serialize(Circle 1.5) |> ignore
    )
    |> ignore

  [<TestMethod>]
  member _.``Codec useDecoder registers the decoder``() =
    let decoder: Decoder<EncShape> =
      fun root -> decode {
        let! r = Required.Element.get ("Circle", Required.float) root
        return Circle r
      }

    let squareDecoder: Decoder<EncShape> =
      fun root -> decode {
        let! s = Required.Element.get ("Square", Required.float) root
        return Square s
      }

    let options =
      XmlSerializerOptions()
      |> Codec.useDecoder(Decode.oneOf [ decoder; squareDecoder ])

    match
      XmlSerializer.Deserialize<EncShape>(
        "<EncShape><Circle>1.5</Circle></EncShape>",
        options
      )
    with
    | Circle r -> Assert.IsTrue(abs(r - 1.5) < 1e-9)
    | Square _ -> Assert.Fail("Expecting a Circle.")

    match
      XmlSerializer.Deserialize<EncShape>(
        "<EncShape><Square>2.5</Square></EncShape>",
        options
      )
    with
    | Square s -> Assert.IsTrue(abs(s - 2.5) < 1e-9)
    | Circle _ -> Assert.Fail("Expecting a Square.")

  [<TestMethod>]
  member _.``decoding fails when decoder is not registered``() =
    Assert.ThrowsException<NotSupportedException>(fun _ ->
      XmlSerializer.Deserialize<EncShape>("<Circle>1.5</Circle>") |> ignore
    )
    |> ignore

  [<TestMethod>]
  member _.``reading with only an encoder registered fails``() =
    let encoder: Encoder<EncShape> =
      function
      | Circle r -> Encode.element "Circle" [ Encode.float r ]
      | Square s -> Encode.element "Square" [ Encode.float s ]

    let options = XmlSerializerOptions() |> Codec.useEncoder encoder

    try
      XmlSerializer.Deserialize<EncShape>("<Circle>1.5</Circle>", options)
      |> ignore

      Assert.Fail("Expecting a decoding failure.")
    with :? CloudNimble.Text.Xml.XmlException ->
      ()

  [<TestMethod>]
  member _.``writing with only a decoder registered fails``() =
    let decoder: Decoder<EncShape> =
      fun root -> decode {
        let! r = Required.Element.get ("Circle", Required.float) root
        return Circle r
      }

    let options = XmlSerializerOptions() |> Codec.useDecoder decoder

    try
      XmlSerializer.Serialize(Circle 1.5, options) |> ignore
      Assert.Fail("Expecting an encoding failure.")
    with :? CloudNimble.Text.Xml.XmlException ->
      ()

  [<TestMethod>]
  member _.``JDeck.Xml round-trips a codec``() =
    let shapeEncoder: Encoder<EncShape> =
      function
      | Circle r -> Encode.element "Circle" [ Encode.float r ]
      | Square s -> Encode.element "Square" [ Encode.float s ]

    let circleDecoder: Decoder<EncShape> =
      fun root -> decode {
        let! r = Required.Element.get ("Circle", Required.float) root
        return Circle r
      }

    let squareDecoder: Decoder<EncShape> =
      fun root -> decode {
        let! s = Required.Element.get ("Square", Required.float) root
        return Square s
      }

    let shapeDecoder = Decode.oneOf [ circleDecoder; squareDecoder ]

    let options =
      XmlSerializerOptions() |> Codec.useCodec(shapeEncoder, shapeDecoder)

    let xml = XmlSerializer.Serialize(Circle 1.5, options)

    match XmlSerializer.Deserialize<EncShape>(xml, options) with
    | Circle r -> Assert.IsTrue(abs(r - 1.5) < 1e-9)
    | Square _ -> Assert.Fail("Expecting a Circle.")

module CodecFactoryHelpers =
  type FactoryComp =
    | FStr of string
    | FNum of int

  let factoryCompDecoder: Decoder<FactoryComp> =
    fun el ->
      Decode.oneOf
        [
          (fun e -> Required.int e |> Result.map FNum)
          (fun e -> Required.string e |> Result.map FStr)
        ]
        el

  type FactoryBox = {
    Name: string
    Components: FactoryComp array
  }

  let factoryBoxDecoderFactory
    (opts: XmlSerializerOptions)
    : Decoder<FactoryBox> =
    fun el -> decode {
      let! name = Required.Element.get ("name", Required.string) el

      and! comps =
        Required.Element.array ("components", Decode.autoWithOptions opts) el

      return { Name = name; Components = comps }
    }

  type FactoryShelf = {
    Title: string
    Extras: Map<string, FactoryComp>
    Notes: FactoryComp array
  }

  let factoryShelfDecoderFactory
    (opts: XmlSerializerOptions)
    : Decoder<FactoryShelf> =
    fun el -> decode {
      let! title = Required.Element.get ("title", Required.string) el

      and! extras = Required.Element.map ("extras", factoryCompDecoder) el

      and! notes =
        Optional.Element.array ("notes", Decode.autoWithOptions opts) el

      return {
        Title = title
        Extras = extras
        Notes = notes |> Option.defaultValue [||]
      }
    }

  let wrapperEncFactory (_opts: XmlSerializerOptions) : Encoder<EncWrapper> =
    fun w -> Encode.element "v" [ Encode.int w.V ]

  let wrapperDecFactory (_opts: XmlSerializerOptions) : Decoder<EncWrapper> =
    fun el -> decode {
      let! v = Required.Element.get ("v", Required.int) el
      return { V = v }
    }

  [<TestClass>]
  type CodecFactoryTests() =

    [<TestMethod>]
    member _.``useDecoderWithOptions allows nested auto to see registered decoders``
      ()
      =
      let options =
        XmlSerializerOptions()
        |> Codec.useDecoder factoryCompDecoder
        |> Codec.useDecoderWithOptions factoryBoxDecoderFactory

      let decoded =
        XmlSerializer.Deserialize<FactoryBox>(
          """<FactoryBox><name>box</name><components><FactoryComp>a</FactoryComp><FactoryComp>1</FactoryComp><FactoryComp>b</FactoryComp><FactoryComp>2</FactoryComp></components></FactoryBox>""",
          options
        )

      Assert.AreEqual<string>("box", decoded.Name)
      Assert.AreEqual<int>(4, decoded.Components.Length)

      match decoded.Components with
      | [| FStr "a"; FNum 1; FStr "b"; FNum 2 |] -> ()
      | other -> Assert.Fail($"Unexpected components: %A{other}")

    [<TestMethod>]
    member _.``useCodecWithOptions registers both factory sides``() =
      let options =
        XmlSerializerOptions()
        |> Codec.useCodecWithOptions(wrapperEncFactory, wrapperDecFactory)

      let str = XmlSerializer.Serialize({ V = 7 }, options)

      Assert.AreEqual<string>(
        """<?xml version="1.0" encoding="utf-8"?><EncWrapper><v>7</v></EncWrapper>""",
        str
      )

      let round = XmlSerializer.Deserialize<EncWrapper>(str, options)
      Assert.AreEqual<int>(7, round.V)

    [<TestMethod>]
    member _.``Factory decoder composes registered decoders for maps``() =
      let options =
        XmlSerializerOptions()
        |> Codec.useDecoder factoryCompDecoder
        |> Codec.useDecoderWithOptions factoryShelfDecoderFactory

      let decoded =
        XmlSerializer.Deserialize<FactoryShelf>(
          """<FactoryShelf><title>t</title><extras><a>x</a><b>3</b></extras></FactoryShelf>""",
          options
        )

      Assert.AreEqual<string>("t", decoded.Title)
      Assert.AreEqual<int>(2, decoded.Extras.Count)
      Assert.AreEqual<FactoryComp>(FStr "x", decoded.Extras["a"])
      Assert.AreEqual<FactoryComp>(FNum 3, decoded.Extras["b"])
      Assert.AreEqual<int>(0, decoded.Notes.Length)

    [<TestMethod>]
    member _.``Factory decoder composes nested decoders with required and optional arrays``
      ()
      =
      let options =
        XmlSerializerOptions()
        |> Codec.useDecoder factoryCompDecoder
        |> Codec.useDecoderWithOptions factoryShelfDecoderFactory

      let decoded =
        XmlSerializer.Deserialize<FactoryShelf>(
          """<FactoryShelf><title>t</title><extras><a>x</a></extras><notes><FactoryComp>1</FactoryComp><FactoryComp>y</FactoryComp></notes></FactoryShelf>""",
          options
        )

      Assert.AreEqual<string>("t", decoded.Title)
      Assert.AreEqual<int>(2, decoded.Notes.Length)
      Assert.AreEqual<FactoryComp>(FNum 1, decoded.Notes[0])
      Assert.AreEqual<FactoryComp>(FStr "y", decoded.Notes[1])

[<TestClass>]
type InteropTests() =

  [<TestMethod>]
  member _.``the automatic serializer reads what manual encoders write``() =
    let lineEncoder: Encoder<InteropLine> =
      fun line ->
        Encode.element "Line" [
          Encode.textElement "Sku" (Encode.string line.Sku)
          Encode.textElement "Qty" (Encode.int line.Qty)
          Encode.textElement "Price" (Encode.decimal line.Price)
        ]

    let node =
      Encode.element "InteropOrder" [
        Encode.textElement "Customer" (Encode.string InteropData.order.Customer)
        Encode.element
          "Lines"
          (Encode.sequence(InteropData.order.Lines, lineEncoder))
      ]
      |> Encode.attribute(
        "Id",
        InteropData.order.Id.ToString(
          System.Globalization.CultureInfo.InvariantCulture
        )
      )

    let actual = XmlSerializer.Deserialize<InteropOrder>(node.ToString())

    Assert.AreEqual<int>(InteropData.order.Id, actual.Id)
    Assert.AreEqual<string>(InteropData.order.Customer, actual.Customer)
    Assert.AreEqual<int>(InteropData.order.Lines.Length, actual.Lines.Length)

    for i in 0 .. actual.Lines.Length - 1 do
      Assert.AreEqual<string>(
        InteropData.order.Lines[i].Sku,
        actual.Lines[i].Sku
      )

      Assert.AreEqual<int>(InteropData.order.Lines[i].Qty, actual.Lines[i].Qty)

      Assert.AreEqual<decimal>(
        InteropData.order.Lines[i].Price,
        actual.Lines[i].Price
      )

[<TestClass>]
type NamespaceEncodingTests() =

  [<TestMethod>]
  member _.``Encode elementNS writes a prefixed namespaced element``() =
    let node =
      Encode.elementNS ("urn:shop", "s", "order") [
        Encode.textElementNS ("urn:shop", "s", "name") (Encode.string "Ada")
      ]

    let text = node.ToString()
    Assert.IsTrue(text.Contains("s:order"), text)
    Assert.IsTrue(text.Contains("urn:shop"), text)
    Assert.IsTrue(text.Contains("s:name"), text)

    match
      Decoding.fromString(
        text,
        Required.Element.get("urn:shop", "name", Required.string)
      )
    with
    | Ok value -> Assert.AreEqual<string>("Ada", value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode elementNS with an empty prefix writes a default namespace``
    ()
    =
    let node =
      Encode.elementNS ("urn:shop", "", "order") [
        Encode.textElementNS ("urn:shop", "", "name") (Encode.string "Ada")
      ]

    match
      Decoding.fromString(
        node.ToString(),
        Required.Element.get("urn:shop", "name", Required.string)
      )
    with
    | Ok value -> Assert.AreEqual<string>("Ada", value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode attributeNS writes a namespaced attribute``() =
    let node =
      Encode.element "order" []
      |> Encode.attributeNS("urn:meta", "m", "id", "7")
      |> Encode.namespaceDeclaration("m", "urn:meta")

    match
      Decoding.fromString(
        node.ToString(),
        Required.Attribute.get("urn:meta", "id", Required.int)
      )
    with
    | Ok value -> Assert.AreEqual<int>(7, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Namespaced encode and decode round-trip a full element``() =
    let node =
      Encode.elementNS ("urn:shop", "s", "order") [
        Encode.textElementNS ("urn:other", "o", "name") (Encode.string "Ada")
        Encode.textElementNS ("urn:shop", "s", "name") (Encode.string "Shop")
      ]
      |> Encode.namespaceDeclaration("o", "urn:other")

    let decoder el = decode {
      let! other =
        Required.Element.get ("urn:other", "name", Required.string) el

      and! shop = Required.Element.get ("urn:shop", "name", Required.string) el
      return other, shop
    }

    match Decoding.fromString(node.ToString(), decoder) with
    | Ok(other, shop) ->
      Assert.AreEqual<string>("Ada", other)
      Assert.AreEqual<string>("Shop", shop)
    | Error err -> Assert.Fail(err.message)
