namespace JDeck.Xml.Tests

open System
open System.IO
open System.Text
open Microsoft.VisualStudio.TestTools.UnitTesting

open CloudNimble.Text.Xml
open JDeck.Xml

type XmlUnionSample =
  | A of string
  | B of int
  | C of bool

[<TestClass>]
type DecodeTests() =

  [<TestMethod>]
  member _.``JDeck.Xml sequence can decode sequences``() =
    match
      Decoding.fromString(
        "<items><i>1</i><i>2</i><i>3</i></items>",
        Decode.array(fun _ el -> Required.int el)
      )
    with
    | Ok value ->
      Assert.AreEqual<int>(3, value.Length)
      Assert.AreEqual<int>(1, value[0])
      Assert.AreEqual<int>(2, value[1])
      Assert.AreEqual<int>(3, value[2])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml sequence can decode sequences with nil values``() =
    match
      Decoding.fromString(
        """<items><i>1</i><i xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:nil="true" /><i>3</i></items>""",
        Decode.array(fun _ el -> Optional.int el)
      )
    with
    | Ok value ->
      Assert.AreEqual<int>(3, value.Length)
      Assert.AreEqual<int option>(Some 1, value[0])
      Assert.AreEqual<int option>(None, value[1])
      Assert.AreEqual<int option>(Some 3, value[2])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can use oneOf to decode unions``() =
    let aDecoder value =
      match Required.string value with
      | Ok value -> Ok(A value)
      | Error err -> Error err

    let bDecoder value =
      match Required.int value with
      | Ok value -> Ok(B value)
      | Error err -> Error err

    let cDecoder value =
      match Required.boolean value with
      | Ok value -> Ok(C value)
      | Error err -> Error err

    let unionDecoder =
      Required.Element.get(
        "value",
        Decode.oneOf [ bDecoder; cDecoder; aDecoder ]
      )

    match
      Decoding.fromString("""<v><value>hello</value></v>""", unionDecoder)
    with
    | Ok(A value) -> Assert.AreEqual<string>("hello", value)
    | Ok _ -> Assert.Fail("Expecting A.")
    | Error err -> Assert.Fail(err.message)

    match Decoding.fromString("""<v><value>1</value></v>""", unionDecoder) with
    | Ok(B value) -> Assert.AreEqual<int>(1, value)
    | Ok _ -> Assert.Fail("Expecting B.")
    | Error err -> Assert.Fail(err.message)

    match
      Decoding.fromString("""<v><value>true</value></v>""", unionDecoder)
    with
    | Ok(C value) -> Assert.AreEqual<bool>(true, value)
    | Ok _ -> Assert.Fail("Expecting C.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decodeAt can decode children of multiple types``() =
    let decoder el = decode {
      let! number = Decode.decodeAt Required.int 0 el
      let! str = Decode.decodeAt Required.string 1 el
      let! boolean = Decode.decodeAt Required.boolean 2 el
      return (number, str, boolean)
    }

    match
      Decoding.fromString(
        """<items><i>1</i><s>text</s><b>true</b></items>""",
        decoder
      )
    with
    | Ok(number, str, boolean) ->
      Assert.AreEqual<int>(1, number)
      Assert.AreEqual<string>("text", str)
      Assert.AreEqual<bool>(true, boolean)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decodeAt returns an error for an out-of-range index``() =
    let decoder el = decode {
      let! number = Decode.decodeAt Required.int 9 el
      return number
    }

    match Decoding.fromString("""<items><i>1</i></items>""", decoder) with
    | Ok _ -> Assert.Fail("Expecting a decoding error, not a throw.")
    | Error err ->
      Assert.AreEqual<int option>(Some 9, err.index)
      Assert.IsTrue(err.message.Contains("not found"))

  [<TestMethod>]
  member _.``JDeck.Xml decodes at an index``() =
    use doc = XmlDocument.Parse("""<items><i>1</i><i>2</i><i>3</i></items>""")

    let result = decode {
      let! second = Decode.decodeAt Required.int 1 doc.RootElement
      let! missing = Decode.tryDecodeAt Required.int 9 doc.RootElement
      return (second, missing)
    }

    match result with
    | Ok(2, None) -> ()
    | Ok _ -> Assert.Fail("Expecting (2, None).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decodeAtKey can extract a value by name from a child``() =
    let decoder el = decode {
      let! value = Decode.decodeAtKey Required.int "age" el
      return value
    }

    match
      Decoding.fromString("""<person><age>42</age></person>""", decoder)
    with
    | Ok value -> Assert.AreEqual<int>(42, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decodeAtKey returns an error if the child is missing``() =
    let decoder el = decode {
      let! value = Decode.decodeAtKey Required.int "missing" el
      return value
    }

    match
      Decoding.fromString("""<person><age>42</age></person>""", decoder)
    with
    | Ok _ -> Assert.Fail("Expecting a decoding error, not a throw.")
    | Error err ->
      Assert.AreEqual<string option>(Some "missing", err.property)
      Assert.IsTrue(err.message.Contains("Missing child element"))

  [<TestMethod>]
  member _.``tryDecodeAtKey returns Some if the child exists``() =
    let decoder el = decode {
      let! value = Decode.tryDecodeAtKey Required.int "age" el
      return value
    }

    match
      Decoding.fromString("""<person><age>42</age></person>""", decoder)
    with
    | Ok(Some value) -> Assert.AreEqual<int>(42, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAtKey returns None for a missing child``() =
    use doc = XmlDocument.Parse("""<items><a>1</a><b>2</b></items>""")

    let result = decode {
      let! b = Decode.decodeAtKey Required.int "b" doc.RootElement
      let! missing = Decode.tryDecodeAtKey Required.int "zzz" doc.RootElement
      return (b, missing)
    }

    match result with
    | Ok(2, None) -> ()
    | Ok _ -> Assert.Fail("Expecting (2, None).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAtKey on a missing child documents the XML deviation from JSON``
    ()
    =
    let decoder el = decode {
      let! value = Decode.tryDecodeAtKey Required.int "missing" el
      return value
    }

    match
      Decoding.fromString("""<person><age>42</age></person>""", decoder)
    with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None, not a value.")
    | Error err ->
      Assert.Fail($"Expecting Ok None, not an error: {err.message}")

  [<TestMethod>]
  member _.``Decode.map can decode a simple Map of strings``() =
    use doc =
      XmlDocument.Parse(
        """<v><database>postgres</database><port>5432</port><ssl>true</ssl></v>"""
      )

    match Decode.map (fun _ -> Required.string) doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(3, result.Count)
      Assert.AreEqual<string>("postgres", result["database"])
      Assert.AreEqual<string>("5432", result["port"])
      Assert.AreEqual<string>("true", result["ssl"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode.map can decode nested Maps of strings``() =
    use doc =
      XmlDocument.Parse(
        """<v><config1><database>postgres</database><port>5432</port></config1><config2><database>mysql</database><port>3306</port></config2></v>"""
      )

    let decoded =
      Decode.map (fun _ -> Decode.map(fun _ -> Required.string)) doc.RootElement

    match decoded with
    | Ok result ->
      Assert.AreEqual<int>(2, result.Count)
      Assert.IsTrue(result.ContainsKey("config1"))
      Assert.IsTrue(result.ContainsKey("config2"))

      let config1 = result["config1"]
      Assert.AreEqual<string>("postgres", config1["database"])
      Assert.AreEqual<string>("5432", config1["port"])

      let config2 = result["config2"]
      Assert.AreEqual<string>("mysql", config2["database"])
      Assert.AreEqual<string>("3306", config2["port"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode.map can decode Maps with integer values``() =
    use doc =
      XmlDocument.Parse(
        """<v><timeout>30</timeout><retries>5</retries><debug>1</debug></v>"""
      )

    match Decode.map (fun _ -> Required.int) doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(3, result.Count)
      Assert.AreEqual<int>(30, result["timeout"])
      Assert.AreEqual<int>(5, result["retries"])
      Assert.AreEqual<int>(1, result["debug"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode.map fails when encountering wrong type``() =
    use doc =
      XmlDocument.Parse(
        """<v><timeout>30</timeout><retries>invalid</retries></v>"""
      )

    match Decode.map (fun _ -> Required.int) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting an error but got success.")
    | Error err -> Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``Decode.map can decode empty elements``() =
    use doc = XmlDocument.Parse("""<v></v>""")

    match Decode.map (fun _ -> Required.string) doc.RootElement with
    | Ok result -> Assert.AreEqual<int>(0, result.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.map can decode a simple Map of strings``() =
    use doc =
      XmlDocument.Parse(
        """<v><database>postgres</database><port>5432</port><ssl>true</ssl></v>"""
      )

    match Required.map Required.string doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(3, result.Count)
      Assert.AreEqual<string>("postgres", result["database"])
      Assert.AreEqual<string>("5432", result["port"])
      Assert.AreEqual<string>("true", result["ssl"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.map can decode a Map of integers``() =
    use doc =
      XmlDocument.Parse(
        """<v><timeout>30</timeout><retries>5</retries><debug>1</debug></v>"""
      )

    match Required.map Required.int doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(3, result.Count)
      Assert.AreEqual<int>(30, result["timeout"])
      Assert.AreEqual<int>(5, result["retries"])
      Assert.AreEqual<int>(1, result["debug"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.map can decode nested Maps``() =
    use doc =
      XmlDocument.Parse(
        """<v><config1><database>postgres</database><port>5432</port></config1><config2><database>mysql</database><port>3306</port></config2></v>"""
      )

    match Required.map (Required.map Required.string) doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(2, result.Count)
      Assert.IsTrue(result.ContainsKey("config1"))
      Assert.IsTrue(result.ContainsKey("config2"))
      Assert.AreEqual<string>("postgres", result["config1"]["database"])
      Assert.AreEqual<string>("3306", result["config2"]["port"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.map fails when encountering wrong type``() =
    use doc =
      XmlDocument.Parse(
        """<v><timeout>30</timeout><retries>invalid</retries></v>"""
      )

    match Required.map Required.int doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting an error but got success.")
    | Error err -> Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``Required.map can decode empty elements``() =
    use doc = XmlDocument.Parse("""<v></v>""")

    match Required.map Required.string doc.RootElement with
    | Ok result -> Assert.AreEqual<int>(0, result.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dict can decode a simple Dictionary of strings``() =
    use doc =
      XmlDocument.Parse(
        """<v><database>postgres</database><port>5432</port><ssl>true</ssl></v>"""
      )

    match Required.dict Required.string doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(3, result.Count)
      Assert.AreEqual<string>("postgres", result["database"])
      Assert.AreEqual<string>("5432", result["port"])
      Assert.AreEqual<string>("true", result["ssl"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dict can decode a Dictionary of integers``() =
    use doc =
      XmlDocument.Parse(
        """<v><timeout>30</timeout><retries>5</retries><debug>1</debug></v>"""
      )

    match Required.dict Required.int doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(3, result.Count)
      Assert.AreEqual<int>(30, result["timeout"])
      Assert.AreEqual<int>(5, result["retries"])
      Assert.AreEqual<int>(1, result["debug"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dict can decode nested Dictionaries``() =
    use doc =
      XmlDocument.Parse(
        """<v><config1><database>postgres</database><port>5432</port></config1><config2><database>mysql</database><port>3306</port></config2></v>"""
      )

    match Required.dict (Required.dict Required.string) doc.RootElement with
    | Ok result ->
      Assert.AreEqual<int>(2, result.Count)
      Assert.IsTrue(result.ContainsKey("config1"))
      Assert.IsTrue(result.ContainsKey("config2"))
      Assert.AreEqual<string>("postgres", result["config1"]["database"])
      Assert.AreEqual<string>("5432", result["config1"]["port"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dict fails when encountering wrong type``() =
    use doc =
      XmlDocument.Parse(
        """<v><timeout>30</timeout><retries>invalid</retries></v>"""
      )

    match Required.dict Required.int doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting an error but got success.")
    | Error err -> Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``Required.dict can decode empty elements``() =
    use doc = XmlDocument.Parse("""<v></v>""")

    match Required.dict Required.string doc.RootElement with
    | Ok result -> Assert.AreEqual<int>(0, result.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.timeSpan can decode a TimeSpan``() =
    use doc = XmlDocument.Parse("""<v><duration>01:02:03</duration></v>""")

    match
      Required.Element.get ("duration", Required.timeSpan) doc.RootElement
    with
    | Ok value -> Assert.AreEqual<TimeSpan>(TimeSpan(1, 2, 3), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.timeSpan can decode a TimeSpan``() =
    use doc = XmlDocument.Parse("""<v><duration>01:02:03</duration></v>""")

    match
      Required.Element.get ("duration", Optional.timeSpan) doc.RootElement
    with
    | Ok(Some value) -> Assert.AreEqual<TimeSpan>(TimeSpan(1, 2, 3), value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional.string can decode a string``() =
    use doc = XmlDocument.Parse("""<v><name>Ada</name></v>""")

    match Required.Element.get ("name", VOptional.string) doc.RootElement with
    | Ok(ValueSome value) -> Assert.AreEqual<string>("Ada", value)
    | Ok ValueNone -> Assert.Fail("Expecting ValueSome but got ValueNone.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional.timeSpan can decode a TimeSpan``() =
    use doc = XmlDocument.Parse("""<v><duration>01:02:03</duration></v>""")

    match
      Required.Element.get ("duration", VOptional.timeSpan) doc.RootElement
    with
    | Ok(ValueSome value) -> Assert.AreEqual<TimeSpan>(TimeSpan(1, 2, 3), value)
    | Ok ValueNone -> Assert.Fail("Expecting ValueSome but got ValueNone.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dateTimeExact can decode a DateTime with custom format``
    ()
    =
    use doc = XmlDocument.Parse("""<v><date>2023/01/02</date></v>""")

    match
      Required.Element.get
        ("date", Required.dateTimeExact "yyyy/MM/dd")
        doc.RootElement
    with
    | Ok value -> Assert.AreEqual<DateTime>(DateTime(2023, 1, 2), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dateTimeOffsetExact can decode a DateTimeOffset with custom format``
    ()
    =
    use doc = XmlDocument.Parse("""<v><date>2023/01/02 +00:00</date></v>""")

    match
      Required.Element.get
        ("date", Required.dateTimeOffsetExact "yyyy/MM/dd zzz")
        doc.RootElement
    with
    | Ok value ->
      Assert.AreEqual<DateTimeOffset>(
        DateTimeOffset(2023, 1, 2, 0, 0, 0, TimeSpan.Zero),
        value
      )
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.timeSpanExact can decode a TimeSpan with custom format``
    ()
    =
    use doc = XmlDocument.Parse("""<v><duration>01:02:03</duration></v>""")

    match
      Required.Element.get
        ("duration", Required.timeSpanExact @"hh\:mm\:ss")
        doc.RootElement
    with
    | Ok value -> Assert.AreEqual<TimeSpan>(TimeSpan(1, 2, 3), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dateTimeExactWith can decode a DateTime with custom culture``
    ()
    =
    use doc = XmlDocument.Parse("""<v><date>19 novembre 2023</date></v>""")

    let culture = System.Globalization.CultureInfo.GetCultureInfo("fr-FR")

    match
      Required.Element.get
        ("date",
         Required.dateTimeExactWith
           "dd MMMM yyyy"
           culture
           System.Globalization.DateTimeStyles.None)
        doc.RootElement
    with
    | Ok value -> Assert.AreEqual<DateTime>(DateTime(2023, 11, 19), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes exact formats``() =
    use doc = XmlDocument.Parse("""<v><d>20240506</d><t>02-03-04</t></v>""")

    let root = doc.RootElement

    let result = decode {
      let! d =
        Required.Element.get ("d", Required.dateTimeExact "yyyyMMdd") root

      let! t =
        Required.Element.get ("t", Required.timeSpanExact @"hh\-mm\-ss") root

      return (d, t)
    }

    match result with
    | Ok(d, t) ->
      Assert.AreEqual<DateTime>(DateTime(2024, 5, 6), d)
      Assert.AreEqual<TimeSpan>(TimeSpan(2, 3, 4), t)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes from bytes``() =
    let bytes = Encoding.UTF8.GetBytes("""<person><age>7</age></person>""")

    match
      Decoding.fromBytes(bytes, Required.Element.get("age", Required.int))
    with
    | Ok 7 -> ()
    | Ok _ -> Assert.Fail("Expecting 7.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes from a stream``() =
    use stream =
      new MemoryStream(
        Encoding.UTF8.GetBytes("""<person><age>8</age></person>""")
      )

    let task =
      Decoding.fromStream(stream, Required.Element.get("age", Required.int))

    match task.Result with
    | Ok 8 -> ()
    | Ok _ -> Assert.Fail("Expecting 8.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes from bytes collecting errors``() =
    let bytes = Encoding.UTF8.GetBytes("""<items><i>1</i><i>x</i></items>""")

    let intCol _ el =
      Required.int el |> Result.mapError List.singleton

    match Decoding.fromBytesCol(bytes, Decode.sequenceCol intCol) with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors -> Assert.AreEqual<int>(1, errors.Length)

  [<TestMethod>]
  member _.``JDeck.Xml decodes from a stream collecting errors``() =
    use stream =
      new MemoryStream(
        Encoding.UTF8.GetBytes("""<items><i>1</i><i>x</i><i>y</i></items>""")
      )

    let intCol _ el =
      Required.int el |> Result.mapError List.singleton

    match Decoding.fromStreamCol(stream, Decode.sequenceCol intCol).Result with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors -> Assert.AreEqual<int>(2, errors.Length)

  [<TestMethod>]
  member _.``JDeck.Xml collects sequence errors``() =
    use doc = XmlDocument.Parse("""<items><i>1</i><i>x</i><i>y</i></items>""")

    let intCol _ el =
      Required.int el |> Result.mapError List.singleton

    match Decode.sequenceCol intCol doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors -> Assert.AreEqual<int>(2, errors.Length)

  [<TestMethod>]
  member _.``JDeck.Xml collects errors from a string``() =
    match
      Decoding.fromStringCol(
        """<items><i>1</i><i>x</i></items>""",
        Decode.sequenceCol(fun _ el ->
          Required.int el |> Result.mapError List.singleton
        )
      )
    with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors -> Assert.AreEqual<int>(1, errors.Length)

type OrderCustomer = { name: string; email: string option }

type OrderLine = {
  sku: string
  qty: int
  price: decimal
}

type OrderDoc = {
  id: int
  customer: OrderCustomer
  lines: OrderLine list
  note: string option
}

module private OrderDecoders =
  let customer: Decoder<OrderCustomer> =
    fun el -> decode {
      let! customerName = Required.Attribute.get ("name", Required.string) el
      and! customerEmail = Optional.Element.get ("email", Required.string) el

      return {
        name = customerName
        email = customerEmail
      }
    }

  let line: Decoder<OrderLine> =
    fun el -> decode {
      let! sku = Required.Attribute.get ("sku", Required.string) el
      and! qty = Required.Attribute.get ("qty", Required.int) el
      and! price = Required.Attribute.get ("price", Required.decimal) el

      return { sku = sku; qty = qty; price = price }
    }

  let order: Decoder<OrderDoc> =
    fun el -> decode {
      let! id = Required.Attribute.get ("id", Required.int) el
      and! customer = Required.Element.get ("customer", customer) el
      and! lines = Required.Element.list ("lines", line) el
      and! note = Optional.Element.get ("note", Required.string) el

      return {
        id = id
        customer = customer
        lines = lines
        note = note
      }
    }

  let document =
    """<order id="1042"><customer name="Ada"><email>ada@x.io</email></customer><lines><line sku="KB-1" qty="2" price="49.90"/><line sku="MS-2" qty="1" price="29.90"/></lines><note xsi:nil="true" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"/></order>"""

[<TestClass>]
type OrderDocTests() =

  [<TestMethod>]
  member _.``JDeck.Xml decodes the full order document``() =
    match Decoding.fromString(OrderDecoders.document, OrderDecoders.order) with
    | Ok order ->
      Assert.AreEqual<int>(1042, order.id)
      Assert.AreEqual<string>("Ada", order.customer.name)
      Assert.AreEqual<string option>(Some "ada@x.io", order.customer.email)
      Assert.AreEqual<int>(2, order.lines.Length)
      Assert.AreEqual<string>("KB-1", order.lines[0].sku)
      Assert.AreEqual<int>(2, order.lines[0].qty)
      Assert.AreEqual<decimal>(49.90m, order.lines[0].price)
      Assert.AreEqual<string>("MS-2", order.lines[1].sku)
      Assert.AreEqual<int>(1, order.lines[1].qty)
      Assert.AreEqual<decimal>(29.90m, order.lines[1].price)
      Assert.AreEqual<string option>(None, order.note)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes the namespaced order document by local name``() =
    let namespaced =
      """<order xmlns="urn:shop" id="1042"><customer name="Ada"><email>ada@x.io</email></customer><lines><line sku="KB-1" qty="2" price="49.90"/></lines></order>"""

    match Decoding.fromString(namespaced, OrderDecoders.order) with
    | Ok order ->
      Assert.AreEqual<int>(1042, order.id)
      Assert.AreEqual<string>("Ada", order.customer.name)
      Assert.AreEqual<int>(1, order.lines.Length)
      Assert.AreEqual<string>("KB-1", order.lines[0].sku)
      Assert.AreEqual<string option>(None, order.note)
    | Error err -> Assert.Fail(err.message)

[<TestClass>]
type NamespaceTests() =

  [<TestMethod>]
  member _.``Namespace-aware Element.get separates colliding local names``() =
    let xml =
      """<root xmlns:a="urn:a" xmlns:b="urn:b"><a:value>alpha</a:value><b:value>beta</b:value></root>"""

    let decoder el = decode {
      let! a = Required.Element.get ("urn:a", "value", Required.string) el
      and! b = Required.Element.get ("urn:b", "value", Required.string) el
      return a, b
    }

    match Decoding.fromString(xml, decoder) with
    | Ok(a, b) ->
      Assert.AreEqual<string>("alpha", a)
      Assert.AreEqual<string>("beta", b)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Local-name Element.get keeps any-namespace matching``() =
    let xml =
      """<root xmlns:a="urn:a" xmlns:b="urn:b"><a:value>alpha</a:value><b:value>beta</b:value></root>"""

    match
      Decoding.fromString(xml, Required.Element.get("value", Required.string))
    with
    | Ok value -> Assert.AreEqual<string>("alpha", value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Namespace-aware Element.get fails for the wrong namespace``() =
    let xml = """<root xmlns:a="urn:a"><a:value>alpha</a:value></root>"""

    match
      Decoding.fromString(
        xml,
        Required.Element.get("urn:b", "value", Required.string)
      )
    with
    | Ok _ -> Assert.Fail("Expected a missing-element error.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("urn:b"))
      Assert.AreEqual<string option>(Some "value", err.property)

  [<TestMethod>]
  member _.``Namespace-aware Optional and VOptional handle missing and nil``() =
    let xml =
      """<root xmlns:a="urn:a" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"><a:value xsi:nil="true"/></root>"""

    match
      Decoding.fromString(
        xml,
        Optional.Element.get("urn:a", "value", Required.string)
      )
    with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a nil namespaced child.")
    | Error err -> Assert.Fail(err.message)

    match
      Decoding.fromString(
        xml,
        VOptional.Element.get("urn:b", "value", Required.string)
      )
    with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a missing child.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Namespace-aware Element.list decodes namespaced rows``() =
    let xml =
      """<root xmlns:s="urn:shop"><s:lines><s:line>1</s:line><s:line>2</s:line></s:lines></root>"""

    match
      Decoding.fromString(
        xml,
        Required.Element.list("urn:shop", "lines", Required.int)
      )
    with
    | Ok values -> Assert.AreEqual<int list>([ 1; 2 ], values)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Namespace-aware Attribute.get separates colliding names``() =
    let xml =
      """<root xmlns:a="urn:a" xmlns:b="urn:b" a:id="1" b:id="2" id="0"/>"""

    let decoder el = decode {
      let! plain = Required.Attribute.get ("", "id", Required.int) el
      and! a = Required.Attribute.get ("urn:a", "id", Required.int) el
      and! b = Optional.Attribute.get ("urn:b", "id", Required.int) el
      and! missing = VOptional.Attribute.get ("urn:c", "id", Required.int) el
      return plain, a, b, missing
    }

    match Decoding.fromString(xml, decoder) with
    | Ok(plain, a, Some b, ValueNone) ->
      Assert.AreEqual<int>(0, plain)
      Assert.AreEqual<int>(1, a)
      Assert.AreEqual<int>(2, b)
    | Ok _ -> Assert.Fail("Unexpected attribute values.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decodeAtKeyInNamespace reads one namespaced child``() =
    let xml =
      """<root xmlns:a="urn:a" xmlns:b="urn:b"><a:value>alpha</a:value><b:value>beta</b:value></root>"""

    let decoder value =
      Decode.decodeAtKeyInNamespace Required.string "urn:b" "value" value

    match Decoding.fromString(xml, decoder) with
    | Ok value -> Assert.AreEqual<string>("beta", value)
    | Error err -> Assert.Fail(err.message)

    let optional value =
      Decode.tryDecodeAtKeyInNamespace Required.string "urn:c" "value" value

    match Decoding.fromString(xml, optional) with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing namespace.")
    | Error err -> Assert.Fail(err.message)
