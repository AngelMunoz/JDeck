namespace JDeck.MessagePack

open System
open System.Collections.Generic
open Nerdbank.MessagePack

type Encoder<'T> = 'T -> MessagePackValue

[<AutoOpen>]
module Encoding =

  module Encode =
    let inline nil () : MessagePackValue = MessagePackValue.Nil

    let inline string (value: string) : MessagePackValue =
      MessagePackValue(value)

    let inline boolean (value: bool) : MessagePackValue =
      MessagePackValue(value)

    // Char values use the unsigned 16-bit integer form, symmetric with
    // Required.char, so every char value survives the round trip exactly.
    let inline char (value: char) : MessagePackValue =
      MessagePackValue(uint16 value)

    // Guid values use extension type 2 with 16 big-endian bytes,
    // symmetric with Required.guid and the automatic serializer. This is
    // the default code: remapping LibraryExtensionTypeCodes on a
    // serializer breaks manual interop with that serializer.
    let guid (value: Guid) : MessagePackValue =
      MessagePackValue(
        Extension(
          NativeWire.GuidTypeCode,
          ReadOnlyMemory<byte>(NativeWire.guidToBytes value)
        )
      )

    let inline byte (value: byte) : MessagePackValue = MessagePackValue(value)

    let inline int (value: int) : MessagePackValue = MessagePackValue(value)

    let inline int64 (value: int64) : MessagePackValue = MessagePackValue(value)

    let inline float (value: float) : MessagePackValue = MessagePackValue(value)

    let inline single (value: single) : MessagePackValue =
      MessagePackValue(value)

    let inline int16 (value: int16) : MessagePackValue = MessagePackValue(value)

    let inline uint16 (value: uint16) : MessagePackValue =
      MessagePackValue(value)

    let inline uint32 (value: uint32) : MessagePackValue =
      MessagePackValue(value)

    let inline uint64 (value: uint64) : MessagePackValue =
      MessagePackValue(value)

    let inline sbyte (value: sbyte) : MessagePackValue = MessagePackValue(value)

    // Decimal values use extension type 4 with 16 little-endian DECIMAL
    // bytes, symmetric with Required.decimal and the automatic
    // serializer. A floating-point form would lose precision.
    let decimal (value: decimal) : MessagePackValue =
      MessagePackValue(
        Extension(
          NativeWire.DecimalTypeCode,
          ReadOnlyMemory<byte>(NativeWire.decimalToBytes value)
        )
      )

    // DateTime values use the timestamp extension (type code -1) in its
    // 4, 8, or 12 byte form, symmetric with Required.dateTime and the
    // automatic serializer. The writer picks 4 bytes for whole seconds
    // that fit 32 bits, else 8 bytes, else 12 bytes, so every DateTime
    // tick round-trips exactly. Extension values cross the serializer;
    // DateTime-kind values do not.
    let dateTime (value: DateTime) : MessagePackValue =
      MessagePackValue(
        Extension(
          NativeWire.DateTimeTypeCode,
          ReadOnlyMemory<byte>(NativeWire.dateTimeToBytes value)
        )
      )

    // DateTimeOffset values use a two-item Array of the timestamp
    // extension of the UTC instant and the offset in whole minutes,
    // symmetric with Required.dateTimeOffset and the automatic
    // serializer. The offset must fit Int16 minutes.
    let inline dateTimeOffset (value: DateTimeOffset) : MessagePackValue =
      MessagePackValue(
        [|
          dateTime value.UtcDateTime
          int16(System.Convert.ToInt16(value.Offset.TotalMinutes))
        |]
      )

    // TimeSpan values use the integer ticks form, symmetric with
    // Required.timeSpan.
    let inline timeSpan (value: TimeSpan) : MessagePackValue =
      MessagePackValue(value.Ticks)

    let inline binary (value: byte array) : MessagePackValue =
      MessagePackValue(value)

    let inline array (values: MessagePackValue array) : MessagePackValue =
      MessagePackValue(values)

    let inline map
      (values: IReadOnlyDictionary<MessagePackValue, MessagePackValue>)
      : MessagePackValue =
      MessagePackValue(values)

    // Sized inputs (arrays, lists, collections) fill an exactly-sized array
    // directly. Other sequences take one ResizeArray pass with no
    // Seq.map/Array.ofSeq pipeline copy.
    let inline sequence (values: 'T seq, encoder: Encoder<'T>) =
      match values with
      | :? array<'T> as items ->
        let results = Array.zeroCreate items.Length

        for i = 0 to items.Length - 1 do
          results.[i] <- encoder items.[i]

        MessagePackValue(results)
      | :? ICollection<'T> as collection ->
        let results = Array.zeroCreate collection.Count
        let mutable i = 0

        for item in collection do
          results.[i] <- encoder item
          i <- i + 1

        MessagePackValue(results)
      | _ ->
        let results = ResizeArray()

        for item in values do
          results.Add(encoder item)

        MessagePackValue(results.ToArray())

    let inline entryMap (values: (string * MessagePackValue) seq) =
      let entries = Dictionary<MessagePackValue, MessagePackValue>()

      for key, entry in values do
        entries.Add(MessagePackValue(key), entry)

      MessagePackValue(entries)
