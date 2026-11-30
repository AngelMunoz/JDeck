namespace JDeck.Xml.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open CloudNimble.Text.Xml
open JDeck.Xml

module private OptionalHelpers =
  let nilElement name =
    $"""<v><{name} xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:nil="true" /></v>"""

  let nilRoot =
    """<v xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:nil="true" />"""

[<TestClass>]
type OptionalTests() =

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present strings``() =
    use doc = XmlDocument.Parse("""<v><s>hi</s></v>""")

    match Required.Element.get ("s", Optional.string) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<string>("hi", value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil strings``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "s")

    match Required.Element.get ("s", Optional.string) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present booleans``() =
    use doc = XmlDocument.Parse("""<v><b>true</b></v>""")

    match Required.Element.get ("b", Optional.boolean) doc.RootElement with
    | Ok(Some value) -> Assert.IsTrue(value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil booleans``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "b")

    match Required.Element.get ("b", Optional.boolean) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present characters``() =
    use doc = XmlDocument.Parse("""<v><c>a</c></v>""")

    match Required.Element.get ("c", Optional.char) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<char>('a', value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil characters``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "c")

    match Required.Element.get ("c", Optional.char) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml fails on long strings as optional characters``() =
    use doc = XmlDocument.Parse("""<v><c>ab</c></v>""")

    match Required.Element.get ("c", Optional.char) doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting a decoding error.")
    | Error err ->
      Assert.AreEqual<string>(
        "Expecting a char but got a string of size: 2",
        err.message
      )

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present guids``() =
    use doc =
      XmlDocument.Parse(
        """<v><g>3F2504E0-4F89-11D3-9A0C-0305E82C3301</g></v>"""
      )

    match Required.Element.get ("g", Optional.guid) doc.RootElement with
    | Ok(Some value) ->
      Assert.AreEqual<Guid>(Guid("3F2504E0-4F89-11D3-9A0C-0305E82C3301"), value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil guids``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "g")

    match Required.Element.get ("g", Optional.guid) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present units``() =
    use doc = XmlDocument.Parse("""<v><u></u></v>""")

    match Required.Element.get ("u", Optional.unit) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<unit>((), value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for nil units``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "u")

    match Required.Element.get ("u", Optional.unit) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) ->
      Assert.Fail("Expecting None but got a value (XML xsi:nil deviation).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present bytes``() =
    use doc = XmlDocument.Parse("""<v><by>255</by></v>""")

    match Required.Element.get ("by", Optional.byte) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<byte>(255uy, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil bytes``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "by")

    match Required.Element.get ("by", Optional.byte) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present ints``() =
    use doc = XmlDocument.Parse("""<v><i>-12</i></v>""")

    match Required.Element.get ("i", Optional.int) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<int>(-12, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil ints``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "i")

    match Required.Element.get ("i", Optional.int) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present int64s``() =
    use doc = XmlDocument.Parse("""<v><l>99</l></v>""")

    match Required.Element.get ("l", Optional.int64) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<int64>(99L, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil int64s``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "l")

    match Required.Element.get ("l", Optional.int64) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present floats``() =
    use doc = XmlDocument.Parse("""<v><f>1.5</f></v>""")

    match Required.Element.get ("f", Optional.float) doc.RootElement with
    | Ok(Some value) -> Assert.IsTrue(abs(value - 1.5) < 1e-9)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present singles``() =
    use doc = XmlDocument.Parse("""<v><s>1.5</s></v>""")

    match Required.Element.get ("s", Optional.single) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<single>(1.5f, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil singles``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "s")

    match Required.Element.get ("s", Optional.single) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present int16s``() =
    use doc = XmlDocument.Parse("""<v><i>7</i></v>""")

    match Required.Element.get ("i", Optional.int16) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<int16>(7s, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil int16s``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "i")

    match Required.Element.get ("i", Optional.int16) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present uint16s``() =
    use doc = XmlDocument.Parse("""<v><u>8</u></v>""")

    match Required.Element.get ("u", Optional.uint16) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<uint16>(8us, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil uint16s``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "u")

    match Required.Element.get ("u", Optional.uint16) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present uint32s``() =
    use doc = XmlDocument.Parse("""<v><w>9</w></v>""")

    match Required.Element.get ("w", Optional.uint32) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<uint32>(9u, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil uint32s``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "w")

    match Required.Element.get ("w", Optional.uint32) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present uint64s``() =
    use doc = XmlDocument.Parse("""<v><q>10</q></v>""")

    match Required.Element.get ("q", Optional.uint64) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<uint64>(10UL, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil uint64s``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "q")

    match Required.Element.get ("q", Optional.uint64) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present sbytes``() =
    use doc = XmlDocument.Parse("""<v><y>-3</y></v>""")

    match Required.Element.get ("y", Optional.sbyte) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<sbyte>(-3y, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil sbytes``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "y")

    match Required.Element.get ("y", Optional.sbyte) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present decimals``() =
    use doc = XmlDocument.Parse("""<v><m>12.5</m></v>""")

    match Required.Element.get ("m", Optional.decimal) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<decimal>(12.5m, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil decimals``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "m")

    match Required.Element.get ("m", Optional.decimal) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present date times``() =
    use doc = XmlDocument.Parse("""<v><d>2024-05-06T07:08:09</d></v>""")

    match Required.Element.get ("d", Optional.dateTime) doc.RootElement with
    | Ok(Some value) ->
      Assert.AreEqual<DateTime>(DateTime(2024, 5, 6, 7, 8, 9), value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil date times``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "d")

    match Required.Element.get ("d", Optional.dateTime) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present date time offsets``() =
    use doc = XmlDocument.Parse("""<v><o>2024-05-06T07:08:09+02:00</o></v>""")

    match
      Required.Element.get ("o", Optional.dateTimeOffset) doc.RootElement
    with
    | Ok(Some value) ->
      Assert.AreEqual<DateTimeOffset>(
        DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2.0)),
        value
      )
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil date time offsets``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "o")

    match
      Required.Element.get ("o", Optional.dateTimeOffset) doc.RootElement
    with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on present time spans``() =
    use doc = XmlDocument.Parse("""<v><t>02:03:04</t></v>""")

    match Required.Element.get ("t", Optional.timeSpan) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<TimeSpan>(TimeSpan(2, 3, 4), value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional int child``() =
    use doc = XmlDocument.Parse("""<v><a>1</a></v>""")

    match Optional.Element.get ("zzz", Required.int) doc.RootElement with
    | Ok None -> ()
    | Ok(Some value) -> Assert.Fail($"Expecting None but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional string child``() =
    use doc = XmlDocument.Parse("""<v><a>1</a></v>""")

    match Optional.Element.get ("zzz", Required.string) doc.RootElement with
    | Ok None -> ()
    | Ok(Some value) -> Assert.Fail($"Expecting None but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional boolean child``() =
    use doc = XmlDocument.Parse("""<v><a>1</a></v>""")

    match Optional.Element.get ("zzz", Required.boolean) doc.RootElement with
    | Ok None -> ()
    | Ok(Some value) -> Assert.Fail($"Expecting None but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional date time child``() =
    use doc = XmlDocument.Parse("""<v><a>1</a></v>""")

    match Optional.Element.get ("zzz", Required.dateTime) doc.RootElement with
    | Ok None -> ()
    | Ok(Some value) -> Assert.Fail($"Expecting None but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional guid child``() =
    use doc = XmlDocument.Parse("""<v><a>1</a></v>""")

    match Optional.Element.get ("zzz", Required.guid) doc.RootElement with
    | Ok None -> ()
    | Ok(Some value) -> Assert.Fail($"Expecting None but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional decimal child``() =
    use doc = XmlDocument.Parse("""<v><a>1</a></v>""")

    match Optional.Element.get ("zzz", Required.decimal) doc.RootElement with
    | Ok None -> ()
    | Ok(Some value) -> Assert.Fail($"Expecting None but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes an optional attribute``() =
    use doc = XmlDocument.Parse("""<person name="Ada"><age>36</age></person>""")

    let result = decode {
      let! name =
        Optional.Attribute.get ("name", Required.string) doc.RootElement

      let! missing =
        Optional.Attribute.get ("nick", Required.string) doc.RootElement

      return (name, missing)
    }

    match result with
    | Ok(Some "Ada", None) -> ()
    | Ok _ -> Assert.Fail("Expecting (Some Ada, None).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes an optional integer attribute``() =
    use doc = XmlDocument.Parse("""<person id="7" />""")

    match Optional.Attribute.get ("id", Required.int) doc.RootElement with
    | Ok(Some value) -> Assert.AreEqual<int>(7, value)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes an optional sequence when present``() =
    use doc = XmlDocument.Parse("""<r><items><i>1</i><i>2</i></items></r>""")

    match Optional.Element.seq ("items", Required.int) doc.RootElement with
    | Ok(Some values) -> Assert.AreEqual<int list>([ 1; 2 ], List.ofSeq values)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional sequence``() =
    use doc = XmlDocument.Parse("""<r><a>1</a></r>""")

    match Optional.Element.seq ("missing", Required.int) doc.RootElement with
    | Ok None -> ()
    | Ok _ -> Assert.Fail("Expecting None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes an optional list when present``() =
    use doc = XmlDocument.Parse("""<r><items><i>1</i><i>2</i></items></r>""")

    match Optional.Element.list ("items", Required.int) doc.RootElement with
    | Ok(Some values) -> Assert.AreEqual<int list>([ 1; 2 ], values)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes an optional collection``() =
    use doc = XmlDocument.Parse("""<r><a>1</a></r>""")

    match Optional.Element.list ("missing", Required.int) doc.RootElement with
    | Ok None -> ()
    | Ok _ -> Assert.Fail("Expecting None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes an optional array when present``() =
    use doc = XmlDocument.Parse("""<r><items><i>1</i><i>2</i></items></r>""")

    match Optional.Element.array ("items", Required.int) doc.RootElement with
    | Ok(Some values) -> CollectionAssert.AreEqual([| 1; 2 |], values)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml returns None for a missing optional array``() =
    use doc = XmlDocument.Parse("""<r><a>1</a></r>""")

    match Optional.Element.array ("missing", Required.int) doc.RootElement with
    | Ok None -> ()
    | Ok _ -> Assert.Fail("Expecting None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.Element.map decodes a map when present``() =
    use doc =
      XmlDocument.Parse(
        """<r><settings><theme>dark</theme><lang>en</lang></settings></r>"""
      )

    match
      Optional.Element.map ("settings", Required.string) doc.RootElement
    with
    | Ok(Some map) ->
      Assert.AreEqual<int>(2, map.Count)
      Assert.AreEqual<string>("dark", map["theme"])
      Assert.AreEqual<string>("en", map["lang"])
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.Element.map returns None if child is missing``() =
    use doc = XmlDocument.Parse("""<r><a>1</a></r>""")

    match Optional.Element.map ("missing", Required.int) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.Element.dict decodes a dictionary when present``() =
    use doc =
      XmlDocument.Parse("""<r><settings><x>10</x><y>20</y></settings></r>""")

    match Optional.Element.dict ("settings", Required.int) doc.RootElement with
    | Ok(Some dict) ->
      Assert.AreEqual<int>(2, dict.Count)
      Assert.AreEqual<int>(10, dict["x"])
      Assert.AreEqual<int>(20, dict["y"])
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.Element.dict returns None if child is missing``() =
    use doc = XmlDocument.Parse("""<r><a>1</a></r>""")

    match Optional.Element.dict ("missing", Required.int) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.Element.seq collector overload collects multiple errors``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><items><i>1</i><i>oops</i><i>bad</i></items></r>"""
      )

    let decoder =
      Optional.Element.seq(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors ->
      Assert.AreEqual<int>(2, errors.Length)
      Assert.IsTrue(errors |> List.exists(fun e -> e.index = Some 1))

  [<TestMethod>]
  member _.``Optional.Element.seq collector overload returns None if child is missing``
    ()
    =
    use doc = XmlDocument.Parse("""<r><other>1</other></r>""")

    let decoder =
      Optional.Element.seq(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``Optional.Element.map collector overload decodes when present``() =
    use doc =
      XmlDocument.Parse("""<r><settings><a>1</a><b>2</b></settings></r>""")

    let decoder =
      Optional.Element.map(
        "settings",
        fun _key child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok(Some map) ->
      Assert.AreEqual<int>(2, map.Count)
      Assert.AreEqual<int>(1, map["a"])
      Assert.AreEqual<int>(2, map["b"])
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``Optional.Element.map collector overload collects multiple errors``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><settings><a>1</a><b>oops</b><c>3</c><d>bad</d></settings></r>"""
      )

    let decoder =
      Optional.Element.map(
        "settings",
        fun _key child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors -> Assert.AreEqual<int>(2, errors.Length)

  [<TestMethod>]
  member _.``Optional.Element.map collector overload returns None if child is missing``
    ()
    =
    use doc = XmlDocument.Parse("""<r><other>1</other></r>""")

    let decoder =
      Optional.Element.map(
        "settings",
        fun _key child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``VOptional.Element returns a value when present``() =
    use doc = XmlDocument.Parse("""<v><i>42</i></v>""")

    match VOptional.Element.get ("i", Required.int) doc.RootElement with
    | Ok(ValueSome value) -> Assert.AreEqual<int>(42, value)
    | Ok ValueNone -> Assert.Fail("Expecting a value but got ValueNone.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional.Element returns ValueNone when missing``() =
    use doc = XmlDocument.Parse("""<v><i>42</i></v>""")

    match VOptional.Element.get ("zzz", Required.int) doc.RootElement with
    | Ok ValueNone -> ()
    | Ok(ValueSome value) ->
      Assert.Fail($"Expecting ValueNone but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional.Element returns ValueNone for nil``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "i")

    match VOptional.Element.get ("i", Required.int) doc.RootElement with
    | Ok ValueNone -> ()
    | Ok(ValueSome value) ->
      Assert.Fail($"Expecting ValueNone but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional.Element decodes strings when present``() =
    use doc = XmlDocument.Parse("""<v><s>hi</s></v>""")

    match VOptional.Element.get ("s", Required.string) doc.RootElement with
    | Ok(ValueSome value) -> Assert.AreEqual<string>("hi", value)
    | Ok ValueNone -> Assert.Fail("Expecting a value but got ValueNone.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional.Element returns ValueNone for nil strings``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "s")

    match VOptional.Element.get ("s", Required.string) doc.RootElement with
    | Ok ValueNone -> ()
    | Ok(ValueSome value) ->
      Assert.Fail($"Expecting ValueNone but got '{value}'.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.Element.list collector overload decodes when present``() =
    use doc = XmlDocument.Parse("""<r><items><i>1</i><i>2</i></items></r>""")

    let decoder =
      Optional.Element.list(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok(Some values) -> Assert.AreEqual<int list>([ 1; 2 ], values)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``Optional.Element.list collector overload collects multiple errors``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><items><i>1</i><i>oops</i><i>bad</i></items></r>"""
      )

    let decoder =
      Optional.Element.list(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors ->
      Assert.AreEqual<int>(2, errors.Length)
      Assert.IsTrue(errors |> List.exists(fun e -> e.index = Some 1))

  [<TestMethod>]
  member _.``Optional.Element.list collector overload returns None if child is missing``
    ()
    =
    use doc = XmlDocument.Parse("""<r><other>1</other></r>""")

    let decoder =
      Optional.Element.list(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``Required.Element.list collector overload decodes when present``() =
    use doc = XmlDocument.Parse("""<r><items><i>1</i><i>2</i></items></r>""")

    let decoder =
      Required.Element.list(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok values -> Assert.AreEqual<int list>([ 1; 2 ], values)
    | Error errors -> Assert.Fail(errors |> List.head |> (fun e -> e.message))

  [<TestMethod>]
  member _.``Required.Element.list collector overload collects multiple errors``
    ()
    =
    use doc =
      XmlDocument.Parse(
        """<r><items><i>1</i><i>oops</i><i>bad</i></items></r>"""
      )

    let decoder =
      Required.Element.list(
        "items",
        fun child -> Required.int child |> Result.mapError List.singleton
      )

    match decoder doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting collected errors.")
    | Error errors ->
      Assert.AreEqual<int>(2, errors.Length)
      Assert.IsTrue(errors |> List.exists(fun e -> e.index = Some 2))

  [<TestMethod>]
  member _.``Optional.map can decode a simple Map of strings``() =
    use doc =
      XmlDocument.Parse(
        """<v><database>postgres</database><port>5432</port></v>"""
      )

    match Optional.map Required.string doc.RootElement with
    | Ok(Some result) ->
      Assert.AreEqual<int>(2, result.Count)
      Assert.AreEqual<string>("postgres", result["database"])
      Assert.AreEqual<string>("5432", result["port"])
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.map returns None for nil``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilRoot)

    match Optional.map Required.string doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.map fails when encountering wrong type``() =
    use doc =
      XmlDocument.Parse(
        """<v><timeout>30</timeout><retries>invalid</retries></v>"""
      )

    match Optional.map Required.int doc.RootElement with
    | Ok _ -> Assert.Fail("Expecting an error but got success.")
    | Error err -> Assert.IsFalse(String.IsNullOrEmpty(err.message))

  [<TestMethod>]
  member _.``Optional.dict can decode a simple Dictionary of strings``() =
    use doc =
      XmlDocument.Parse(
        """<v><database>postgres</database><port>5432</port></v>"""
      )

    match Optional.dict Required.string doc.RootElement with
    | Ok(Some result) ->
      Assert.AreEqual<int>(2, result.Count)
      Assert.AreEqual<string>("postgres", result["database"])
      Assert.AreEqual<string>("5432", result["port"])
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.dict returns None for nil``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilRoot)

    match Optional.dict Required.string doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional.dict can decode empty elements``() =
    use doc = XmlDocument.Parse("""<v></v>""")

    match Optional.dict Required.string doc.RootElement with
    | Ok(Some result) -> Assert.AreEqual<int>(0, result.Count)
    | Ok None -> Assert.Fail("Expecting a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes optional primitives``() =
    use doc =
      XmlDocument.Parse(
        """<v><s>hi</s><i>42</i><n xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:nil="true" /></v>"""
      )

    let result = decode {
      let! s = Optional.Element.get ("s", Required.string) doc.RootElement
      let! i = Optional.Element.get ("i", Required.int) doc.RootElement
      let! missing = Optional.Element.get ("zzz", Required.int) doc.RootElement
      let! nil = Optional.Element.get ("n", Required.string) doc.RootElement
      return (s, i, missing, nil)
    }

    match result with
    | Ok(Some "hi", Some 42, None, None) -> ()
    | Ok _ -> Assert.Fail("Expecting (Some hi, Some 42, None, None).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes voptional primitives``() =
    use doc = XmlDocument.Parse("""<v><i>42</i></v>""")

    let result = decode {
      let! i = VOptional.Element.get ("i", Required.int) doc.RootElement
      let! missing = VOptional.Element.get ("zzz", Required.int) doc.RootElement
      return (i, missing)
    }

    match result with
    | Ok(ValueSome 42, ValueNone) -> ()
    | Ok _ -> Assert.Fail("Expecting (ValueSome 42, ValueNone).")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil time spans``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "t")

    match Required.Element.get ("t", Optional.timeSpan) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml does not fail on nil floats``() =
    use doc = XmlDocument.Parse(OptionalHelpers.nilElement "f")

    match Required.Element.get ("f", Optional.float) doc.RootElement with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expecting None but got a value.")
    | Error err -> Assert.Fail(err.message)
