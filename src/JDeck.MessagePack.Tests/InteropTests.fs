namespace JDeck.MessagePack.Tests

open System
open System.Buffers
open Microsoft.VisualStudio.TestTools.UnitTesting

open JDeck.MessagePack
open Nerdbank.MessagePack
open PolyType.ReflectionProvider

/// Proves manual encoders and decoders interop with the automatic
/// `MessagePackSerializer` converters in both directions. Every payload
/// below comes from a real serializer or a real encoder: no test builds
/// raw MessagePack bytes by hand.
[<TestClass>]
type InteropTests() =

  member private _.autoBytes<'T>(value: 'T) =
    let serializer = MessagePackSerializer()
    let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<'T>()
    let mutable outgoing = value
    serializer.Serialize(&outgoing, shape)

  [<TestMethod>]
  member this.``automatic Guid decodes with Required.guid``() =
    let id = Guid.NewGuid()

    match Decoding.fromBytes(this.autoBytes id, Required.guid) with
    | Ok back -> Assert.AreEqual<Guid>(id, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode.guid deserializes as an automatic Guid``() =
    let id = Guid.NewGuid()

    match Decoding.auto<Guid>(toBytes(Encode.guid id)) with
    | Ok back -> Assert.AreEqual<Guid>(id, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member this.``automatic decimal decodes with Required.decimal``() =
    match Decoding.fromBytes(this.autoBytes 1234.56m, Required.decimal) with
    | Ok back -> Assert.AreEqual<decimal>(1234.56m, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode.decimal deserializes as an automatic decimal``() =
    match Decoding.auto<decimal>(toBytes(Encode.decimal 1234.56m)) with
    | Ok back -> Assert.AreEqual<decimal>(1234.56m, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.decimal reads Binary holding extension bytes``() =
    // The Binary path carries the same DECIMAL layout as the extension
    // path, so derive the bytes from a real encoder instead of by hand.
    let bytes = (Encode.decimal 79.95m).ValueAsExtension.Data.ToArray()

    Assert.AreEqual<decimal>(
      79.95m,
      requireOk Required.decimal (Encode.binary bytes)
    )

  [<TestMethod>]
  member this.``automatic DateTime decodes with Required.dateTime``() =
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)

    match Decoding.fromBytes(this.autoBytes stamp, Required.dateTime) with
    | Ok back -> Assert.AreEqual<DateTime>(stamp, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member this.``automatic fractional DateTime round-trips ticks exactly``() =
    let stamp =
      DateTime(2026, 6, 26, 3, 20, 11, 123, DateTimeKind.Utc).AddTicks(4567L)

    match Decoding.fromBytes(this.autoBytes stamp, Required.dateTime) with
    | Ok back -> Assert.AreEqual<DateTime>(stamp, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode.dateTime deserializes as an automatic DateTime``() =
    let stamp =
      DateTime(2026, 6, 26, 3, 20, 11, 123, DateTimeKind.Utc).AddTicks(4567L)

    match Decoding.auto<DateTime>(toBytes(Encode.dateTime stamp)) with
    | Ok back -> Assert.AreEqual<DateTime>(stamp, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member this.``pre-epoch automatic DateTime decodes with Required.dateTime``
    ()
    =
    // Negative unix seconds select the 12-byte timestamp form.
    let stamp = DateTime(1890, 5, 6, 7, 8, 9, DateTimeKind.Utc)

    match Decoding.fromBytes(this.autoBytes stamp, Required.dateTime) with
    | Ok back -> Assert.AreEqual<DateTime>(stamp, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Required.dateTime reads DateTime-kind values``() =
    let stamp = DateTime(2026, 6, 26, 3, 20, 11, DateTimeKind.Utc)

    Assert.AreEqual<DateTime>(
      stamp,
      requireOk Required.dateTime (MessagePackValue(stamp))
    )

  [<TestMethod>]
  member this.``automatic DateTimeOffset decodes with Required.dateTimeOffset``
    ()
    =
    let stamp = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours 2)

    match Decoding.fromBytes(this.autoBytes stamp, Required.dateTimeOffset) with
    | Ok back -> Assert.AreEqual<DateTimeOffset>(stamp, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode.dateTimeOffset deserializes as an automatic DateTimeOffset``
    ()
    =
    let stamp = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours 2)

    match
      Decoding.auto<DateTimeOffset>(toBytes(Encode.dateTimeOffset stamp))
    with
    | Ok back -> Assert.AreEqual<DateTimeOffset>(stamp, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member this.``automatic char decodes with Required.char``() =
    match Decoding.fromBytes(this.autoBytes 'z', Required.char) with
    | Ok back -> Assert.AreEqual<char>('z', back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode.char deserializes as an automatic char``() =
    match Decoding.auto<char>(toBytes(Encode.char 'z')) with
    | Ok back -> Assert.AreEqual<char>('z', back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member this.``automatic TimeSpan decodes with Required.timeSpan``() =
    let span = TimeSpan(1, 2, 3, 4)

    match Decoding.fromBytes(this.autoBytes span, Required.timeSpan) with
    | Ok back -> Assert.AreEqual<TimeSpan>(span, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Encode.timeSpan deserializes as an automatic TimeSpan``() =
    let span = TimeSpan(1, 2, 3, 4)

    match Decoding.auto<TimeSpan>(toBytes(Encode.timeSpan span)) with
    | Ok back -> Assert.AreEqual<TimeSpan>(span, back)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Automatic full order decodes with the manual decoder``() =
    let bytes = Serializing.auto DocOrderCodec.sample

    match Decoding.fromBytes(bytes, DocOrderCodec.orderDecoder) with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Manual full order deserializes as an automatic DocOrder``() =
    let bytes =
      Serializing.toBytes(DocOrderCodec.sample, DocOrderCodec.orderEncoder)

    match Decoding.auto<DocOrder> bytes with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Serializing auto and manual bytes agree on one order``() =
    let autoBytes = Serializing.auto DocOrderCodec.sample

    let manualBytes =
      Serializing.toBytes(DocOrderCodec.sample, DocOrderCodec.orderEncoder)

    CollectionAssert.AreEqual(autoBytes, manualBytes)

  [<TestMethod>]
  member _.``Full order round-trips through streams both ways``() =
    use stream = new System.IO.MemoryStream()

    Serializing.toStream(
      stream,
      DocOrderCodec.sample,
      DocOrderCodec.orderEncoder
    )

    stream.Position <- 0L

    match Decoding.auto<DocOrder> stream with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

    use autoStream = new System.IO.MemoryStream()
    Serializing.autoToStream(autoStream, DocOrderCodec.sample)
    autoStream.Position <- 0L

    match Decoding.fromStream(autoStream, DocOrderCodec.orderDecoder) with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decoding auto reads a stream and memory``() =
    let bytes = Serializing.auto DocOrderCodec.sample
    use stream = new System.IO.MemoryStream(bytes)

    match Decoding.auto<DocOrder> stream with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

    match
      Decoding.autoFromMemory<DocOrder>(
        MessagePackSerializer(),
        System.ReadOnlyMemory(bytes)
      )
    with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)
