namespace JDeck.Xml

open System
open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Nodes
open CloudNimble.Text.Xml.Serialization

/// In case of failure when a type is being decoded,
/// this type contains the relevant information about the error.
type DecodeError =
  {
    /// The value that was being decoded when the error occurred.
    /// A value is usable only while its parent XmlDocument is not disposed.
    value: XmlElement
    kind: XmlValueKind
    rawValue: string
    targetType: Type
    message: string
    exn: exn option
    index: int option
    property: string option
    attribute: string option
  }

module DecodeError =
  val inline ofError<'TResult> : el: XmlElement * message: string -> DecodeError
  val withIndex: i: int -> error: DecodeError -> DecodeError
  val withProperty: name: string -> error: DecodeError -> DecodeError
  val withAttribute: name: string -> error: DecodeError -> DecodeError
  val withException: ex: exn -> error: DecodeError -> DecodeError
  val withMessage: message: string -> error: DecodeError -> DecodeError

type Decoder<'TResult> = XmlElement -> Result<'TResult, DecodeError>
type IndexedDecoder<'TResult> = int -> XmlElement -> Result<'TResult, DecodeError>

type IndexedMapDecoder<'TValue> = string -> XmlElement -> Result<'TValue, DecodeError>
type CollectErrorsDecoder<'TResult> = XmlElement -> Result<'TResult, DecodeError list>
type IndexedCollectErrorsDecoder<'TResult> = int -> XmlElement -> Result<'TResult, DecodeError list>
type IndexedMapCollectErrorsDecoder<'TValue> = string -> XmlElement -> Result<'TValue, DecodeError list>

[<AutoOpen>]
module Decode =
  module Decode =
    /// Decodes each child element with the given indexed decoder, stopping at the first failure.
    val inline sequence:
      [<InlineIfLambda>] decoder: IndexedDecoder<'TResult> -> el: XmlElement -> Result<'TResult seq, DecodeError>

    /// Decodes each child element with the given indexed decoder, collecting every failure.
    val inline sequenceCol:
      [<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult> ->
      el: XmlElement ->
        Result<'TResult seq, DecodeError list>

    /// Decodes each child element with the given indexed decoder, stopping at the first failure.
    val inline list:
      [<InlineIfLambda>] decoder: IndexedDecoder<'TResult> -> el: XmlElement -> Result<'TResult list, DecodeError>

    /// Decodes each child element with the given indexed decoder, collecting every failure.
    val inline listCol:
      [<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult> ->
      el: XmlElement ->
        Result<'TResult list, DecodeError list>

    /// Decodes each child element with the given indexed decoder, stopping at the first failure.
    /// The result array is allocated once at the exact child count.
    val inline array:
      [<InlineIfLambda>] decoder: IndexedDecoder<'TResult> -> el: XmlElement -> Result<'TResult array, DecodeError>

    /// Decodes each child element with the given indexed decoder, collecting every failure.
    val inline arrayCol:
      [<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult> ->
      el: XmlElement ->
        Result<'TResult array, DecodeError list>

    /// Decodes child elements as map entries keyed by local name, stopping at the first failure.
    val inline map:
      [<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue> ->
      el: XmlElement ->
        Result<Map<string, 'TValue>, DecodeError>

    /// Decodes child elements as map entries keyed by local name, collecting every failure.
    val inline mapCol:
      [<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
      el: XmlElement ->
        Result<Map<string, 'TValue>, DecodeError list>

    /// Decodes child elements as dictionary entries keyed by local name, stopping at the first failure.
    val inline dict:
      [<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue> ->
      el: XmlElement ->
        Result<System.Collections.Generic.Dictionary<string, 'TValue>, DecodeError>

    /// Decodes child elements as dictionary entries keyed by local name, collecting every failure.
    val inline dictCol:
      [<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
      el: XmlElement ->
        Result<System.Collections.Generic.Dictionary<string, 'TValue>, DecodeError list>

    /// Tries each decoder in order and returns the first success, otherwise the first error.
    val oneOf: decoders: Decoder<'TResult> seq -> Decoder<'TResult>

    /// Tries each decoder in order and returns the first success, otherwise the collected errors.
    val collectOneOf: decoders: Decoder<'TResult> seq -> element: XmlElement -> Result<'TResult, DecodeError list>

    /// Decodes the child element at the given index with the given decoder.
    val inline decodeAt:
      [<InlineIfLambda>] decoder: Decoder<'TResult> -> index: int -> el: XmlElement -> Result<'TResult, DecodeError>

    /// Decodes the child element at the given index, returning None when the index is out of range.
    val inline tryDecodeAt:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      index: int ->
      el: XmlElement ->
        Result<'TResult option, DecodeError>

    /// Decodes the named child element with the given decoder.
    val inline decodeAtKey:
      [<InlineIfLambda>] decoder: Decoder<'TResult> -> key: string -> el: XmlElement -> Result<'TResult, DecodeError>

    /// Decodes the named child element, returning None when the child is missing.
    val inline tryDecodeAtKey:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      key: string ->
      el: XmlElement ->
        Result<'TResult option, DecodeError>

    /// Decodes the named child element with the given decoder.
    val inline decodeAtChild:
      [<InlineIfLambda>] decoder: Decoder<'TResult> -> name: string -> el: XmlElement -> Result<'TResult, DecodeError>

    /// Decodes the child element with the given local name and namespace URI.
    val inline decodeAtKeyInNamespace:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      namespaceUri: string ->
      key: string ->
      el: XmlElement ->
        Result<'TResult, DecodeError>

    /// Decodes the child element with the given local name and namespace URI, returning None when missing.
    val inline tryDecodeAtKeyInNamespace:
      [<InlineIfLambda>] decoder: Decoder<'TResult> ->
      namespaceUri: string ->
      key: string ->
      el: XmlElement ->
        Result<'TResult option, DecodeError>

    /// Deserializes an element with XmlSerializer into a value of type 'TResult.
    val inline auto: el: XmlElement -> Result<'TResult, DecodeError>

    /// Deserializes an element with XmlSerializer and custom options into a value of type 'TResult.
    val inline autoWithOptions: options: XmlSerializerOptions -> el: XmlElement -> Result<'TResult, DecodeError>

  /// Decoders that fail when the value is missing, nil, or has the wrong shape.
  module Required =
    val string: Decoder<string>
    val boolean: Decoder<bool>
    val char: Decoder<char>
    val guid: Decoder<Guid>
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
    val dateTimeExact: format: string -> Decoder<DateTime>
    val dateTimeOffsetExact: format: string -> Decoder<DateTimeOffset>
    val timeSpanExact: format: string -> Decoder<TimeSpan>

    val dateTimeExactWith:
      format: string -> provider: IFormatProvider -> style: Globalization.DateTimeStyles -> Decoder<DateTime>

    val dateTimeOffsetExactWith:
      format: string -> provider: IFormatProvider -> style: Globalization.DateTimeStyles -> Decoder<DateTimeOffset>

    val timeSpanExactWith:
      format: string -> provider: IFormatProvider -> style: Globalization.TimeSpanStyles -> Decoder<TimeSpan>

    val map<'TValue> : Decoder<'TValue> -> Decoder<Map<string, 'TValue>>
    val dict<'TValue> : Decoder<'TValue> -> Decoder<System.Collections.Generic.Dictionary<string, 'TValue>>

    /// Decodes a required child element by local name.
    /// Attributes hold scalars only; there are no sequence attributes.
    [<Class>]
    type Element =
      static member inline get:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult, DecodeError>)

      static member inline get:
        name: string * decoder: CollectErrorsDecoder<'TResult> -> (XmlElement -> Result<'TResult, DecodeError list>)

      static member inline seq:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult seq, DecodeError>)

      static member inline seq:
        name: string * decoder: CollectErrorsDecoder<'TResult> -> (XmlElement -> Result<'TResult seq, DecodeError list>)

      static member inline list:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult list, DecodeError>)

      static member inline list:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult list, DecodeError list>)

      static member inline array:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult array, DecodeError>)

      static member inline array:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult array, DecodeError list>)

      static member inline map:
        name: string * decoder: Decoder<'TValue> -> (XmlElement -> Result<Map<string, 'TValue>, DecodeError>)

      static member inline map:
        name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue>, DecodeError list>)

      static member inline dict:
        name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue>, DecodeError>)

      static member inline dict:
        name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue>, DecodeError list>)

      /// Decodes a required attribute by local name.
      static member inline get:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult, DecodeError>)

      static member inline get:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult, DecodeError list>)

      static member inline seq:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult seq, DecodeError>)

      static member inline seq:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult seq, DecodeError list>)

      static member inline list:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult list, DecodeError>)

      static member inline list:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult list, DecodeError list>)

      static member inline array:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult array, DecodeError>)

      static member inline array:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult array, DecodeError list>)

      static member inline map:
        namespaceUri: string * name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue>, DecodeError>)

      static member inline map:
        namespaceUri: string * name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue>, DecodeError list>)

      static member inline dict:
        namespaceUri: string * name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue>, DecodeError>)

      static member inline dict:
        namespaceUri: string * name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue>, DecodeError list>)

    [<Class>]
    type Attribute =
      static member inline get:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult, DecodeError>)

      static member inline get:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult, DecodeError list>)

      static member inline get:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult, DecodeError>)

      static member inline get:
        name: string * decoder: CollectErrorsDecoder<'TResult> -> (XmlElement -> Result<'TResult, DecodeError list>)

  /// Decoders that return None when the value is missing or marked xsi:nil.
  module Optional =
    val string: Decoder<string option>
    val boolean: Decoder<bool option>
    val char: Decoder<char option>
    val guid: Decoder<Guid option>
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
    val dateTimeExact: format: string -> Decoder<DateTime option>
    val dateTimeOffsetExact: format: string -> Decoder<DateTimeOffset option>
    val timeSpanExact: format: string -> Decoder<TimeSpan option>

    val dateTimeExactWith:
      format: string -> provider: IFormatProvider -> style: Globalization.DateTimeStyles -> Decoder<DateTime option>

    val dateTimeOffsetExactWith:
      format: string ->
      provider: IFormatProvider ->
      style: Globalization.DateTimeStyles ->
        Decoder<DateTimeOffset option>

    val timeSpanExactWith:
      format: string -> provider: IFormatProvider -> style: Globalization.TimeSpanStyles -> Decoder<TimeSpan option>

    val map<'TValue> : Decoder<'TValue> -> Decoder<Map<string, 'TValue> option>
    val dict<'TValue> : Decoder<'TValue> -> Decoder<System.Collections.Generic.Dictionary<string, 'TValue> option>

    /// Decodes an optional child element by local name.
    [<Class>]
    type Element =
      static member inline get:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult option, DecodeError>)

      static member inline get:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult option, DecodeError list>)

      static member inline seq:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult seq option, DecodeError>)

      static member inline seq:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult seq option, DecodeError list>)

      static member inline list:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult list option, DecodeError>)

      static member inline list:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult list option, DecodeError list>)

      static member inline array:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult array option, DecodeError>)

      static member inline array:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult array option, DecodeError list>)

      static member inline map:
        name: string * decoder: Decoder<'TValue> -> (XmlElement -> Result<Map<string, 'TValue> option, DecodeError>)

      static member inline map:
        name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue> option, DecodeError list>)

      static member inline dict:
        name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> option, DecodeError>)

      static member inline dict:
        name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> option, DecodeError list>)

      /// Decodes an optional attribute by local name.
      static member inline get:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult option, DecodeError>)

      static member inline get:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult option, DecodeError list>)

      static member inline seq:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult seq option, DecodeError>)

      static member inline seq:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult seq option, DecodeError list>)

      static member inline list:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult list option, DecodeError>)

      static member inline list:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult list option, DecodeError list>)

      static member inline array:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult array option, DecodeError>)

      static member inline array:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult array option, DecodeError list>)

      static member inline map:
        namespaceUri: string * name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue> option, DecodeError>)

      static member inline map:
        namespaceUri: string * name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue> option, DecodeError list>)

      static member inline dict:
        namespaceUri: string * name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> option, DecodeError>)

      static member inline dict:
        namespaceUri: string * name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> option, DecodeError list>)

    [<Class>]
    type Attribute =
      static member inline get:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult option, DecodeError>)

      static member inline get:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult option, DecodeError list>)

      static member inline get:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult option, DecodeError>)

      static member inline get:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult option, DecodeError list>)

  /// Decoders that return ValueNone when the value is missing or marked xsi:nil.
  module VOptional =
    val string: Decoder<string voption>
    val boolean: Decoder<bool voption>
    val char: Decoder<char voption>
    val guid: Decoder<Guid voption>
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
    val dateTimeExact: format: string -> Decoder<DateTime voption>
    val dateTimeOffsetExact: format: string -> Decoder<DateTimeOffset voption>
    val timeSpanExact: format: string -> Decoder<TimeSpan voption>

    val dateTimeExactWith:
      format: string -> provider: IFormatProvider -> style: Globalization.DateTimeStyles -> Decoder<DateTime voption>

    val dateTimeOffsetExactWith:
      format: string ->
      provider: IFormatProvider ->
      style: Globalization.DateTimeStyles ->
        Decoder<DateTimeOffset voption>

    val timeSpanExactWith:
      format: string -> provider: IFormatProvider -> style: Globalization.TimeSpanStyles -> Decoder<TimeSpan voption>

    val map<'TValue> : Decoder<'TValue> -> Decoder<Map<string, 'TValue> voption>
    val dict<'TValue> : Decoder<'TValue> -> Decoder<System.Collections.Generic.Dictionary<string, 'TValue> voption>

    /// Decodes an optional child element by local name.
    [<Class>]
    type Element =
      static member inline get:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult voption, DecodeError>)

      static member inline get:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult voption, DecodeError list>)

      static member inline seq:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult seq voption, DecodeError>)

      static member inline seq:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult seq voption, DecodeError list>)

      static member inline list:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult list voption, DecodeError>)

      static member inline list:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult list voption, DecodeError list>)

      static member inline array:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult array voption, DecodeError>)

      static member inline array:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult array voption, DecodeError list>)

      static member inline map:
        name: string * decoder: Decoder<'TValue> -> (XmlElement -> Result<Map<string, 'TValue> voption, DecodeError>)

      static member inline map:
        name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue> voption, DecodeError list>)

      static member inline dict:
        name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> voption, DecodeError>)

      static member inline dict:
        name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> voption, DecodeError list>)

      /// Decodes an optional attribute by local name.
      static member inline get:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult voption, DecodeError>)

      static member inline get:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult voption, DecodeError list>)

      static member inline seq:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult seq voption, DecodeError>)

      static member inline seq:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult seq voption, DecodeError list>)

      static member inline list:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult list voption, DecodeError>)

      static member inline list:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult list voption, DecodeError list>)

      static member inline array:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult array voption, DecodeError>)

      static member inline array:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult array voption, DecodeError list>)

      static member inline map:
        namespaceUri: string * name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue> voption, DecodeError>)

      static member inline map:
        namespaceUri: string * name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<Map<string, 'TValue> voption, DecodeError list>)

      static member inline dict:
        namespaceUri: string * name: string * decoder: Decoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> voption, DecodeError>)

      static member inline dict:
        namespaceUri: string * name: string * decoder: IndexedMapCollectErrorsDecoder<'TValue> ->
          (XmlElement -> Result<System.Collections.Generic.Dictionary<string, 'TValue> voption, DecodeError list>)

    [<Class>]
    type Attribute =
      static member inline get:
        namespaceUri: string * name: string * decoder: Decoder<'TResult> ->
          (XmlElement -> Result<'TResult voption, DecodeError>)

      static member inline get:
        namespaceUri: string * name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult voption, DecodeError list>)

      static member inline get:
        name: string * decoder: Decoder<'TResult> -> (XmlElement -> Result<'TResult voption, DecodeError>)

      static member inline get:
        name: string * decoder: CollectErrorsDecoder<'TResult> ->
          (XmlElement -> Result<'TResult voption, DecodeError list>)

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

  /// Entry points that parse XML text and run a decoder on the document element.
  [<Class>]
  type Decoding =
    static member inline fromString: value: string * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>
    static member inline fromBytes: value: byte array * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>

    static member inline fromStream:
      value: IO.Stream * decoder: Decoder<'TResult> -> Threading.Tasks.Task<Result<'TResult, DecodeError>>

    static member inline fromElement: element: XmlElement * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>

    static member inline fromStringCol:
      value: string * decoder: CollectErrorsDecoder<'TResult> -> Result<'TResult, DecodeError list>

    static member inline fromBytesCol:
      value: byte array * decoder: CollectErrorsDecoder<'TResult> -> Result<'TResult, DecodeError list>

    static member inline fromStreamCol:
      value: IO.Stream * decoder: CollectErrorsDecoder<'TResult> ->
        Threading.Tasks.Task<Result<'TResult, DecodeError list>>

    static member inline auto: value: string -> Result<'TResult, DecodeError>
    static member inline auto: value: byte array -> Result<'TResult, DecodeError>
    static member inline auto: value: IO.Stream -> Threading.Tasks.Task<Result<'TResult, DecodeError>>
    static member inline autoWithOptions: value: string * options: XmlSerializerOptions -> Result<'TResult, DecodeError>

    static member inline autoWithOptions:
      value: byte array * options: XmlSerializerOptions -> Result<'TResult, DecodeError>

    static member inline autoWithOptions:
      value: IO.Stream * options: XmlSerializerOptions -> Threading.Tasks.Task<Result<'TResult, DecodeError>>
