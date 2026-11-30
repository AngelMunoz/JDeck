namespace JDeck.MessagePack.Tests

open System
open System.Collections.Generic
open Microsoft.VisualStudio.TestTools.UnitTesting

open JDeck.MessagePack
open Nerdbank.MessagePack
open PolyType.ReflectionProvider

[<TestClass>]
type EncodingTests() =

  [<TestMethod>]
  member _.``Encode nil produces a Nil value``() =
    let encoded = Encode.nil()

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Nil,
      encoded.Kind
    )

  [<TestMethod>]
  member _.``Encode string produces a String value``() =
    let encoded = Encode.string "Hello"

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.String,
      encoded.Kind
    )

    Assert.AreEqual<string>("Hello", encoded.ValueAsString)

  [<TestMethod>]
  member _.``Encode boolean produces a Boolean value``() =
    let encoded = Encode.boolean true

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Boolean,
      encoded.Kind
    )

    Assert.IsTrue encoded.ValueAsBoolean

  [<TestMethod>]
  member _.``Encode char produces an integer value``() =
    let encoded = Encode.char 'a'

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<uint16>(uint16 'a', encoded.ValueAsUInt16)

  [<TestMethod>]
  member _.``Encode guid produces an extension value``() =
    let id = Guid.NewGuid()
    let encoded = Encode.guid id

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Extension,
      encoded.Kind
    )

    let ext = encoded.ValueAsExtension
    Assert.AreEqual<sbyte>(2y, ext.TypeCode)
    Assert.AreEqual<int>(16, int ext.Data.Length)
    Assert.AreEqual<Guid>(id, requireOk Required.guid encoded)

  [<TestMethod>]
  member _.``Encode byte produces an integer value``() =
    let encoded = Encode.byte 255uy

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<byte>(255uy, encoded.ValueAsByte)

  [<TestMethod>]
  member _.``Encode int produces an integer value``() =
    // Non-negative integers use the UnsignedInteger kind.
    let encoded = Encode.int 42

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<int>(42, encoded.ValueAsInt32)

  [<TestMethod>]
  member _.``Encode negative ints produce SignedInteger values``() =
    let encoded = Encode.int -5

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.SignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<int>(-5, encoded.ValueAsInt32)

  [<TestMethod>]
  member _.``Encode int64 produces an integer value``() =
    // Non-negative integers use the UnsignedInteger kind.
    let encoded = Encode.int64 42L

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<int64>(42L, encoded.ValueAsInt64)

  [<TestMethod>]
  member _.``Encode float produces a Double value``() =
    let encoded = Encode.float 42.5

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Double,
      encoded.Kind
    )

    Assert.AreEqual<float>(42.5, encoded.ValueAsDouble)

  [<TestMethod>]
  member _.``Encode single produces a Single value``() =
    let encoded = Encode.single 3.14f

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Single,
      encoded.Kind
    )

    Assert.AreEqual<single>(3.14f, encoded.ValueAsSingle)

  [<TestMethod>]
  member _.``Encode int16 produces an integer value``() =
    // Non-negative integers use the UnsignedInteger kind.
    let encoded = Encode.int16 1000s

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<int16>(1000s, encoded.ValueAsInt16)

  [<TestMethod>]
  member _.``Encode uint16 produces an integer value``() =
    let encoded = Encode.uint16 5000us

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<uint16>(5000us, encoded.ValueAsUInt16)

  [<TestMethod>]
  member _.``Encode uint32 produces an integer value``() =
    let encoded = Encode.uint32 4000000u

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<uint32>(4000000u, encoded.ValueAsUInt32)

  [<TestMethod>]
  member _.``Encode uint64 produces an integer value``() =
    let encoded = Encode.uint64 9000000000UL

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<uint64>(9000000000UL, encoded.ValueAsUInt64)

  [<TestMethod>]
  member _.``Encode sbyte produces an integer value``() =
    // Non-negative integers use the UnsignedInteger kind.
    let encoded = Encode.sbyte 50y

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<sbyte>(50y, encoded.ValueAsSByte)

  [<TestMethod>]
  member _.``Encode decimal produces an extension value``() =
    let encoded = Encode.decimal 1234.56m

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Extension,
      encoded.Kind
    )

    let ext = encoded.ValueAsExtension
    Assert.AreEqual<sbyte>(4y, ext.TypeCode)
    Assert.AreEqual<int>(16, int ext.Data.Length)
    Assert.AreEqual<decimal>(1234.56m, requireOk Required.decimal encoded)

  [<TestMethod>]
  member _.``Encode dateTime produces a timestamp extension value``() =
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)
    let encoded = Encode.dateTime stamp

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Extension,
      encoded.Kind
    )

    let ext = encoded.ValueAsExtension
    Assert.AreEqual<sbyte>(-1y, ext.TypeCode)
    Assert.AreEqual<DateTime>(stamp, requireOk Required.dateTime encoded)

  [<TestMethod>]
  member _.``Encode dateTimeOffset produces an array value``() =
    let stamp = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours 2)

    let encoded = Encode.dateTimeOffset stamp

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Array,
      encoded.Kind
    )

    Assert.AreEqual<int>(2, encoded.ValueAsArray.Length)

    Assert.AreEqual<DateTimeOffset>(
      stamp,
      requireOk Required.dateTimeOffset encoded
    )

  [<TestMethod>]
  member _.``Encode timeSpan produces an integer value``() =
    // Non-negative tick counts use the UnsignedInteger kind.
    let span = TimeSpan(1, 2, 3)
    let encoded = Encode.timeSpan span

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.UnsignedInteger,
      encoded.Kind
    )

    Assert.AreEqual<int64>(span.Ticks, encoded.ValueAsInt64)

  [<TestMethod>]
  member _.``Encode binary produces a Binary value``() =
    let encoded = Encode.binary [| 1uy; 2uy; 3uy |]

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Binary,
      encoded.Kind
    )

    CollectionAssert.AreEqual(
      [| 1uy; 2uy; 3uy |],
      encoded.ValueAsBinary.ToArray()
    )

  [<TestMethod>]
  member _.``Encode array produces an Array value``() =
    let encoded = Encode.array [| Encode.int 1; Encode.string "x" |]

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Array,
      encoded.Kind
    )

    Assert.AreEqual<int>(2, encoded.ValueAsArray.Length)

  [<TestMethod>]
  member _.``Encode sequence produces an Array value``() =
    let encoded = Encode.sequence([ 1; 2; 3 ], Encode.int)

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Array,
      encoded.Kind
    )

    Assert.AreEqual<int>(3, encoded.ValueAsArray.Length)

    Assert.AreEqual<int>(
      2,
      (requireOk Required.int encoded.ValueAsArray.Span.[1])
    )

  [<TestMethod>]
  member _.``Encode sequence produces an empty array for empty input``() =
    let encoded = Encode.sequence(Seq.empty<int>, Encode.int)

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Array,
      encoded.Kind
    )

    Assert.AreEqual<int>(0, encoded.ValueAsArray.Length)

  [<TestMethod>]
  member _.``Encode sequence nests arrays``() =
    let encoded =
      Encode.array [|
        Encode.sequence([ 1; 2 ], Encode.int)
        Encode.sequence([ "a" ], Encode.string)
      |]

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Array,
      encoded.Kind
    )

    Assert.AreEqual<int>(2, encoded.ValueAsArray.Length)

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Array,
      encoded.ValueAsArray.Span.[0].Kind
    )

  [<TestMethod>]
  member _.``Encode map produces a Map value``() =
    let entries =
      Dictionary<MessagePackValue, MessagePackValue>(
        dict [ MessagePackValue("a"), Encode.int 1 ]
      )

    let encoded = Encode.map entries

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Map,
      encoded.Kind
    )

    Assert.AreEqual<int>(
      1,
      (requireOk Required.int encoded.ValueAsMap.[MessagePackValue("a")])
    )

  [<TestMethod>]
  member _.``Encode entryMap produces a Map value``() =
    let encoded =
      Encode.entryMap [ "name", Encode.string "Ada"; "age", Encode.int 36 ]

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Map,
      encoded.Kind
    )

    Assert.AreEqual<string>(
      "Ada",
      (requireOk Required.string encoded.ValueAsMap.[MessagePackValue("name")])
    )

  [<TestMethod>]
  member _.``Encode entryMap produces an empty map``() =
    let encoded = Encode.entryMap []

    Assert.AreEqual<MessagePackValueKind>(
      MessagePackValueKind.Map,
      encoded.Kind
    )

    Assert.AreEqual<int>(0, encoded.ValueAsMap.Count)

  [<TestMethod>]
  member _.``Tag plus float payload decodes as a mixed array``() =
    let encoded = Encode.array [| Encode.string "Sphere"; Encode.single 15.5f |]

    let decoder value = decode {
      let! tag = Decode.decodeAt Required.string 0 value
      and! radius = Decode.decodeAt Required.single 1 value
      return tag, radius
    }

    match decoder encoded with
    | Ok(tag, radius) ->
      Assert.AreEqual<string>("Sphere", tag)
      Assert.AreEqual<single>(15.5f, radius)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Tag plus record map decodes as a mixed array``() =
    let position =
      Encode.entryMap [
        "x", Encode.single 5.0f
        "y", Encode.single 2.0f
        "z", Encode.single 5.0f
      ]

    let encoded = Encode.array [| Encode.string "Box"; position |]

    let positionDecoder value = decode {
      let! x = Required.Map.get ("x", Required.single) value
      and! y = Required.Map.get ("y", Required.single) value
      and! z = Required.Map.get ("z", Required.single) value
      return x, y, z
    }

    let decoder value = decode {
      let! tag = Decode.decodeAt Required.string 0 value
      and! box = Decode.decodeAt positionDecoder 1 value
      return tag, box
    }

    match decoder encoded with
    | Ok(tag, (x, _, z)) ->
      Assert.AreEqual<string>("Box", tag)
      Assert.AreEqual<single>(5.0f, x)
      Assert.AreEqual<single>(5.0f, z)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Mixed arrays survive a serializer round trip``() =
    let encoded = Encode.array [| Encode.string "Spawn"; Encode.int 10 |]

    let decoder value = decode {
      let! tag = Decode.decodeAt Required.string 0 value
      and! count = Decode.decodeAt Required.int 1 value
      return tag, count
    }

    match Decoding.fromBytes(toBytes encoded, decoder) with
    | Ok(tag, count) ->
      Assert.AreEqual<string>("Spawn", tag)
      Assert.AreEqual<int>(10, count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``MessagePackValue survives a serializer round trip``() =
    let value =
      Encode.entryMap [ "name", Encode.string "Ada"; "age", Encode.int 36 ]

    let serializer = MessagePackSerializer()

    let shape =
      ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

    let mutable outgoing = value
    let bytes: byte array = serializer.Serialize(&outgoing, shape)

    let back: MessagePackValue =
      serializer.Deserialize(System.ReadOnlyMemory(bytes), shape)

    Assert.IsTrue(back.StructuralEquals(value))

    match Required.Map.get ("age", Required.int) back with
    | Ok age -> Assert.AreEqual<int>(36, age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode entryMap then decode round-trips through bytes``() =
    let value =
      Encode.entryMap [ "name", Encode.string "Ada"; "age", Encode.int 36 ]

    let personDecoder value = decode {
      let! name = Required.Map.get ("name", Required.string) value
      let! age = Required.Map.get ("age", Required.int) value
      return name, age
    }

    match Decoding.fromBytes(toBytes value, personDecoder) with
    | Ok("Ada", 36) -> ()
    | Ok _ -> Assert.Fail("Unexpected decoded person.")
    | Error err -> Assert.Fail(err.message)

[<TestClass>]
type SerializationTests() =

  [<TestMethod>]
  member _.``Codec useEncoder registers the encoder``() =
    // Coord values use a positional array wire format instead of the map
    // format the automatic serializer would produce.
    let serializer = Codec.useEncoder (MessagePackSerializer()) coordEncoder

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Coord>()

    let mutable outgoing = { X = 3; Y = 4 }
    let bytes: byte array = serializer.Serialize(&outgoing, shape)

    // The payload is the positional array, not a keyed map.
    match
      Decoding.fromBytes(bytes, Decode.array(fun _ item -> Required.int item))
    with
    | Ok [| 3; 4 |] -> ()
    | Ok other -> Assert.Fail($"Unexpected payload: %A{other}")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Codec useDecoder registers the decoder``() =
    let serializer = Codec.useDecoder (MessagePackSerializer()) coordDecoder

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Coord>()
    let bytes = toBytes(Encode.array [| Encode.int 3; Encode.int 4 |])

    let back: Coord =
      serializer.Deserialize(System.ReadOnlyMemory(bytes), shape)

    Assert.AreEqual<Coord>({ X = 3; Y = 4 }, back)

  [<TestMethod>]
  member _.``Codec useCodec round-trips a manual type``() =
    let serializer =
      Codec.useCodec (MessagePackSerializer()) (coordEncoder, coordDecoder)

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Coord>()

    let mutable outgoing = { X = 3; Y = 4 }
    let bytes: byte array = serializer.Serialize(&outgoing, shape)

    let back: Coord =
      serializer.Deserialize(System.ReadOnlyMemory(bytes), shape)

    Assert.AreEqual<Coord>({ X = 3; Y = 4 }, back)

    // Decoder failures surface wrapped: the serializer wraps every
    // converter exception in MessagePackSerializationException.
    let badBytes = toBytes(Encode.boolean true)

    try
      serializer.Deserialize(System.ReadOnlyMemory(badBytes), shape) |> ignore
      Assert.Fail("Expected deserialization to fail.")
    with :? Nerdbank.MessagePack.MessagePackSerializationException as ex ->
      match ex.InnerException with
      | :? DecodingException -> ()
      | inner ->
        Assert.Fail($"Expected a DecodingException cause, got %A{inner}.")

  [<TestMethod>]
  member _.``Codec useDecoderWithContext registers a factory decoder``() =
    let serializer =
      Codec.useDecoderWithContext
        (MessagePackSerializer())
        (fun _ -> coordDecoder)

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Coord>()
    let bytes = toBytes(Encode.array [| Encode.int 3; Encode.int 4 |])

    let back: Coord =
      serializer.Deserialize(System.ReadOnlyMemory(bytes), shape)

    Assert.AreEqual<Coord>({ X = 3; Y = 4 }, back)

  [<TestMethod>]
  member _.``Codec useEncoderWithContext registers a factory encoder``() =
    let serializer =
      Codec.useEncoderWithContext
        (MessagePackSerializer())
        (fun _ -> coordEncoder)

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Coord>()

    let mutable outgoing = { X = 3; Y = 4 }
    let bytes: byte array = serializer.Serialize(&outgoing, shape)

    match
      Decoding.fromBytes(bytes, Decode.array(fun _ item -> Required.int item))
    with
    | Ok [| 3; 4 |] -> ()
    | Ok other -> Assert.Fail($"Unexpected payload: %A{other}")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Codec useCodecWithContext registers both factory sides``() =
    let serializer =
      Codec.useCodecWithContext
        (MessagePackSerializer())
        ((fun _ -> coordEncoder), (fun _ -> coordDecoder))

    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<Coord>()

    let mutable outgoing = { X = 3; Y = 4 }
    let bytes: byte array = serializer.Serialize(&outgoing, shape)

    let back: Coord =
      serializer.Deserialize(System.ReadOnlyMemory(bytes), shape)

    Assert.AreEqual<Coord>({ X = 3; Y = 4 }, back)
