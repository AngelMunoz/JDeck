namespace JDeck.MessagePack.Tests

open System
open System.Collections.Generic
open Microsoft.VisualStudio.TestTools.UnitTesting

open JDeck.MessagePack
open Nerdbank.MessagePack
open PolyType.ReflectionProvider

[<TestClass>]
type AutoTests() =

  [<TestMethod>]
  member _.``auto deserializes a record from bytes``() =
    let bytes = toRecordBytes { Name = "temp"; Value = 21 }

    match Decoding.auto bytes with
    | Ok back ->
      Assert.AreEqual<string>("temp", back.Name)
      Assert.AreEqual<int>(21, back.Value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``autoWithShape deserializes a record from bytes``() =
    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<MeterReading>()
    let bytes = toRecordBytes { Name = "temp"; Value = 21 }

    match Decoding.autoWithShape(shape, bytes) with
    | Ok back ->
      Assert.AreEqual<string>("temp", back.Name)
      Assert.AreEqual<int>(21, back.Value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto deserializes a Map of strings``() =
    let value =
      Encode.entryMap [
        "database", Encode.string "postgres"
        "port", Encode.string "5432"
      ]

    match Decoding.auto<Map<string, string>>(toBytes value) with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<string>("postgres", decoded.["database"])
      Assert.AreEqual<string>("5432", decoded.["port"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto deserializes a Map of integers``() =
    let value =
      Encode.entryMap [ "timeout", Encode.int 30; "retries", Encode.int 5 ]

    match Decoding.auto<Map<string, int>>(toBytes value) with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<int>(30, decoded.["timeout"])
      Assert.AreEqual<int>(5, decoded.["retries"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto deserializes nested maps``() =
    let value =
      Encode.entryMap [
        "one", Encode.entryMap [ "a", Encode.string "x" ]
        "two", Encode.entryMap [ "b", Encode.string "y" ]
      ]

    match Decoding.auto<Map<string, Map<string, string>>>(toBytes value) with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<string>("x", decoded.["one"].["a"])
      Assert.AreEqual<string>("y", decoded.["two"].["b"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto deserializes empty maps``() =
    match Decoding.auto<Map<string, string>>(toBytes(Encode.entryMap [])) with
    | Ok decoded -> Assert.AreEqual<int>(0, decoded.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto fails gracefully for mixed value types``() =
    let value =
      Encode.entryMap [ "timeout", Encode.int 30; "bad", Encode.string "x" ]

    match Decoding.auto<Map<string, int>>(toBytes value) with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error err -> Assert.IsTrue(err.message.Length > 0)

  [<TestMethod>]
  member _.``auto deserializes dictionaries``() =
    let value = Encode.entryMap [ "x", Encode.int 10; "y", Encode.int 20 ]

    match Decoding.auto<Dictionary<string, int>>(toBytes value) with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<int>(10, decoded.["x"])
      Assert.AreEqual<int>(20, decoded.["y"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto deserializes nested dictionaries``() =
    let value =
      Encode.entryMap [ "one", Encode.entryMap [ "a", Encode.string "x" ] ]

    match
      Decoding.auto<Dictionary<string, Dictionary<string, string>>>(
        toBytes value
      )
    with
    | Ok decoded ->
      Assert.AreEqual<int>(1, decoded.Count)
      Assert.AreEqual<string>("x", decoded.["one"].["a"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto deserializes arrays of maps``() =
    let value =
      Encode.sequence(
        [
          Encode.entryMap [ "a", Encode.string "x" ]
          Encode.entryMap [ "b", Encode.string "y" ]
        ],
        id
      )

    match Decoding.auto<Map<string, string> array>(toBytes value) with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Length)
      Assert.AreEqual<string>("x", decoded.[0].["a"])
      Assert.AreEqual<string>("y", decoded.[1].["b"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto returns Error for garbage bytes``() =
    match Decoding.auto<MeterReading> [| 0xC1uy |] with
    | Ok _ -> Assert.Fail("Expected garbage bytes to fail.")
    | Error err ->
      Assert.AreEqual<MessagePackValue>(MessagePackValue.Nil, err.value)

  [<TestMethod>]
  member _.``autoWithShape returns Error for garbage bytes``() =
    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<MeterReading>()

    match Decoding.autoWithShape(shape, [| 0xC1uy |]) with
    | Ok _ -> Assert.Fail("Expected garbage bytes to fail.")
    | Error err ->
      Assert.AreEqual<MessagePackValue>(MessagePackValue.Nil, err.value)

  [<TestMethod>]
  member _.``auto with serializer decodes a nested manual codec``() =
    // A record field uses a manual codec inside an automatically
    // serialized parent through the configured serializer.
    let serializer =
      Codec.useCodec (MessagePackSerializer()) (coordEncoder, coordDecoder)

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Order>()
    let mutable outgoing = { Id = 7; Item = { X = 3; Y = 4 } }
    let bytes: byte array = serializer.Serialize(&outgoing, shape)

    match Decoding.auto<Order>(serializer, bytes) with
    | Ok back ->
      Assert.AreEqual<int>(7, back.Id)
      Assert.AreEqual<Coord>({ X = 3; Y = 4 }, back.Item)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``autoWithShape with serializer decodes a nested manual codec``() =
    let serializer =
      Codec.useCodec (MessagePackSerializer()) (coordEncoder, coordDecoder)

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Order>()
    let mutable outgoing = { Id = 7; Item = { X = 3; Y = 4 } }
    let bytes: byte array = serializer.Serialize(&outgoing, shape)

    match Decoding.autoWithShape(serializer, shape, bytes) with
    | Ok back ->
      Assert.AreEqual<int>(7, back.Id)
      Assert.AreEqual<Coord>({ X = 3; Y = 4 }, back.Item)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto with serializer decodes a map of manual codecs``() =
    let serializer = Codec.useDecoder (MessagePackSerializer()) coordDecoder

    let shape =
      ReflectionTypeShapeProvider.Default.GetTypeShape<Map<string, Coord>>()

    let payload =
      Encode.entryMap [
        "one", Encode.array [| Encode.int 3; Encode.int 4 |]
        "two", Encode.array [| Encode.int 5; Encode.int 6 |]
      ]

    let mutable outgoing = payload

    let valueShape =
      ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

    let bytes: byte array = serializer.Serialize(&outgoing, valueShape)

    match Decoding.auto<Map<string, Coord>>(serializer, bytes) with
    | Ok back ->
      Assert.AreEqual<int>(2, back.Count)
      Assert.AreEqual<Coord>({ X = 3; Y = 4 }, back.["one"])
      Assert.AreEqual<Coord>({ X = 5; Y = 6 }, back.["two"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``auto with serializer returns Error for garbage bytes``() =
    let serializer = MessagePackSerializer()

    match Decoding.auto<MeterReading>(serializer, [| 0xC1uy |]) with
    | Ok _ -> Assert.Fail("Expected garbage bytes to fail.")
    | Error err ->
      Assert.AreEqual<MessagePackValue>(MessagePackValue.Nil, err.value)

  [<TestMethod>]
  member _.``automatic record round trip through the shape provider``() =
    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<MeterReading>()
    let serializer = MessagePackSerializer()
    let mutable reading = { Name = "temp"; Value = 21 }
    let bytes = serializer.Serialize(&reading, shape)
    let back = serializer.Deserialize(System.ReadOnlyMemory(bytes), shape)
    Assert.AreEqual<string>("temp", back.Name)
    Assert.AreEqual<int>(21, back.Value)

  [<TestMethod>]
  member _.``MessagePackValue timestamp extension survives a serializer round trip``
    ()
    =
    // Encode.dateTime writes the timestamp extension, which the built-in
    // MessagePackValue converter writes natively, so the payload survives.
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)

    match
      Decoding.fromBytes(toBytes(Encode.dateTime stamp), Required.dateTime)
    with
    | Ok back -> Assert.AreEqual<DateTime>(stamp, back)
    | Error err -> Assert.Fail(err.message)
