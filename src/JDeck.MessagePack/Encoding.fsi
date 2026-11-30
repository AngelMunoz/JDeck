namespace JDeck.MessagePack

open System
open System.Collections.Generic
open Nerdbank.MessagePack

/// Encodes a value into a MessagePackValue.
type Encoder<'T> = 'T -> MessagePackValue

[<AutoOpen>]
module Encoding =
  module Encode =
    val inline nil: unit -> MessagePackValue
    val inline string: value: string -> MessagePackValue
    val inline boolean: value: bool -> MessagePackValue
    val inline char: value: char -> MessagePackValue
    val guid: value: Guid -> MessagePackValue
    val inline byte: value: byte -> MessagePackValue
    val inline int: value: int -> MessagePackValue
    val inline int64: value: int64 -> MessagePackValue
    val inline float: value: float -> MessagePackValue
    val inline single: value: single -> MessagePackValue
    val inline int16: value: int16 -> MessagePackValue
    val inline uint16: value: uint16 -> MessagePackValue
    val inline uint32: value: uint32 -> MessagePackValue
    val inline uint64: value: uint64 -> MessagePackValue
    val inline sbyte: value: sbyte -> MessagePackValue
    val decimal: value: decimal -> MessagePackValue
    val dateTime: value: DateTime -> MessagePackValue
    val inline dateTimeOffset: value: DateTimeOffset -> MessagePackValue
    val inline timeSpan: value: TimeSpan -> MessagePackValue
    val inline binary: value: byte array -> MessagePackValue
    val inline array: values: MessagePackValue array -> MessagePackValue
    val inline map: values: IReadOnlyDictionary<MessagePackValue, MessagePackValue> -> MessagePackValue
    val inline sequence: values: 'T seq * encoder: Encoder<'T> -> MessagePackValue
    val inline entryMap: values: (string * MessagePackValue) seq -> MessagePackValue
