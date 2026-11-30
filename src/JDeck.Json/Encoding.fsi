namespace JDeck

open System
open System.Collections.Generic
open System.Text.Json.Nodes

type Encoder<'T> = 'T -> JsonNode
type MapEntryEncoder<'Key, 'Value> = 'Key * 'Value -> string * JsonNode

[<AutoOpen>]
module Encoding =
  /// <summary>Provides functions for encoding values to JSON nodes.</summary>
  module Encode =
    val inline Null: unit -> JsonNode
    val inline string: value: string -> JsonNode
    val inline boolean: value: bool -> JsonNode
    val inline char: value: char -> JsonNode
    val inline guid: value: Guid -> JsonNode
    val inline byte: value: byte -> JsonNode
    val inline int: value: int -> JsonNode
    val inline int64: value: int64 -> JsonNode
    val inline float: value: float -> JsonNode
    val inline single: value: single -> JsonNode
    val inline int16: value: int16 -> JsonNode
    val inline uint16: value: uint16 -> JsonNode
    val inline uint32: value: uint32 -> JsonNode
    val inline uint64: value: uint64 -> JsonNode
    val inline sbyte: value: sbyte -> JsonNode
    val inline decimal: value: decimal -> JsonNode
    val inline dateTime: value: DateTime -> JsonNode
    val inline dateTimeOffset: value: DateTimeOffset -> JsonNode
    val inline timeSpan: value: TimeSpan -> JsonNode
    val inline dateTimeExact: format: string -> value: DateTime -> JsonNode
    val inline dateTimeOffsetExact: format: string -> value: DateTimeOffset -> JsonNode
    val inline timeSpanExact: format: string -> value: TimeSpan -> JsonNode
    val inline dateTimeExactWith: format: string -> provider: IFormatProvider -> value: DateTime -> JsonNode
    val inline dateTimeOffsetExactWith: format: string -> provider: IFormatProvider -> value: DateTimeOffset -> JsonNode
    val inline timeSpanExactWith: format: string -> provider: IFormatProvider -> value: TimeSpan -> JsonNode
    val inline property: name: string * value: JsonNode -> jsonObject: JsonObject -> JsonObject
    val inline sequence: values: 'T seq * encoder: Encoder<'T> -> jsonArray: JsonArray -> JsonNode
    val inline mixedSeq: values: JsonNode seq -> jsonArray: JsonArray -> JsonNode

    val inline map<'Key, 'Value> :
      values: IDictionary<'Key, 'Value> * encoder: MapEntryEncoder<'Key, 'Value> -> JsonObject

  /// <summary>Provides functions for creating JSON nodes.</summary>
  [<Class>]
  type Json =
    /// <summary>Creates an empty JSON object.</summary>
    static member inline empty: unit -> JsonObject
    /// <summary>Creates a JSON object with the provided sequence.</summary>
    static member inline object: values: (string * JsonNode) seq -> JsonObject
    /// <summary>Creates a JSON object from a sequence of key-value pairs.</summary>
    static member inline object: values: KeyValuePair<string, JsonNode> seq -> JsonObject
    /// <summary>Creates a JsonArray from a sequence of values and an encoder.</summary>
    static member inline sequence: values: 'T seq * encoder: Encoder<'T> -> JsonNode
    /// <summary>Creates a JsonArray from a sequence of JsonNodes.</summary>
    static member inline sequence: values: JsonNode seq -> JsonNode
