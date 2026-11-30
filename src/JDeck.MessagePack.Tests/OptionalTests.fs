namespace JDeck.MessagePack.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open JDeck.MessagePack
open Nerdbank.MessagePack

[<TestClass>]
type OptionalTests() =

  [<TestMethod>]
  member _.``Optional returns None for a Nil string``() =
    match Optional.string MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil boolean``() =
    match Optional.boolean MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil character``() =
    match Optional.char MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil guid``() =
    match Optional.guid MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil binary``() =
    match Optional.binary MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil byte``() =
    match Optional.byte MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil int``() =
    match Optional.int MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil int64``() =
    match Optional.int64 MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil float``() =
    match Optional.float MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil single``() =
    match Optional.single MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil int16``() =
    match Optional.int16 MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil uint16``() =
    match Optional.uint16 MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil uint32``() =
    match Optional.uint32 MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil uint64``() =
    match Optional.uint64 MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil sbyte``() =
    match Optional.sbyte MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil date time``() =
    match Optional.dateTime MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional returns None for a Nil time span``() =
    match Optional.timeSpan MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional unit returns Some for a Nil value``() =
    // Optional.unit lifts Required.unit, so Nil decodes to Some ().
    match Optional.unit MessagePackValue.Nil with
    | Ok(Some value) -> Assert.AreEqual((), value)
    | Ok None -> Assert.Fail("Expected Some for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decimal returns None for a Nil value``() =
    match Optional.decimal MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional dateTimeOffset returns None for a Nil value``() =
    match Optional.dateTimeOffset MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes strings``() =
    match Optional.string(Encode.string "Ada") with
    | Ok(Some value) -> Assert.AreEqual<string>("Ada", value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes false as boolean``() =
    match Optional.boolean(Encode.boolean false) with
    | Ok(Some value) -> Assert.IsFalse value
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes characters``() =
    match Optional.char(Encode.char 'z') with
    | Ok(Some value) -> Assert.AreEqual<char>('z', value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes guids``() =
    let expected = Guid.NewGuid()

    match Optional.guid(Encode.guid expected) with
    | Ok(Some actual) -> Assert.AreEqual<Guid>(expected, actual)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes binary``() =
    match Optional.binary(Encode.binary [| 9uy; 8uy |]) with
    | Ok(Some decoded) -> CollectionAssert.AreEqual([| 9uy; 8uy |], decoded)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes bytes``() =
    match Optional.byte(Encode.byte 10uy) with
    | Ok(Some value) -> Assert.AreEqual<byte>(10uy, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes ints``() =
    match Optional.int(Encode.int 10) with
    | Ok(Some value) -> Assert.AreEqual<int>(10, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes int64s``() =
    match Optional.int64(Encode.int64 10L) with
    | Ok(Some value) -> Assert.AreEqual<int64>(10L, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes floats``() =
    match Optional.float(Encode.float 10.0) with
    | Ok(Some value) -> Assert.AreEqual<float>(10.0, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes singles``() =
    match Optional.single(Encode.single 3.14f) with
    | Ok(Some value) -> Assert.AreEqual<single>(3.14f, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes int16s``() =
    match Optional.int16(Encode.int16 1000s) with
    | Ok(Some value) -> Assert.AreEqual<int16>(1000s, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes uint16s``() =
    match Optional.uint16(Encode.uint16 5000us) with
    | Ok(Some value) -> Assert.AreEqual<uint16>(5000us, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes uint32s``() =
    match Optional.uint32(Encode.uint32 4000000u) with
    | Ok(Some value) -> Assert.AreEqual<uint32>(4000000u, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes uint64s``() =
    match Optional.uint64(Encode.uint64 9000000000UL) with
    | Ok(Some value) -> Assert.AreEqual<uint64>(9000000000UL, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes sbytes``() =
    match Optional.sbyte(Encode.sbyte 50y) with
    | Ok(Some value) -> Assert.AreEqual<sbyte>(50y, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes decimals``() =
    match Optional.decimal(Encode.decimal 1234.56m) with
    | Ok(Some value) -> Assert.AreEqual<decimal>(1234.56m, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes date times``() =
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)

    match Optional.dateTime(Encode.dateTime stamp) with
    | Ok(Some value) -> Assert.AreEqual<DateTime>(stamp, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes date time offsets``() =
    let stamp = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours 2)

    match Optional.dateTimeOffset(Encode.dateTimeOffset stamp) with
    | Ok(Some value) -> Assert.AreEqual<DateTimeOffset>(stamp, value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes time spans``() =
    match Optional.timeSpan(Encode.timeSpan(TimeSpan(1, 2, 3))) with
    | Ok(Some value) -> Assert.AreEqual<TimeSpan>(TimeSpan(1, 2, 3), value)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional decodes guids from strings``() =
    let expected = Guid.NewGuid()

    match Optional.guid(Encode.string(expected.ToString())) with
    | Ok(Some actual) -> Assert.AreEqual<Guid>(expected, actual)
    | Ok None -> Assert.Fail("Expected a value but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional fails for an int from a string``() =
    match Optional.int(Encode.string "nope") with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a string value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Integer"))

  [<TestMethod>]
  member _.``VOptional decodes strings``() =
    match VOptional.string(Encode.string "hi") with
    | Ok(ValueSome decoded) -> Assert.AreEqual<string>("hi", decoded)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a string value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional returns ValueNone for a Nil string``() =
    match VOptional.string MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decodes ints``() =
    match VOptional.int(Encode.int 7) with
    | Ok(ValueSome decoded) -> Assert.AreEqual<int>(7, decoded)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for an integer value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional returns ValueNone for a Nil int``() =
    match VOptional.int MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decodes decimals``() =
    match VOptional.decimal(Encode.decimal 1.5m) with
    | Ok(ValueSome decoded) -> Assert.AreEqual<decimal>(1.5m, decoded)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a decimal value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decimal returns ValueNone for a Nil value``() =
    match VOptional.decimal MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decodes booleans``() =
    match VOptional.boolean(Encode.boolean true) with
    | Ok(ValueSome decoded) -> Assert.IsTrue decoded
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a boolean value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional returns ValueNone for a Nil boolean``() =
    match VOptional.boolean MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decodes characters``() =
    match VOptional.char(Encode.char 'q') with
    | Ok(ValueSome decoded) -> Assert.AreEqual<char>('q', decoded)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a char value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional returns ValueNone for a Nil character``() =
    match VOptional.char MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decodes guids``() =
    let id = Guid.NewGuid()

    match VOptional.guid(Encode.guid id) with
    | Ok(ValueSome decoded) -> Assert.AreEqual<Guid>(id, decoded)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a guid value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional returns ValueNone for a Nil guid``() =
    match VOptional.guid MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decodes date times``() =
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)

    match VOptional.dateTime(Encode.dateTime stamp) with
    | Ok(ValueSome decoded) -> Assert.AreEqual<DateTime>(stamp, decoded)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a date time.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional returns ValueNone for a Nil date time``() =
    match VOptional.dateTime MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional decodes time spans``() =
    match VOptional.timeSpan(Encode.timeSpan(TimeSpan(1, 2, 3))) with
    | Ok(ValueSome decoded) ->
      Assert.AreEqual<TimeSpan>(TimeSpan(1, 2, 3), decoded)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a time span.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional returns ValueNone for a Nil time span``() =
    match VOptional.timeSpan MessagePackValue.Nil with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional Map array reads present arrays``() =
    let value =
      Encode.entryMap [ "tags", Encode.sequence([ "a"; "b" ], Encode.string) ]

    match VOptional.Map.array ("tags", Required.string) value with
    | Ok(ValueSome tags) -> CollectionAssert.AreEqual([| "a"; "b" |], tags)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional Map array returns ValueNone for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    match VOptional.Map.array ("tags", Required.string) value with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map get returns a present value``() =
    let value = Encode.entryMap [ "name", Encode.string "Ada" ]

    match Optional.Map.get ("name", Required.string) value with
    | Ok(Some name) -> Assert.AreEqual<string>("Ada", name)
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map get returns None for a missing key``() =
    let value = Encode.entryMap [ "name", Encode.string "Ada" ]

    match Optional.Map.get ("missing", Required.string) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map get returns None for a Nil value``() =
    match Optional.Map.get ("name", Required.string) MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map get returns None for a Nil entry``() =
    // A present Nil entry is Nil, like a missing key and a Nil parent.
    // The collect-errors overload has always returned None here, and
    // Optional.Map.seq/list/map pin the same rule for their entries.
    let value = Encode.entryMap [ "name", MessagePackValue.Nil ]

    match Optional.Map.get ("name", Required.string) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil entry.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required Map get with an Optional decoder reads Nil entries``() =
    let value = Encode.entryMap [ "value", MessagePackValue.Nil ]

    match Required.Map.get ("value", Optional.int) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil entry.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map get fails for a non-map parent``() =
    match Optional.Map.get ("name", Required.string) (Encode.int 4) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an integer parent.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Map'"))

  [<TestMethod>]
  member _.``Optional Map seq returns present sequences``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    match Optional.Map.seq ("scores", Required.int) value with
    | Ok(Some scores) -> Assert.AreEqual<int>(6, scores |> Seq.sum)
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map seq returns None for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    match Optional.Map.seq ("scores", Required.int) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map list returns present lists``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    match Optional.Map.list ("scores", Required.int) value with
    | Ok(Some scores) -> Assert.AreEqual<int list>([ 1; 2; 3 ], scores)
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map list returns None for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    match Optional.Map.list ("scores", Required.int) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map list returns None for a Nil entry``() =
    let value = Encode.entryMap [ "scores", MessagePackValue.Nil ]

    match Optional.Map.list ("scores", Required.int) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil entry.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map array returns present arrays``() =
    let value =
      Encode.entryMap [ "tags", Encode.sequence([ "a"; "b" ], Encode.string) ]

    match Optional.Map.array ("tags", Required.string) value with
    | Ok(Some tags) -> CollectionAssert.AreEqual([| "a"; "b" |], tags)
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map array returns None for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    match Optional.Map.array ("tags", Required.string) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map map returns present maps``() =
    let value =
      Encode.entryMap [ "props", Encode.entryMap [ "x", Encode.int 1 ] ]

    match Optional.Map.map ("props", Required.int) value with
    | Ok(Some props) ->
      Assert.AreEqual<Map<string, int>>(Map.ofList [ "x", 1 ], props)
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map map returns None for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    match Optional.Map.map ("props", Required.int) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map map returns None for a Nil entry``() =
    let value = Encode.entryMap [ "props", MessagePackValue.Nil ]

    match Optional.Map.map ("props", Required.int) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil entry.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map dict returns present dictionaries``() =
    let value =
      Encode.entryMap [ "props", Encode.entryMap [ "x", Encode.int 10 ] ]

    match Optional.Map.dict ("props", Required.int) value with
    | Ok(Some props) -> Assert.AreEqual<int>(10, props.["x"])
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map dict returns None for a missing key``() =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    match Optional.Map.dict ("props", Required.int) value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Array at returns a present element``() =
    let numbers = Encode.sequence([ 10; 20 ], Encode.int)

    match Optional.Array.at (1, Required.int) numbers with
    | Ok(Some second) -> Assert.AreEqual<int>(20, second)
    | Ok None -> Assert.Fail("Expected Some for a present index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Array at returns None for a missing index``() =
    let numbers = Encode.sequence([ 10 ], Encode.int)

    match Optional.Array.at (5, Required.int) numbers with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Array at returns None for a Nil value``() =
    match Optional.Array.at (0, Required.int) MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Array at returns None for a Nil element``() =
    let numbers = Encode.array [| Encode.int 1; MessagePackValue.Nil |]

    match Optional.Array.at (1, Required.int) numbers with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil element.")
    | Error err -> Assert.Fail(err.message)

    match VOptional.Array.at (1, Required.int) numbers with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a Nil element.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional Array at returns a present element``() =
    let numbers = Encode.sequence([ 10; 20 ], Encode.int)

    match VOptional.Array.at (0, Required.int) numbers with
    | Ok(ValueSome first) -> Assert.AreEqual<int>(10, first)
    | Ok ValueNone -> Assert.Fail("Expected ValueSome for a present index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``VOptional Array at returns ValueNone for a missing index``() =
    let numbers = Encode.sequence([ 10 ], Encode.int)

    match VOptional.Array.at (5, Required.int) numbers with
    | Ok ValueNone -> ()
    | Ok(ValueSome _) -> Assert.Fail("Expected ValueNone for a missing index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional list decodes arrays with Nil elements``() =
    let value =
      Encode.array [| Encode.int 1; MessagePackValue.Nil; Encode.int 3 |]

    match Decode.list (fun _ item -> Optional.int item) value with
    | Ok decoded ->
      Assert.AreEqual<int option list>([ Some 1; None; Some 3 ], decoded)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional sequence decodes arrays with Nil elements``() =
    let value =
      Encode.array [| Encode.int 1; MessagePackValue.Nil; Encode.int 3 |]

    match Decode.sequence (fun _ item -> Optional.int item) value with
    | Ok decoded ->
      Assert.AreEqual<int option list>(
        [ Some 1; None; Some 3 ],
        decoded |> List.ofSeq
      )
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map list decodes complex objects with missing fields``() =
    let addressDecoder value = decode {
      let! city = Required.Map.get ("city", Required.string) value
      and! zip = Optional.Map.get ("zip", Required.int) value
      return {| city = city; zip = zip |}
    }

    let value =
      Encode.entryMap [
        "addresses",
        Encode.sequence(
          [
            Encode.entryMap [
              "city", Encode.string "York"
              "zip", Encode.int 1
            ]
            Encode.entryMap [ "city", Encode.string "Leeds" ]
          ],
          id
        )
      ]

    match Optional.Map.list ("addresses", addressDecoder) value with
    | Ok(Some addresses) ->
      Assert.AreEqual<int>(2, addresses.Length)
      Assert.AreEqual<string>("York", addresses.[0].city)
      Assert.AreEqual<int option>(Some 1, addresses.[0].zip)
      Assert.AreEqual<string>("Leeds", addresses.[1].city)
      Assert.AreEqual<int option>(None, addresses.[1].zip)
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional map decodes a simple map``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.int 2 ]

    match (Optional.map Required.int) value with
    | Ok(Some decoded) ->
      Assert.AreEqual<Map<string, int>>(Map.ofList [ "a", 1; "b", 2 ], decoded)
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional map returns None for Nil``() =
    match (Optional.map Required.int) MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None but got Some.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional map fails on a wrong value type``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.string "oops" ]

    match (Optional.map Required.int) value with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error err -> Assert.IsTrue(err.message.Contains("Integer"))

  [<TestMethod>]
  member _.``Optional map decodes empty maps``() =
    match (Optional.map Required.string) (Encode.entryMap []) with
    | Ok(Some decoded) -> Assert.AreEqual<int>(0, decoded.Count)
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional dict decodes a simple dictionary``() =
    let value = Encode.entryMap [ "x", Encode.int 10; "y", Encode.int 20 ]

    match (Optional.dict Required.int) value with
    | Ok(Some decoded) ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<int>(10, decoded.["x"])
      Assert.AreEqual<int>(20, decoded.["y"])
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional dict returns None for Nil``() =
    match (Optional.dict Required.int) MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None but got Some.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional dict fails on a wrong value type``() =
    let value = Encode.entryMap [ "x", Encode.int 10; "y", Encode.string "bad" ]

    match (Optional.dict Required.int) value with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error err -> Assert.IsTrue(err.message.Contains("Integer"))

  [<TestMethod>]
  member _.``Optional dict decodes empty dictionaries``() =
    match (Optional.dict Required.string) (Encode.entryMap []) with
    | Ok(Some decoded) -> Assert.AreEqual<int>(0, decoded.Count)
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Optional Map seq collector overload decodes sequences``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    let decoder =
      Optional.Map.seq(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok(Some scores) -> Assert.AreEqual<int>(6, scores |> Seq.sum)
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map seq collector overload collects multiple errors``() =
    let value =
      Encode.entryMap [
        "scores",
        Encode.array [| Encode.int 1; Encode.string "x"; Encode.string "y" |]
      ]

    let decoder =
      Optional.Map.seq(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected errors but got success.")
    | Error errs -> Assert.AreEqual<int>(2, errs.Length)

  [<TestMethod>]
  member _.``Optional Map seq collector overload returns None for a missing key``
    ()
    =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Optional.Map.seq(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None but got Some.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map list collector overload decodes lists``() =
    let value =
      Encode.entryMap [ "scores", Encode.sequence([ 1; 2; 3 ], Encode.int) ]

    let decoder =
      Optional.Map.list(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok(Some scores) -> Assert.AreEqual<int list>([ 1; 2; 3 ], scores)
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map list collector overload collects multiple errors``() =
    let value =
      Encode.entryMap [
        "scores",
        Encode.array [| Encode.int 1; Encode.string "x"; Encode.string "y" |]
      ]

    let decoder =
      Optional.Map.list(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok _ -> Assert.Fail("Expected errors but got success.")
    | Error errs -> Assert.AreEqual<int>(2, errs.Length)

  [<TestMethod>]
  member _.``Optional Map list collector overload returns None for a missing key``
    ()
    =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Optional.Map.list(
        "scores",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None but got Some.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map map collector overload decodes maps``() =
    let value =
      Encode.entryMap [
        "props", Encode.entryMap [ "a", Encode.int 1; "b", Encode.int 2 ]
      ]

    let decoder =
      Optional.Map.map(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok(Some decoded) ->
      Assert.AreEqual<Map<string, int>>(Map.ofList [ "a", 1; "b", 2 ], decoded)
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map map collector overload collects multiple errors``() =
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
      Optional.Map.map(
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
  member _.``Optional Map map collector overload returns None for a missing key``
    ()
    =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Optional.Map.map(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None but got Some.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map dict collector overload decodes dictionaries``() =
    let value =
      Encode.entryMap [
        "props", Encode.entryMap [ "x", Encode.int 10; "y", Encode.int 20 ]
      ]

    let decoder =
      Optional.Map.dict(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok(Some decoded) ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<int>(10, decoded.["x"])
      Assert.AreEqual<int>(20, decoded.["y"])
    | Ok None -> Assert.Fail("Expected Some but got None.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map dict collector overload collects multiple errors``() =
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
      Optional.Map.dict(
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
  member _.``Optional Map dict collector overload returns None for a missing key``
    ()
    =
    let value = Encode.entryMap [ "other", Encode.string "value" ]

    let decoder =
      Optional.Map.dict(
        "props",
        fun _key entry -> Required.int entry |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None but got Some.")
    | Error errs -> Assert.Fail(errs.Head.message)

  [<TestMethod>]
  member _.``Optional Map get collector overload returns None for a missing key``
    ()
    =
    let value = Encode.entryMap [ "name", Encode.string "Ada" ]

    let decoder =
      Optional.Map.get(
        "missing",
        fun item -> Required.int item |> Result.mapError List.singleton
      )

    match Decoding.fromBytesCol(toBytes value, decoder) with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None but got Some.")
    | Error errs -> Assert.Fail(errs.Head.message)
