namespace JDeck.Xml.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Serialization
open JDeck.Xml

[<CLIMutable>]
type AutoPerson = { Name: string; Age: int }

type XmlComp =
  | Str of string
  | Num of int

[<CLIMutable>]
type InteropLine = {
  Sku: string
  Qty: int
  Price: decimal
}

[<CLIMutable>]
type InteropOrder = {
  [<XmlAttribute>]
  Id: int
  Customer: string
  [<XmlArray>]
  [<XmlArrayItem("Line")>]
  Lines: InteropLine array
}

module private InteropData =
  let order: InteropOrder = {
    Id = 1042
    Customer = "Ada"
    Lines = [|
      {
        Sku = "KB-1"
        Qty = 2
        Price = 49.90m
      }
      {
        Sku = "MS-2"
        Qty = 1
        Price = 29.90m
      }
    |]
  }

  let lineDecoder: Decoder<InteropLine> =
    fun el -> decode {
      let! sku = Required.Element.get ("Sku", Required.string) el
      and! qty = Required.Element.get ("Qty", Required.int) el
      and! price = Required.Element.get ("Price", Required.decimal) el

      return { Sku = sku; Qty = qty; Price = price }
    }

[<TestClass>]
type AutoTests() =

  [<TestMethod>]
  member _.``JDeck.Xml decodes a record with auto``() =
    match
      Decoding.auto<AutoPerson>
        """<AutoPerson><Name>Ada</Name><Age>36</Age></AutoPerson>"""
    with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.Name)
      Assert.AreEqual<int>(36, person.Age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decoding.autoWithOptions respects serializer options``() =
    let options = XmlSerializerOptions(PropertyNameCaseInsensitive = true)

    match
      Decoding.autoWithOptions<AutoPerson>(
        """<AutoPerson><name>Ada</name><age>36</age></AutoPerson>""",
        options
      )
    with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.Name)
      Assert.AreEqual<int>(36, person.Age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decoding.auto returns an error instead of throwing``() =
    match Decoding.auto<AutoPerson> "<wrong />" with
    | Ok _ -> Assert.Fail("Expecting an error, not a value.")
    | Error err ->
      Assert.IsFalse(String.IsNullOrEmpty(err.message))
      Assert.IsTrue(err.exn.IsSome)

  [<TestMethod>]
  member _.``Decoding.autoWithOptions resolves a registered custom decoder``() =
    let compDecoder: Decoder<XmlComp> =
      fun el ->
        Decode.oneOf
          [
            (fun e -> Required.int e |> Result.map Num)
            (fun e -> Required.string e |> Result.map Str)
          ]
          el

    let options = XmlSerializerOptions() |> Codec.useDecoder compDecoder

    match
      Decoding.autoWithOptions<XmlComp>("<XmlComp>1</XmlComp>", options)
    with
    | Ok(Num value) -> Assert.AreEqual<int>(1, value)
    | Ok _ -> Assert.Fail("Expecting Num.")
    | Error err -> Assert.Fail(err.message)

    match
      Decoding.autoWithOptions<XmlComp>("<XmlComp>a</XmlComp>", options)
    with
    | Ok(Str value) -> Assert.AreEqual<string>("a", value)
    | Ok _ -> Assert.Fail("Expecting Str.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode.auto decodes a child element``() =
    use doc =
      XmlDocument.Parse(
        """<AutoPerson><Name>Ada</Name><Age>36</Age></AutoPerson>"""
      )

    match Decode.auto<AutoPerson> doc.RootElement with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.Name)
      Assert.AreEqual<int>(36, person.Age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode.autoWithOptions decodes a child element with options``() =
    let options = XmlSerializerOptions(PropertyNameCaseInsensitive = true)

    use doc =
      XmlDocument.Parse(
        """<AutoPerson><name>Ada</name><age>36</age></AutoPerson>"""
      )

    match Decode.autoWithOptions<AutoPerson> options doc.RootElement with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.Name)
      Assert.AreEqual<int>(36, person.Age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``manual decoders read what the automatic serializer writes``() =
    let xml = XmlSerializer.Serialize(InteropData.order)
    use doc = XmlDocument.Parse(xml)

    let result = decode {
      let! id = Required.Attribute.get ("Id", Required.int) doc.RootElement

      and! customer =
        Required.Element.get ("Customer", Required.string) doc.RootElement

      and! lines =
        Required.Element.list ("Lines", InteropData.lineDecoder) doc.RootElement

      return (id, customer, lines)
    }

    match result with
    | Ok(id, customer, lines) ->
      Assert.AreEqual<int>(InteropData.order.Id, id)
      Assert.AreEqual<string>(InteropData.order.Customer, customer)
      Assert.AreEqual<int>(InteropData.order.Lines.Length, lines.Length)

      for i in 0 .. lines.Length - 1 do
        Assert.AreEqual<string>(InteropData.order.Lines[i].Sku, lines[i].Sku)
        Assert.AreEqual<int>(InteropData.order.Lines[i].Qty, lines[i].Qty)

        Assert.AreEqual<decimal>(
          InteropData.order.Lines[i].Price,
          lines[i].Price
        )
    | Error err -> Assert.Fail(err.message)
