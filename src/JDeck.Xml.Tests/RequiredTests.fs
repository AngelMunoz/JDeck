namespace JDeck.Xml.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Nodes
open JDeck.Xml

[<TestClass>]
type RequiredTests() =

  [<TestMethod>]
  member _.``JDeck.Xml can decode strings``() =
    use doc = XmlDocument.Parse("""<v><s>This is a string</s></v>""")

    match Required.Element.get ("s", Required.string) doc.RootElement with
    | Ok value -> Assert.AreEqual<string>("This is a string", value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode true as boolean``() =
    use doc = XmlDocument.Parse("""<v><b>true</b></v>""")

    match Required.Element.get ("b", Required.boolean) doc.RootElement with
    | Ok value -> Assert.IsTrue(value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode false as boolean``() =
    use doc = XmlDocument.Parse("""<v><b>false</b></v>""")

    match Required.Element.get ("b", Required.boolean) doc.RootElement with
    | Ok value -> Assert.IsFalse(value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode characters``() =
    use doc = XmlDocument.Parse("""<v><c>a</c></v>""")

    match Required.Element.get ("c", Required.char) doc.RootElement with
    | Ok value -> Assert.AreEqual<char>('a', value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml fails to decode characters when strings are longer than 1``
    ()
    =
    use doc = XmlDocument.Parse("""<v><c>ab</c></v>""")

    match Required.Element.get ("c", Required.char) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.AreEqual<string>(
        "Expecting a char but got a string of size: 2",
        err.message
      )

      Assert.AreEqual<string option>(Some "c", err.property)

  [<TestMethod>]
  member _.``JDeck.Xml can parse guids``() =
    use doc =
      XmlDocument.Parse(
        """<v><g>3F2504E0-4F89-11D3-9A0C-0305E82C3301</g></v>"""
      )

    match Required.Element.get ("g", Required.guid) doc.RootElement with
    | Ok value ->
      Assert.AreEqual<Guid>(Guid("3F2504E0-4F89-11D3-9A0C-0305E82C3301"), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can parse nulls as unit``() =
    use doc =
      XmlDocument.Parse(
        """<v><u xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:nil="true" /></v>"""
      )

    match Required.Element.get ("u", Required.unit) doc.RootElement with
    | Ok value -> Assert.AreEqual<unit>((), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode bytes``() =
    use doc = XmlDocument.Parse("""<v><by>255</by></v>""")

    match Required.Element.get ("by", Required.byte) doc.RootElement with
    | Ok value -> Assert.AreEqual<byte>(255uy, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode ints``() =
    use doc = XmlDocument.Parse("""<v><i>-12</i></v>""")

    match Required.Element.get ("i", Required.int) doc.RootElement with
    | Ok value -> Assert.AreEqual<int>(-12, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode int64s``() =
    use doc = XmlDocument.Parse("""<v><l>99</l></v>""")

    match Required.Element.get ("l", Required.int64) doc.RootElement with
    | Ok value -> Assert.AreEqual<int64>(99L, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode floats``() =
    use doc = XmlDocument.Parse("""<v><f>1.5</f></v>""")

    match Required.Element.get ("f", Required.float) doc.RootElement with
    | Ok value -> Assert.IsTrue(abs(value - 1.5) < 1e-9)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode singles``() =
    use doc = XmlDocument.Parse("""<v><s>1.5</s></v>""")

    match Required.Element.get ("s", Required.single) doc.RootElement with
    | Ok value -> Assert.AreEqual<single>(1.5f, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode int16s``() =
    use doc = XmlDocument.Parse("""<v><i>7</i></v>""")

    match Required.Element.get ("i", Required.int16) doc.RootElement with
    | Ok value -> Assert.AreEqual<int16>(7s, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode uint16s``() =
    use doc = XmlDocument.Parse("""<v><u>8</u></v>""")

    match Required.Element.get ("u", Required.uint16) doc.RootElement with
    | Ok value -> Assert.AreEqual<uint16>(8us, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode uint32s``() =
    use doc = XmlDocument.Parse("""<v><w>9</w></v>""")

    match Required.Element.get ("w", Required.uint32) doc.RootElement with
    | Ok value -> Assert.AreEqual<uint32>(9u, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode uint64s``() =
    use doc = XmlDocument.Parse("""<v><q>10</q></v>""")

    match Required.Element.get ("q", Required.uint64) doc.RootElement with
    | Ok value -> Assert.AreEqual<uint64>(10UL, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode sbytes``() =
    use doc = XmlDocument.Parse("""<v><y>-3</y></v>""")

    match Required.Element.get ("y", Required.sbyte) doc.RootElement with
    | Ok value -> Assert.AreEqual<sbyte>(-3y, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode decimals``() =
    use doc = XmlDocument.Parse("""<v><m>12.5</m></v>""")

    match Required.Element.get ("m", Required.decimal) doc.RootElement with
    | Ok value -> Assert.AreEqual<decimal>(12.5m, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode date time``() =
    use doc = XmlDocument.Parse("""<v><d>2024-05-06T07:08:09</d></v>""")

    match Required.Element.get ("d", Required.dateTime) doc.RootElement with
    | Ok value ->
      Assert.AreEqual<DateTime>(DateTime(2024, 5, 6, 7, 8, 9), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode date time offset``() =
    use doc = XmlDocument.Parse("""<v><o>2024-05-06T07:08:09+02:00</o></v>""")

    match
      Required.Element.get ("o", Required.dateTimeOffset) doc.RootElement
    with
    | Ok value ->
      Assert.AreEqual<DateTimeOffset>(
        DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2.0)),
        value
      )
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml can decode time spans``() =
    use doc = XmlDocument.Parse("""<v><t>02:03:04</t></v>""")

    match Required.Element.get ("t", Required.timeSpan) doc.RootElement with
    | Ok value -> Assert.AreEqual<TimeSpan>(TimeSpan(2, 3, 4), value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml fails to decode an int from text``() =
    use doc = XmlDocument.Parse("""<v><i>oops</i></v>""")

    match Required.Element.get ("i", Required.int) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.IsFalse(String.IsNullOrEmpty(err.message))
      Assert.AreEqual<string option>(Some "i", err.property)
      Assert.AreEqual<XmlValueKind>(XmlValueKind.Element, err.kind)

  [<TestMethod>]
  member _.``JDeck.Xml fails to decode a guid from text``() =
    use doc = XmlDocument.Parse("""<v><g>not-a-guid</g></v>""")

    match Required.Element.get ("g", Required.guid) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.IsFalse(String.IsNullOrEmpty(err.message))
      Assert.AreEqual<string option>(Some "g", err.property)

  [<TestMethod>]
  member _.``JDeck.Xml fails to decode a boolean from text``() =
    use doc = XmlDocument.Parse("""<v><b>maybe</b></v>""")

    match Required.Element.get ("b", Required.boolean) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err -> Assert.AreEqual<string>("Expecting a boolean.", err.message)

  [<TestMethod>]
  member _.``JDeck.Xml fails to decode a date time from text``() =
    use doc = XmlDocument.Parse("""<v><d>not-a-date</d></v>""")

    match Required.Element.get ("d", Required.dateTime) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err -> Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``JDeck.Xml fails to decode a nil child as required``() =
    use doc =
      XmlDocument.Parse(
        """<v><n xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:nil="true" /></v>"""
      )

    match Required.Element.get ("n", Required.string) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("xsi:nil"))
      Assert.AreEqual<string option>(Some "n", err.property)

  [<TestMethod>]
  member _.``JDeck.Xml decodes the root attribute``() =
    use doc = XmlDocument.Parse("""<person name="Ada"><age>36</age></person>""")

    match Required.Attribute.get ("name", Required.string) doc.RootElement with
    | Ok value -> Assert.AreEqual<string>("Ada", value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes an integer attribute``() =
    use doc = XmlDocument.Parse("""<person id="7"><age>36</age></person>""")

    match Required.Attribute.get ("id", Required.int) doc.RootElement with
    | Ok value -> Assert.AreEqual<int>(7, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes a child element``() =
    use doc = XmlDocument.Parse("""<person name="Ada"><age>36</age></person>""")

    match Required.Element.get ("age", Required.int) doc.RootElement with
    | Ok value -> Assert.AreEqual<int>(36, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns an error for the wrong type``() =
    use doc = XmlDocument.Parse("""<person name="Ada"><age>36</age></person>""")

    match Required.Element.get ("age", Required.guid) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err -> Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``JDeck.Xml fails to decode an attribute of the wrong type``() =
    use doc = XmlDocument.Parse("""<person id="Ada"><age>36</age></person>""")

    match Required.Attribute.get ("id", Required.int) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.IsFalse(String.IsNullOrEmpty(err.message))
      Assert.AreEqual<string option>(Some "id", err.attribute)

  [<TestMethod>]
  member _.``JDeck.Xml reports the missing child name``() =
    use doc = XmlDocument.Parse("""<person><age>36</age></person>""")

    match Required.Element.get ("name", Required.string) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.AreEqual<string option>(Some "name", err.property)
      Assert.AreEqual<XmlValueKind>(XmlValueKind.Element, err.kind)
      Assert.AreEqual<string>("Missing child element 'name'.", err.message)

  [<TestMethod>]
  member _.``JDeck.Xml reports the missing attribute name``() =
    use doc = XmlDocument.Parse("""<person><age>36</age></person>""")

    match Required.Attribute.get ("name", Required.string) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.AreEqual<string option>(Some "name", err.attribute)
      Assert.AreEqual<string>("Missing attribute 'name'.", err.message)

  [<TestMethod>]
  member _.``JDeck.Xml reports the failing child index``() =
    use doc = XmlDocument.Parse("""<items><i>1</i><i>x</i></items>""")

    match Decode.decodeAt Required.int 1 doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.AreEqual<int option>(Some 1, err.index)
      Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``JDeck.Xml keeps the raw value of a failing child``() =
    use doc = XmlDocument.Parse("""<v><age>oops</age></v>""")

    match Required.Element.get ("age", Required.int) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.AreEqual<string>("oops", err.rawValue)
      Assert.AreEqual<Type>(typeof<int>, err.targetType)

  [<TestMethod>]
  member _.``Required.Element.map decodes a map from a child element``() =
    use doc =
      XmlDocument.Parse(
        """<r><settings><theme>dark</theme><lang>en</lang></settings></r>"""
      )

    match
      Required.Element.map ("settings", Required.string) doc.RootElement
    with
    | Ok map ->
      Assert.AreEqual<int>(2, map.Count)
      Assert.AreEqual<string>("dark", map["theme"])
      Assert.AreEqual<string>("en", map["lang"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.Element.map decodes nested maps``() =
    use doc =
      XmlDocument.Parse(
        """<r><settings><a><x>1</x></a><b><y>2</y></b></settings></r>"""
      )

    let decoder = Required.Element.map("settings", Required.map Required.string)

    match decoder doc.RootElement with
    | Ok map ->
      Assert.AreEqual<int>(2, map.Count)
      Assert.AreEqual<string>("1", map["a"]["x"])
      Assert.AreEqual<string>("2", map["b"]["y"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.Element.map decodes empty elements``() =
    use doc = XmlDocument.Parse("""<r><settings></settings></r>""")

    match Required.Element.map ("settings", Required.int) doc.RootElement with
    | Ok map -> Assert.AreEqual<int>(0, map.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.Element.map returns error if a value is not decodable``
    ()
    =
    use doc =
      XmlDocument.Parse("""<r><settings><a>1</a><b>oops</b></settings></r>""")

    match Required.Element.map ("settings", Required.int) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.IsFalse(String.IsNullOrEmpty(err.message))
      Assert.AreEqual<string option>(Some "settings", err.property)

  [<TestMethod>]
  member _.``Required.Element.dict decodes a dictionary from a child element``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><settings><theme>dark</theme><lang>en</lang></settings></r>"""
      )

    match
      Required.Element.dict ("settings", Required.string) doc.RootElement
    with
    | Ok dict ->
      Assert.AreEqual<int>(2, dict.Count)
      Assert.AreEqual<string>("dark", dict["theme"])
      Assert.AreEqual<string>("en", dict["lang"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.Element.dict returns error if a value is not decodable``
    ()
    =
    use doc =
      XmlDocument.Parse("""<r><settings><x>10</x><y>oops</y></settings></r>""")

    match Required.Element.dict ("settings", Required.int) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err -> Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``Required.Element.map collector overload decodes and collects errors``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><settings><a>1</a><b>2</b><c>3</c></settings></r>"""
      )

    let decoder =
      Required.Element.map(
        "settings",
        fun _key child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok map ->
      Assert.AreEqual<int>(3, map.Count)
      Assert.AreEqual<int>(1, map["a"])
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``Required.Element.map collector overload collects multiple errors``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><settings><a>1</a><b>oops</b><c>3</c><d>bad</d></settings></r>"""
      )

    let decoder =
      Required.Element.map(
        "settings",
        fun _key child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors ->
      Assert.AreEqual<int>(2, errors.Length)

      Assert.IsTrue(
        errors |> List.exists(fun e -> e.property = Some "settings")
      )

  [<TestMethod>]
  member _.``Required.Element.map collector overload returns error if child is missing``
    ()
    =
    use doc = XmlDocument.Parse("""<r><other>1</other></r>""")

    let decoder =
      Required.Element.map(
        "settings",
        fun _key child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting an error.")
    | Error errors ->
      Assert.AreEqual<int>(1, errors.Length)
      Assert.IsTrue(errors.Head.message.Contains("Missing child element"))

  [<TestMethod>]
  member _.``Required.Element.seq collector overload decodes and collects errors``
    ()
    =
    use doc =
      XmlDocument.Parse("""<r><items><i>1</i><i>2</i><i>3</i></items></r>""")

    let decoder =
      Required.Element.seq(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok values -> Assert.AreEqual<int list>([ 1; 2; 3 ], List.ofSeq values)
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``Required.Element.seq collector overload collects multiple errors``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><items><i>1</i><i>oops</i><i>bad</i></items></r>"""
      )

    let decoder =
      Required.Element.seq(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors ->
      Assert.AreEqual<int>(2, errors.Length)
      Assert.IsTrue(errors |> List.exists(fun e -> e.index = Some 1))
      Assert.IsTrue(errors |> List.exists(fun e -> e.index = Some 2))

  [<TestMethod>]
  member _.``Required.Element.list collector overload returns error if child is missing``
    ()
    =
    use doc = XmlDocument.Parse("""<r><other>1</other></r>""")

    let decoder =
      Required.Element.list(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting an error.")
    | Error errors ->
      Assert.AreEqual<int>(1, errors.Length)
      Assert.IsTrue(errors.Head.message.Contains("Missing child element"))

  [<TestMethod>]
  member _.``Required.Element.list handles lists of complex objects``() =
    use doc =
      XmlDocument.Parse(
        """<r><items><item><id>1</id><name>item1</name></item><item><id>2</id><name>item2</name></item></items></r>"""
      )

    let itemDecoder element = decode {
      let! id = Required.Element.get ("id", Required.int) element
      and! name = Required.Element.get ("name", Required.string) element
      return {| id = id; name = name |}
    }

    match Required.Element.list ("items", itemDecoder) doc.RootElement with
    | Ok items ->
      Assert.AreEqual<int>(2, items.Length)
      Assert.AreEqual<int>(1, items[0].id)
      Assert.AreEqual<string>("item1", items[0].name)
      Assert.AreEqual<int>(2, items[1].id)
      Assert.AreEqual<string>("item2", items[1].name)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes the primitive set``() =
    use doc =
      XmlDocument.Parse(
        """<v><s>hi</s><b>true</b><c>a</c><g>3F2504E0-4F89-11D3-9A0C-0305E82C3301</g><by>255</by><i>-12</i><l>99</l><f>1.5</f><d>2024-05-06T07:08:09</d></v>"""
      )

    let root = doc.RootElement

    let result = decode {
      let! s = Required.Element.get ("s", Required.string) root
      let! b = Required.Element.get ("b", Required.boolean) root
      let! c = Required.Element.get ("c", Required.char) root
      let! g = Required.Element.get ("g", Required.guid) root
      let! by = Required.Element.get ("by", Required.byte) root
      let! i = Required.Element.get ("i", Required.int) root
      let! l = Required.Element.get ("l", Required.int64) root
      let! f = Required.Element.get ("f", Required.float) root
      let! d = Required.Element.get ("d", Required.dateTime) root
      return (s, b, c, g, by, i, l, f, d)
    }

    match result with
    | Ok(s, b, c, g, by, i, l, f, d) ->
      Assert.AreEqual<string>("hi", s)
      Assert.IsTrue(b)
      Assert.AreEqual<char>('a', c)
      Assert.AreEqual<Guid>(Guid("3F2504E0-4F89-11D3-9A0C-0305E82C3301"), g)
      Assert.AreEqual<byte>(255uy, by)
      Assert.AreEqual<int>(-12, i)
      Assert.AreEqual<int64>(99L, l)
      Assert.IsTrue(abs(f - 1.5) < 1e-9)
      Assert.AreEqual<DateTime>(DateTime(2024, 5, 6, 7, 8, 9), d)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes numerics, time, and offset``() =
    use doc =
      XmlDocument.Parse(
        """<v><s>1.5</s><i>7</i><u>8</u><w>9</w><q>10</q><y>-3</y><m>12.5</m><t>02:03:04</t><o>2024-05-06T07:08:09+02:00</o></v>"""
      )

    let root = doc.RootElement

    let result = decode {
      let! s = Required.Element.get ("s", Required.single) root
      let! i = Required.Element.get ("i", Required.int16) root
      let! u = Required.Element.get ("u", Required.uint16) root
      let! w = Required.Element.get ("w", Required.uint32) root
      let! q = Required.Element.get ("q", Required.uint64) root
      let! y = Required.Element.get ("y", Required.sbyte) root
      let! m = Required.Element.get ("m", Required.decimal) root
      let! t = Required.Element.get ("t", Required.timeSpan) root
      let! o = Required.Element.get ("o", Required.dateTimeOffset) root
      return (s, i, u, w, q, y, m, t, o)
    }

    match result with
    | Ok(s, i, u, w, q, y, m, t, o) ->
      Assert.AreEqual<single>(1.5f, s)
      Assert.AreEqual<int16>(7s, i)
      Assert.AreEqual<uint16>(8us, u)
      Assert.AreEqual<uint32>(9u, w)
      Assert.AreEqual<uint64>(10UL, q)
      Assert.AreEqual<sbyte>(-3y, y)
      Assert.AreEqual<decimal>(12.5m, m)
      Assert.AreEqual<TimeSpan>(TimeSpan(2, 3, 4), t)

      Assert.AreEqual<DateTimeOffset>(
        DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2.0)),
        o
      )
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes unit from nil and empty content``() =
    use doc =
      XmlDocument.Parse(
        """<v><a xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:nil="true" /><b></b></v>"""
      )

    let result = decode {
      let! a = Required.Element.get ("a", Required.unit) doc.RootElement
      let! b = Required.Element.get ("b", Required.unit) doc.RootElement
      return (a, b)
    }

    match result with
    | Ok _ -> ()
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes XML Schema boolean lexemes``() =
    use doc = XmlDocument.Parse("""<v><a>1</a><b>0</b></v>""")

    let result = decode {
      let! a = Required.Element.get ("a", Required.boolean) doc.RootElement
      let! b = Required.Element.get ("b", Required.boolean) doc.RootElement
      return (a, b)
    }

    match result with
    | Ok(true, false) -> ()
    | Ok _ -> Assert.Fail("Expecting (true, false).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes child collections``() =
    use doc =
      XmlDocument.Parse("""<r><items><i>1</i><i>2</i><i>3</i></items></r>""")

    let result = decode {
      let! seq = Required.Element.seq ("items", Required.int) doc.RootElement
      let! list = Required.Element.list ("items", Required.int) doc.RootElement

      let! array =
        Required.Element.array ("items", Required.int) doc.RootElement

      return (seq, list, array)
    }

    match result with
    | Ok(seq, list, array) ->
      Assert.AreEqual<int list>([ 1; 2; 3 ], List.ofSeq seq)
      Assert.AreEqual<int list>([ 1; 2; 3 ], list)
      CollectionAssert.AreEqual([| 1; 2; 3 |], array)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes maps and dicts from children``() =
    use doc =
      XmlDocument.Parse(
        """<r><settings><theme>dark</theme><lang>en</lang></settings></r>"""
      )

    let result = decode {
      let! map =
        Required.Element.map ("settings", Required.string) doc.RootElement

      let! dict =
        Required.Element.dict ("settings", Required.string) doc.RootElement

      return (map, dict)
    }

    match result with
    | Ok(map, dict) ->
      Assert.AreEqual<string>("dark", map["theme"])
      Assert.AreEqual<string>("en", dict["lang"])
    | Error err -> Assert.Fail(err.message)
