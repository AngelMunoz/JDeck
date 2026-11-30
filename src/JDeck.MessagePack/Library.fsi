namespace JDeck.MessagePack

open System
open System.Collections.Generic
open Nerdbank.MessagePack

/// Error details for a failed MessagePackValue decode.
type DecodeError =
  { value: MessagePackValue
    kind: MessagePackValueKind
    targetType: Type
    message: string
    exn: exn option
    index: int option
    property: string option }

module DecodeError =
  val inline ofError<'TResult> : value: MessagePackValue * message: string -> DecodeError
  val inline ofIndexed<'TResult> : value: MessagePackValue * index: int * message: string -> DecodeError
  val withIndex: i: int -> error: DecodeError -> DecodeError
  val withProperty: name: string -> error: DecodeError -> DecodeError
  val withException: ex: exn -> error: DecodeError -> DecodeError
  val withMessage: message: string -> error: DecodeError -> DecodeError

/// Decodes a MessagePackValue into a value of type 'TResult.
type Decoder<'TResult> = MessagePackValue -> Result<'TResult, DecodeError>

/// Decodes an array element at the given index.
type IndexedDecoder<'TResult> = int -> MessagePackValue -> Result<'TResult, DecodeError>

/// Decodes a map entry for the given string key.
type IndexedMapDecoder<'TValue> = string -> MessagePackValue -> Result<'TValue, DecodeError>

/// Decodes a MessagePackValue and collects every error.
type CollectErrorsDecoder<'TResult> = MessagePackValue -> Result<'TResult, DecodeError list>

/// Decodes an array element at the given index and collects every error.
type IndexedCollectErrorsDecoder<'TResult> = int -> MessagePackValue -> Result<'TResult, DecodeError list>

/// Decodes a map entry for the given string key and collects every error.
type IndexedMapCollectErrorsDecoder<'TValue> = string -> MessagePackValue -> Result<'TValue, DecodeError list>

/// Native wire helpers shared within the assembly. Not public API.
module internal NativeWire =
  val GuidTypeCode: sbyte
  val DecimalTypeCode: sbyte
  val DateTimeTypeCode: sbyte
  val guidToBytes: value: Guid -> byte[]
  val decimalToBytes: value: decimal -> byte[]
  val dateTimeToBytes: value: DateTime -> byte[]

[<AutoOpen>]
module Decode =
  module Decode =
    val inline sequence:
      [<InlineIfLambda>] decoder: IndexedDecoder<'TResult> ->
      value: MessagePackValue ->
        Result<'TResult seq, DecodeError>

    val inline sequenceCol:
      [<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult> ->
      value: MessagePackValue ->
        Result<'TResult seq, DecodeError list>

    val inline list:
      [<InlineIfLambda>] decoder: IndexedDecoder<'TResult> ->
      value: MessagePackValue ->
        Result<'TResult list, DecodeError>

    val inline array:
      [<InlineIfLambda>] decoder: IndexedDecoder<'TResult> ->
      value: MessagePackValue ->
        Result<'TResult array, DecodeError>

    val inline map:
      [<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue> ->
      value: MessagePackValue ->
        Result<Map<string, 'TValue>, DecodeError>

    val inline mapCol:
      [<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
      value: MessagePackValue ->
        Result<Map<string, 'TValue>, DecodeError list>

    val inline dict:
      [<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue> ->
      value: MessagePackValue ->
        Result<Dictionary<string, 'TValue>, DecodeError>

    val inline dictCol:
      [<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
      value: MessagePackValue ->
        Result<Dictionary<string, 'TValue>, DecodeError list>

    val oneOf: decoders: Decoder<'TResult> seq -> Decoder<'TResult>

    val collectOneOf: decoders: Decoder<'TResult> seq -> value: MessagePackValue -> Result<'TResult, DecodeError list>

    val inline decodeAt:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      index: int ->
      value: MessagePackValue ->
        Result<'TResult, DecodeError>

    val inline tryDecodeAt:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      index: int ->
      value: MessagePackValue ->
        Result<'TResult option, DecodeError>

    val inline decodeAtKey:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      key: string ->
      value: MessagePackValue ->
        Result<'TResult, DecodeError>

    val inline tryDecodeAtKey:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      key: string ->
      value: MessagePackValue ->
        Result<'TResult option, DecodeError>

  /// Required decoders fail when the value is missing or has the wrong kind.
  module Required =
    val string: Decoder<string>
    val boolean: Decoder<bool>
    val char: Decoder<char>
    val guid: Decoder<Guid>
    val binary: Decoder<byte array>
    val unit: Decoder<unit>
    val byte: Decoder<byte>
    val int: Decoder<int>
    val int64: Decoder<int64>
    val float: Decoder<float>
    val single: Decoder<single>
    val int16: Decoder<int16>
    val uint16: Decoder<uint16>
    val uint32: Decoder<uint32>
    val uint64: Decoder<uint64>
    val sbyte: Decoder<sbyte>
    val decimal: Decoder<decimal>
    val dateTime: Decoder<DateTime>
    val dateTimeOffset: Decoder<DateTimeOffset>
    val timeSpan: Decoder<TimeSpan>

    val map<'TValue> : Decoder<'TValue> -> Decoder<Map<string, 'TValue>>
    val dict<'TValue> : Decoder<'TValue> -> Decoder<Dictionary<string, 'TValue>>

    /// Reads entries of a Map value by string key.
    [<Class>]
    type Map =
      static member get: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult>

      static member get:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult, DecodeError list>)

      static member seq: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult seq>

      static member seq:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult seq, DecodeError list>)

      static member list: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult list>

      static member list:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult list, DecodeError list>)

      static member array: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult array>

      static member array:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult array, DecodeError list>)

      static member map: key: string * decoder: Decoder<'TValue> -> Decoder<Map<string, 'TValue>>

      static member map:
        key: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (MessagePackValue -> Result<Map<string, 'TValue>, DecodeError list>)

      static member dict: key: string * decoder: Decoder<'TValue> -> Decoder<Dictionary<string, 'TValue>>

      static member dict:
        key: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (MessagePackValue -> Result<Dictionary<string, 'TValue>, DecodeError list>)

    /// Reads elements of an Array value by index.
    [<Class>]
    type Array =
      static member at: index: int * decoder: Decoder<'TResult> -> Decoder<'TResult>

      static member at:
        index: int * decoder: CollectErrorsDecoder<'TResult> -> (MessagePackValue -> Result<'TResult, DecodeError list>)

      static member tryAt: index: int * decoder: Decoder<'TResult> -> Decoder<'TResult option>

  /// Optional decoders return None for Nil values.
  module Optional =
    val string: Decoder<string option>
    val boolean: Decoder<bool option>
    val char: Decoder<char option>
    val guid: Decoder<Guid option>
    val binary: Decoder<byte array option>
    val unit: Decoder<unit option>
    val byte: Decoder<byte option>
    val int: Decoder<int option>
    val int64: Decoder<int64 option>
    val float: Decoder<float option>
    val single: Decoder<single option>
    val int16: Decoder<int16 option>
    val uint16: Decoder<uint16 option>
    val uint32: Decoder<uint32 option>
    val uint64: Decoder<uint64 option>
    val sbyte: Decoder<sbyte option>
    val decimal: Decoder<decimal option>
    val dateTime: Decoder<DateTime option>
    val dateTimeOffset: Decoder<DateTimeOffset option>
    val timeSpan: Decoder<TimeSpan option>

    val map<'TValue> : Decoder<'TValue> -> Decoder<Map<string, 'TValue> option>
    val dict<'TValue> : Decoder<'TValue> -> Decoder<Dictionary<string, 'TValue> option>

    /// Reads entries of a Map value by string key, None when absent or Nil.
    [<Class>]
    type Map =
      static member get: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult option>

      static member get:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult option, DecodeError list>)

      static member seq: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult seq option>

      static member seq:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult seq option, DecodeError list>)

      static member list: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult list option>

      static member list:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult list option, DecodeError list>)

      static member array: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult array option>

      static member array:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult array option, DecodeError list>)

      static member map: key: string * decoder: Decoder<'TValue> -> Decoder<Map<string, 'TValue> option>

      static member map:
        key: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (MessagePackValue -> Result<Map<string, 'TValue> option, DecodeError list>)

      static member dict: key: string * decoder: Decoder<'TValue> -> Decoder<Dictionary<string, 'TValue> option>

      static member dict:
        key: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (MessagePackValue -> Result<Dictionary<string, 'TValue> option, DecodeError list>)

    /// Reads elements of an Array value by index, None when absent or Nil.
    [<Class>]
    type Array =
      static member at: index: int * decoder: Decoder<'TResult> -> Decoder<'TResult option>

      static member at:
        index: int * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult option, DecodeError list>)

  /// Value-optional decoders return ValueNone for Nil values.
  module VOptional =
    val string: Decoder<string voption>
    val boolean: Decoder<bool voption>
    val char: Decoder<char voption>
    val guid: Decoder<Guid voption>
    val binary: Decoder<byte array voption>
    val unit: Decoder<unit voption>
    val byte: Decoder<byte voption>
    val int: Decoder<int voption>
    val int64: Decoder<int64 voption>
    val float: Decoder<float voption>
    val single: Decoder<single voption>
    val int16: Decoder<int16 voption>
    val uint16: Decoder<uint16 voption>
    val uint32: Decoder<uint32 voption>
    val uint64: Decoder<uint64 voption>
    val sbyte: Decoder<sbyte voption>
    val decimal: Decoder<decimal voption>
    val dateTime: Decoder<DateTime voption>
    val dateTimeOffset: Decoder<DateTimeOffset voption>
    val timeSpan: Decoder<TimeSpan voption>

    val map<'TValue> : Decoder<'TValue> -> Decoder<Map<string, 'TValue> voption>
    val dict<'TValue> : Decoder<'TValue> -> Decoder<Dictionary<string, 'TValue> voption>

    /// Reads entries of a Map value by string key, ValueNone when absent or Nil.
    [<Class>]
    type Map =
      static member get: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult voption>

      static member get:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult voption, DecodeError list>)

      static member seq: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult seq voption>

      static member seq:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult seq voption, DecodeError list>)

      static member list: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult list voption>

      static member list:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult list voption, DecodeError list>)

      static member array: key: string * decoder: Decoder<'TResult> -> Decoder<'TResult array voption>

      static member array:
        key: string * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult array voption, DecodeError list>)

      static member map: key: string * decoder: Decoder<'TValue> -> Decoder<Map<string, 'TValue> voption>

      static member map:
        key: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (MessagePackValue -> Result<Map<string, 'TValue> voption, DecodeError list>)

      static member dict: key: string * decoder: Decoder<'TValue> -> Decoder<Dictionary<string, 'TValue> voption>

      static member dict:
        key: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (MessagePackValue -> Result<Dictionary<string, 'TValue> voption, DecodeError list>)

    /// Reads elements of an Array value by index, ValueNone when absent or Nil.
    [<Class>]
    type Array =
      static member at: index: int * decoder: Decoder<'TResult> -> Decoder<'TResult voption>

      static member at:
        index: int * decoder: CollectErrorsDecoder<'TResult> ->
          (MessagePackValue -> Result<'TResult voption, DecodeError list>)

[<AutoOpen>]
module Builders =
  [<Class>]
  type DecodeBuilder =
    member inline Return: value: 'TResult -> Result<'TResult, DecodeError>

    member inline ReturnFrom: value: Result<'TResult, DecodeError> -> Result<'TResult, DecodeError>

    member inline Bind:
      value: Result<'TValue, DecodeError> * [<InlineIfLambda>] f: ('TValue -> Result<'TResult, DecodeError>) ->
        Result<'TResult, DecodeError>

    member inline Zero: unit -> Result<unit, DecodeError>

    member inline Delay:
      [<InlineIfLambda>] generator: (unit -> Result<'TValue, DecodeError>) -> (unit -> Result<'TValue, DecodeError>)

    member inline Run:
      [<InlineIfLambda>] generator: (unit -> Result<'TResult, DecodeError>) -> Result<'TResult, DecodeError>

    member inline Combine:
      value: Result<'TValue, DecodeError> * [<InlineIfLambda>] f: ('TValue -> Result<'TResult, DecodeError>) ->
        Result<'TResult, DecodeError>

    member inline TryFinally:
      [<InlineIfLambda>] generator: (unit -> Result<'TResult, DecodeError>) *
      [<InlineIfLambda>] compensation: (unit -> unit) ->
        Result<'TResult, DecodeError>

    member inline Using<'disposable, 'TResult when 'disposable :> IDisposable> :
      resource: 'disposable * [<InlineIfLambda>] binder: ('disposable -> Result<'TResult, DecodeError>) ->
        Result<'TResult, DecodeError>

    member inline BindReturn:
      value: Result<'TValue, DecodeError> * [<InlineIfLambda>] f: ('TValue -> 'TResult) -> Result<'TResult, DecodeError>

    member inline MergeSources:
      r1: Result<'TValue1, 'error> * r2: Result<'TValue2, 'error> -> Result<'TValue1 * 'TValue2, 'error>

    member inline MergeSources3:
      r1: Result<'TValue1, 'error> * r2: Result<'TValue2, 'error> * r3: Result<'TValue3, 'error> ->
        Result<'TValue1 * 'TValue2 * 'TValue3, 'error>

    member inline MergeSources4:
      r1: Result<'TValue1, 'error> *
      r2: Result<'TValue2, 'error> *
      r3: Result<'TValue3, 'error> *
      r4: Result<'TValue4, 'error> ->
        Result<'TValue1 * 'TValue2 * 'TValue3 * 'TValue4, 'error>

    member inline MergeSources5:
      r1: Result<'TValue1, 'error> *
      r2: Result<'TValue2, 'error> *
      r3: Result<'TValue3, 'error> *
      r4: Result<'TValue4, 'error> *
      r5: Result<'TValue5, 'error> ->
        Result<'TValue1 * 'TValue2 * 'TValue3 * 'TValue4 * 'TValue5, 'error>

    member inline Source: result: Result<'TResult, DecodeError> -> Result<'TResult, DecodeError>

  val decode: DecodeBuilder
