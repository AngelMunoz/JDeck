namespace JDeck.MessagePack.Tests

open System
open System.Collections.Generic
open Microsoft.VisualStudio.TestTools.UnitTesting

open JDeck.MessagePack
open Nerdbank.MessagePack
open PolyType.ReflectionProvider

[<AutoOpen>]
module TestHelpers =
  type MeterReading = { Name: string; Value: int }

  type Coord = { X: int; Y: int }

  type Order = { Id: int; Item: Coord }

  let toBytes (value: MessagePackValue) =
    let serializer = MessagePackSerializer()

    let shape =
      ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

    let mutable outgoing = value
    serializer.Serialize(&outgoing, shape)

  let requireOk decoder value =
    match decoder value with
    | Ok decoded -> decoded
    | Error err ->
      Assert.Fail(err.message)
      failwith "unreachable"

  let coordEncoder: Encoder<Coord> =
    fun coord -> Encode.array [| Encode.int coord.X; Encode.int coord.Y |]

  let coordDecoder: Decoder<Coord> =
    fun value -> decode {
      let! x = Decode.decodeAt Required.int 0 value
      and! y = Decode.decodeAt Required.int 1 value
      return { X = x; Y = y }
    }

  let toRecordBytes<'T> (value: 'T) =
    let serializer = MessagePackSerializer()

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<'T>()

    let mutable outgoing = value
    serializer.Serialize(&outgoing, shape)

[<TestClass>]
type RequiredTests() =

  [<TestMethod>]
  member _.``Required decodes strings``() =
    Assert.AreEqual<string>(
      "Ada",
      requireOk Required.string (Encode.string "Ada")
    )

  [<TestMethod>]
  member _.``Required decodes true as boolean``() =
    Assert.AreEqual<bool>(
      true,
      requireOk Required.boolean (Encode.boolean true)
    )

  [<TestMethod>]
  member _.``Required decodes false as boolean``() =
    Assert.AreEqual<bool>(
      false,
      requireOk Required.boolean (Encode.boolean false)
    )

  [<TestMethod>]
  member _.``Required decodes characters``() =
    Assert.AreEqual<char>('a', requireOk Required.char (Encode.char 'a'))

  [<TestMethod>]
  member _.``Required decodes guids``() =
    let id = Guid.NewGuid()
    Assert.AreEqual<Guid>(id, requireOk Required.guid (Encode.guid id))

  [<TestMethod>]
  member _.``Required decodes binary``() =
    match Required.binary(Encode.binary [| 1uy; 2uy; 3uy |]) with
    | Ok decoded -> CollectionAssert.AreEqual([| 1uy; 2uy; 3uy |], decoded)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required decodes nil as unit``() =
    Assert.AreEqual<unit>((), requireOk Required.unit (Encode.nil()))

  [<TestMethod>]
  member _.``Required decodes bytes``() =
    Assert.AreEqual<byte>(255uy, requireOk Required.byte (Encode.byte 255uy))

  [<TestMethod>]
  member _.``Required decodes ints``() =
    Assert.AreEqual<int>(36, requireOk Required.int (Encode.int 36))

  [<TestMethod>]
  member _.``Required decodes int64s``() =
    Assert.AreEqual<int64>(9L, requireOk Required.int64 (Encode.int64 9L))

  [<TestMethod>]
  member _.``Required decodes floats``() =
    Assert.AreEqual<float>(1.5, requireOk Required.float (Encode.float 1.5))

  [<TestMethod>]
  member _.``Required decodes singles``() =
    Assert.AreEqual<single>(
      2.5f,
      requireOk Required.single (Encode.single 2.5f)
    )

  [<TestMethod>]
  member _.``Required decodes int16s``() =
    Assert.AreEqual<int16>(1000s, requireOk Required.int16 (Encode.int16 1000s))

  [<TestMethod>]
  member _.``Required decodes uint16s``() =
    Assert.AreEqual<uint16>(
      5000us,
      requireOk Required.uint16 (Encode.uint16 5000us)
    )

  [<TestMethod>]
  member _.``Required decodes uint32s``() =
    Assert.AreEqual<uint32>(
      4000000u,
      requireOk Required.uint32 (Encode.uint32 4000000u)
    )

  [<TestMethod>]
  member _.``Required decodes uint64s``() =
    Assert.AreEqual<uint64>(
      9000000000UL,
      requireOk Required.uint64 (Encode.uint64 9000000000UL)
    )

  [<TestMethod>]
  member _.``Required decodes sbytes``() =
    Assert.AreEqual<sbyte>(50y, requireOk Required.sbyte (Encode.sbyte 50y))

  [<TestMethod>]
  member _.``Required decodes decimals``() =
    Assert.AreEqual<decimal>(
      1234.56m,
      requireOk Required.decimal (Encode.decimal 1234.56m)
    )

  [<TestMethod>]
  member _.``Required decodes date times``() =
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)

    Assert.AreEqual<DateTime>(
      stamp,
      requireOk Required.dateTime (Encode.dateTime stamp)
    )

  [<TestMethod>]
  member _.``Required decodes date times from strings``() =
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)
    let text = stamp.ToString("o", Globalization.CultureInfo.InvariantCulture)

    Assert.AreEqual<DateTime>(
      stamp,
      requireOk Required.dateTime (Encode.string text)
    )

  [<TestMethod>]
  member _.``Required decodes date time offsets``() =
    let stamp = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours 2)

    Assert.AreEqual<DateTimeOffset>(
      stamp,
      requireOk Required.dateTimeOffset (Encode.dateTimeOffset stamp)
    )

  [<TestMethod>]
  member _.``Required decodes time spans from ticks``() =
    let span = TimeSpan(1, 2, 3)

    Assert.AreEqual<TimeSpan>(
      span,
      requireOk Required.timeSpan (Encode.timeSpan span)
    )

  [<TestMethod>]
  member _.``Required decodes time spans from strings``() =
    let span = TimeSpan(1, 2, 3)

    Assert.AreEqual<TimeSpan>(
      span,
      requireOk Required.timeSpan (Encode.string "01:02:03")
    )

  [<TestMethod>]
  member _.``Required decodes guids from strings``() =
    let id = Guid.NewGuid()

    Assert.AreEqual<Guid>(
      id,
      requireOk Required.guid (Encode.string(id.ToString()))
    )

  [<TestMethod>]
  member _.``Required decodes decimals from strings``() =
    Assert.AreEqual<decimal>(
      1234.56m,
      requireOk
        Required.decimal
        (Encode.string(
          1234.56m.ToString(Globalization.CultureInfo.InvariantCulture)
        ))
    )

  [<TestMethod>]
  member _.``Required decodes date time offsets from strings``() =
    let stamp = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours 2)
    let text = stamp.ToString("o", Globalization.CultureInfo.InvariantCulture)

    Assert.AreEqual<DateTimeOffset>(
      stamp,
      requireOk Required.dateTimeOffset (Encode.string text)
    )

  [<TestMethod>]
  member _.``Required int fails for a string value``() =
    match Required.int(Encode.string "nope") with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a string value.")
    | Error err ->
      Assert.AreEqual<MessagePackValueKind>(
        MessagePackValueKind.String,
        err.kind
      )

      Assert.IsTrue(err.message.Contains("Integer"))

  [<TestMethod>]
  member _.``Required string fails for an integer value``() =
    match Required.string(Encode.int 4) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an integer value.")
    | Error err -> Assert.IsTrue(err.message.Contains("String"))

  [<TestMethod>]
  member _.``Required boolean fails for an integer value``() =
    match Required.boolean(Encode.int 1) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an integer value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Boolean"))

  [<TestMethod>]
  member _.``Required guid fails for a non-guid string``() =
    match Required.guid(Encode.string "not-a-guid") with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a bad guid.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("Unable to decode a Guid"))

  [<TestMethod>]
  member _.``Required decimal fails for an integer value``() =
    match Required.decimal(Encode.int 4) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an integer value.")
    | Error err -> Assert.IsTrue(err.message.Contains("String"))

  [<TestMethod>]
  member _.``Required dateTime fails for an integer value``() =
    match Required.dateTime(Encode.int 4) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an integer value.")
    | Error err -> Assert.IsTrue(err.message.Contains("DateTime"))

  [<TestMethod>]
  member _.``Required map fails for an array value``() =
    match (Required.map Required.int) (Encode.array [| Encode.int 1 |]) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an array value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Map'"))

  [<TestMethod>]
  member _.``Required dict fails for an array value``() =
    match (Required.dict Required.int) (Encode.array [| Encode.int 1 |]) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an array value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Map'"))

  [<TestMethod>]
  member _.``Required map decodes a simple map``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.int 2 ]

    match (Required.map Required.int) value with
    | Ok decoded ->
      Assert.AreEqual<Map<string, int>>(Map.ofList [ "a", 1; "b", 2 ], decoded)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required map decodes nested maps``() =
    let value =
      Encode.entryMap [
        "one",
        Encode.entryMap [ "a", Encode.string "x"; "b", Encode.string "y" ]
        "two", Encode.entryMap [ "c", Encode.string "z" ]
      ]

    match (Required.map(Required.map Required.string)) value with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<string>("x", decoded.["one"].["a"])
      Assert.AreEqual<string>("z", decoded.["two"].["c"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required map fails on a wrong value type``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.string "oops" ]

    match (Required.map Required.int) value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a mixed map.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("Integer"))
      Assert.AreEqual<string option>(Some "b", err.property)

  [<TestMethod>]
  member _.``Required map decodes empty maps``() =
    match (Required.map Required.string) (Encode.entryMap []) with
    | Ok decoded -> Assert.AreEqual<int>(0, decoded.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required dict decodes a simple dictionary``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.int 2 ]

    match (Required.dict Required.int) value with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<int>(1, decoded.["a"])
      Assert.AreEqual<int>(2, decoded.["b"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required dict decodes nested dictionaries``() =
    let value =
      Encode.entryMap [
        "one", Encode.entryMap [ "a", Encode.string "x" ]
        "two", Encode.entryMap [ "b", Encode.string "y" ]
      ]

    match (Required.dict(Required.dict Required.string)) value with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<string>("x", decoded.["one"].["a"])
      Assert.AreEqual<string>("y", decoded.["two"].["b"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required dict fails on a wrong value type``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.string "oops" ]

    match (Required.dict Required.int) value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a mixed map.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("Integer"))
      Assert.AreEqual<string option>(Some "b", err.property)

  [<TestMethod>]
  member _.``Required dict decodes empty dictionaries``() =
    match (Required.dict Required.string) (Encode.entryMap []) with
    | Ok decoded -> Assert.AreEqual<int>(0, decoded.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map get reads fields``() =
    let value =
      Encode.entryMap [ "name", Encode.string "Ada"; "age", Encode.int 36 ]

    let personDecoder value = decode {
      let! name = Required.Map.get ("name", Required.string) value
      let! age = Required.Map.get ("age", Required.int) value
      return name, age
    }

    match personDecoder value with
    | Ok(name, age) ->
      Assert.AreEqual<string>("Ada", name)
      Assert.AreEqual<int>(36, age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map get fails for a missing key``() =
    let value = Encode.entryMap [ "name", Encode.string "Ada" ]

    match Required.Map.get ("age", Required.int) value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a missing key.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("Property 'age' not found"))
      Assert.AreEqual<string option>(Some "age", err.property)

  [<TestMethod>]
  member _.``Required Map get fails for a non-map parent``() =
    match
      Required.Map.get ("age", Required.int) (Encode.array [| Encode.int 1 |])
    with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an array parent.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Map'"))

  [<TestMethod>]
  member _.``Required Map get decodes a nested record``() =
    let value =
      Encode.entryMap [
        "name", Encode.string "Ada"
        "address",
        Encode.entryMap [ "city", Encode.string "London"; "zip", Encode.int 7 ]
      ]

    let addressDecoder value = decode {
      let! city = Required.Map.get ("city", Required.string) value
      and! zip = Required.Map.get ("zip", Required.int) value
      return city, zip
    }

    let personDecoder value = decode {
      let! name = Required.Map.get ("name", Required.string) value
      and! address = Required.Map.get ("address", addressDecoder) value
      return name, address
    }

    match personDecoder value with
    | Ok(name, (city, zip)) ->
      Assert.AreEqual<string>("Ada", name)
      Assert.AreEqual<string>("London", city)
      Assert.AreEqual<int>(7, zip)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Array at reads an element``() =
    let numbers = Encode.sequence([ 10; 20; 30 ], Encode.int)

    match Required.Array.at (1, Required.int) numbers with
    | Ok second -> Assert.AreEqual<int>(20, second)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Array at fails for a missing index``() =
    match
      Required.Array.at (3, Required.int) (Encode.sequence([ 1 ], Encode.int))
    with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a missing index.")
    | Error err -> Assert.AreEqual<int option>(Some 3, err.index)

  [<TestMethod>]
  member _.``Required Array tryAt returns None for a missing index``() =
    match
      Required.Array.tryAt
        (5, Required.int)
        (Encode.sequence([ 1 ], Encode.int))
    with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Array tryAt returns Some for a present index``() =
    match
      Required.Array.tryAt
        (0, Required.int)
        (Encode.sequence([ 1 ], Encode.int))
    with
    | Ok(Some value) -> Assert.AreEqual<int>(1, value)
    | Ok None -> Assert.Fail("Expected Some for a present index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map seq reads sequences``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    match Required.Map.seq ("scores", Required.int) value with
    | Ok scores -> Assert.AreEqual<int>(6, scores |> Seq.sum)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map list reads lists``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    match Required.Map.list ("scores", Required.int) value with
    | Ok scores -> Assert.AreEqual<int list>([ 1; 2; 3 ], scores)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map array reads arrays``() =
    let value =
      Encode.entryMap [ "tags", Encode.sequence([ "a"; "b" ], Encode.string) ]

    match Required.Map.array ("tags", Required.string) value with
    | Ok tags -> CollectionAssert.AreEqual([| "a"; "b" |], tags)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map map reads maps``() =
    let value =
      Encode.entryMap [ "props", Encode.entryMap [ "x", Encode.int 1 ] ]

    match Required.Map.map ("props", Required.int) value with
    | Ok props ->
      Assert.AreEqual<Map<string, int>>(Map.ofList [ "x", 1 ], props)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map map reads nested maps``() =
    let value =
      Encode.entryMap [
        "outer",
        Encode.entryMap [ "inner", Encode.entryMap [ "x", Encode.string "y" ] ]
      ]

    match Required.Map.map ("outer", Required.map Required.string) value with
    | Ok outer -> Assert.AreEqual<string>("y", outer.["inner"].["x"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map map reads empty maps``() =
    let value = Encode.entryMap [ "empty", Encode.entryMap [] ]

    match Required.Map.map ("empty", Required.int) value with
    | Ok decoded -> Assert.AreEqual<int>(0, decoded.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map map fails on a wrong value type``() =
    let value =
      Encode.entryMap [
        "mixed",
        Encode.entryMap [ "valid", Encode.int 1; "bad", Encode.string "x" ]
      ]

    match Required.Map.map ("mixed", Required.int) value with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error err -> Assert.IsTrue(err.message.Contains("Integer"))

  [<TestMethod>]
  member _.``Required Map dict reads dictionaries``() =
    let value =
      Encode.entryMap [ "props", Encode.entryMap [ "x", Encode.int 10 ] ]

    match Required.Map.dict ("props", Required.int) value with
    | Ok props -> Assert.AreEqual<int>(10, props.["x"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map dict fails on a wrong value type``() =
    let value =
      Encode.entryMap [
        "mixed",
        Encode.entryMap [ "valid", Encode.int 1; "bad", Encode.string "x" ]
      ]

    match Required.Map.dict ("mixed", Required.int) value with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error err -> Assert.IsTrue(err.message.Contains("Integer"))

  [<TestMethod>]
  member _.``Required Map dict reads empty dictionaries``() =
    let value = Encode.entryMap [ "empty", Encode.entryMap [] ]

    match Required.Map.dict ("empty", Required.int) value with
    | Ok decoded -> Assert.AreEqual<int>(0, decoded.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map list reads lists of complex objects``() =
    let itemDecoder value = decode {
      let! id = Required.Map.get ("id", Required.int) value
      and! name = Required.Map.get ("name", Required.string) value
      return {| id = id; name = name |}
    }

    let value =
      Encode.entryMap [
        "items",
        Encode.sequence(
          [
            Encode.entryMap [ "id", Encode.int 1; "name", Encode.string "a" ]
            Encode.entryMap [ "id", Encode.int 2; "name", Encode.string "b" ]
          ],
          id
        )
      ]

    match Required.Map.list ("items", itemDecoder) value with
    | Ok items ->
      Assert.AreEqual<int>(2, items.Length)
      Assert.AreEqual<int>(1, items.[0].id)
      Assert.AreEqual<string>("a", items.[0].name)
      Assert.AreEqual<int>(2, items.[1].id)
      Assert.AreEqual<string>("b", items.[1].name)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map get collector overload collects a missing key``() =
    let value = Encode.entryMap [ "a", Encode.int 1 ]

    let decoder =
      Required.Map.get(
        "missing",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected a missing-key error.")
    | Error errs ->
      Assert.AreEqual<int>(1, errs.Length)
      Assert.AreEqual<string option>(Some "missing", errs.Head.property)

  [<TestMethod>]
  member _.``Required Map seq collector overload decodes sequences``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    let decoder =
      Required.Map.seq(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok scores -> Assert.AreEqual<int>(6, scores |> Seq.sum)
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Required Map seq collector overload collects multiple errors``() =
    let value =
      Encode.entryMap [
        "scores",
        Encode.array [| Encode.int 1; Encode.string "x"; Encode.string "y" |]
      ]

    let decoder =
      Required.Map.seq(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected collected errors for a mixed array.")
    | Error errs -> Assert.AreEqual<int>(2, errs.Length)

  [<TestMethod>]
  member _.``Required Map seq collector overload fails for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Required.Map.seq(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error errs ->
      Assert.AreEqual<int>(1, errs.Length)
      Assert.IsTrue(errs.Head.message.Contains("Property 'scores' not found"))

  [<TestMethod>]
  member _.``Required Map list collector overload decodes lists``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    let decoder =
      Required.Map.list(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok scores -> Assert.AreEqual<int list>([ 1; 2; 3 ], scores)
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Required Map list collector overload collects multiple errors``() =
    let value =
      Encode.entryMap [
        "scores",
        Encode.array [| Encode.int 1; Encode.string "x"; Encode.string "y" |]
      ]

    let decoder =
      Required.Map.list(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected collected errors for a mixed array.")
    | Error errs -> Assert.AreEqual<int>(2, errs.Length)

  [<TestMethod>]
  member _.``Required Map list collector overload fails for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Required.Map.list(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error errs ->
      Assert.AreEqual<int>(1, errs.Length)
      Assert.IsTrue(errs.Head.message.Contains("Property 'scores' not found"))

  [<TestMethod>]
  member _.``Required Map array collector overload decodes arrays``() =
    let value =
      Encode.entryMap [ "tags", Encode.sequence([ "a"; "b" ], Encode.string) ]

    let decoder =
      Required.Map.array(
        "tags",
        fun item -> Required.string item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok tags -> CollectionAssert.AreEqual([| "a"; "b" |], tags)
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Required Map map collector overload decodes maps``() =
    let value =
      Encode.entryMap [
        "props", Encode.entryMap [ "a", Encode.int 1; "b", Encode.int 2 ]
      ]

    let decoder =
      Required.Map.map(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok decoded ->
      Assert.AreEqual<Map<string, int>>(Map.ofList [ "a", 1; "b", 2 ], decoded)
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Required Map map collector overload collects multiple errors``() =
    let value =
      Encode.entryMap [
        "props",
        Encode.entryMap [
          "a", Encode.int 1
          "b", Encode.string "oops"
          "c", Encode.int 3
          "d", Encode.string "bad"
        ]
      ]

    let decoder =
      Required.Map.map(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected errors but got success.")
    | Error errors ->
      Assert.AreEqual<int>(2, errors.Length)
      Assert.IsTrue(errors |> List.exists(fun e -> e.property = Some "b"))
      Assert.IsTrue(errors |> List.exists(fun e -> e.property = Some "d"))

  [<TestMethod>]
  member _.``Required Map map collector overload fails for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Required.Map.map(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error errors ->
      Assert.AreEqual<int>(1, errors.Length)
      Assert.IsTrue(errors.Head.message.Contains("Property 'props' not found"))

  [<TestMethod>]
  member _.``Required Map dict collector overload decodes dictionaries``() =
    let value =
      Encode.entryMap [
        "props", Encode.entryMap [ "x", Encode.int 10; "y", Encode.int 20 ]
      ]

    let decoder =
      Required.Map.dict(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<int>(10, decoded.["x"])
      Assert.AreEqual<int>(20, decoded.["y"])
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Required Map dict collector overload collects multiple errors``() =
    let value =
      Encode.entryMap [
        "props",
        Encode.entryMap [
          "x", Encode.int 10
          "y", Encode.string "bad"
          "z", Encode.int 30
          "w", Encode.string "oops"
        ]
      ]

    let decoder =
      Required.Map.dict(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected errors but got success.")
    | Error errors ->
      Assert.AreEqual<int>(2, errors.Length)
      Assert.IsTrue(errors |> List.exists(fun e -> e.property = Some "y"))
      Assert.IsTrue(errors |> List.exists(fun e -> e.property = Some "w"))

  [<TestMethod>]
  member _.``Required Map dict collector overload fails for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Required.Map.dict(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error errors ->
      Assert.AreEqual<int>(1, errors.Length)
      Assert.IsTrue(errors.Head.message.Contains("Property 'props' not found"))

  [<TestMethod>]
  member _.``Required Map map collector overload reads nested maps``() =
    let value =
      Encode.entryMap [
        "users",
        Encode.entryMap [
          "user1", Encode.entryMap [ "name", Encode.string "Ada" ]
          "user2", Encode.entryMap [ "name", Encode.string "Grace" ]
        ]
      ]

    let decoder value =
      Required.Map.map ("users", Required.map Required.string) value
      |> Result.mapError List.singleton

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok users ->
      Assert.AreEqual<int>(2, users.Count)
      Assert.AreEqual<string>("Ada", users.["user1"].["name"])
      Assert.AreEqual<string>("Grace", users.["user2"].["name"])
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Required Array at collector overload collects an error``() =
    let value = Encode.sequence([ 1; 2 ], Encode.int)

    let decoder =
      Required.Array.at(
        5,
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected an out-of-range error.")
    | Error errs -> Assert.AreEqual<int>(1, errs.Length)
