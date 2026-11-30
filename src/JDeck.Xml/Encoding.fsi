namespace JDeck.Xml

open System
open System.Collections.Generic
open CloudNimble.Text.Xml.Nodes

type Encoder<'T> = 'T -> XmlNode
type MapEntryEncoder<'Key, 'Value> = 'Key * 'Value -> string * XmlNode

[<AutoOpen>]
module Encoding =
  /// Provides functions for encoding values to XML nodes.
  /// All primitives format invariantly. Text values carry no type marker:
  /// XML has no native boolean, date, or null literal, so decoders parse
  /// the same lexical forms back.
  module Encode =
    /// Encodes null as an empty text node. XML has no null literal;
    /// to emit xsi:nil, build an element and set the nil attribute on it.
    val inline Null: unit -> XmlNode
    val inline string: value: string -> XmlNode
    val inline boolean: value: bool -> XmlNode
    val inline char: value: char -> XmlNode
    val inline guid: value: Guid -> XmlNode
    val inline byte: value: byte -> XmlNode
    val inline int: value: int -> XmlNode
    val inline int64: value: int64 -> XmlNode
    val inline float: value: float -> XmlNode
    val inline single: value: single -> XmlNode
    val inline int16: value: int16 -> XmlNode
    val inline uint16: value: uint16 -> XmlNode
    val inline uint32: value: uint32 -> XmlNode
    val inline uint64: value: uint64 -> XmlNode
    val inline sbyte: value: sbyte -> XmlNode
    val inline decimal: value: decimal -> XmlNode
    val inline dateTime: value: DateTime -> XmlNode
    val inline dateTimeOffset: value: DateTimeOffset -> XmlNode
    val inline timeSpan: value: TimeSpan -> XmlNode
    val inline dateTimeExact: format: string -> value: DateTime -> XmlNode
    val inline dateTimeOffsetExact: format: string -> value: DateTimeOffset -> XmlNode
    val inline timeSpanExact: format: string -> value: TimeSpan -> XmlNode
    val inline dateTimeExactWith: format: string -> provider: IFormatProvider -> value: DateTime -> XmlNode
    val inline dateTimeOffsetExactWith: format: string -> provider: IFormatProvider -> value: DateTimeOffset -> XmlNode
    val inline timeSpanExactWith: format: string -> provider: IFormatProvider -> value: TimeSpan -> XmlNode
    /// Builds an element node with the given local name and child nodes.
    val inline element: name: string -> children: XmlNode seq -> XmlNode
    /// Builds an element node with the given local name holding a single value node.
    val inline textElement: name: string -> value: XmlNode -> XmlNode
    /// Sets an attribute on an element node and returns the node.
    val inline attribute: name: string * value: string -> node: XmlNode -> XmlNode
    /// Builds an element node in one namespace. An empty prefix writes the default namespace.
    val inline elementNS: namespaceUri: string * prefix: string * name: string -> children: XmlNode seq -> XmlNode
    /// Builds an element node in one namespace holding a single value node.
    val inline textElementNS: namespaceUri: string * prefix: string * name: string -> value: XmlNode -> XmlNode

    /// Sets a namespaced attribute on an element node and returns the node.
    val inline attributeNS:
      namespaceUri: string * prefix: string * name: string * value: string -> node: XmlNode -> XmlNode

    /// Declares one namespace prefix on an element node and returns the node.
    val inline namespaceDeclaration: prefix: string * namespaceUri: string -> node: XmlNode -> XmlNode
    /// Encodes each value, producing the sequence of child nodes.
    val inline sequence: values: 'T seq * encoder: Encoder<'T> -> XmlNode seq

    /// Encodes each map entry as a child element named by the entry encoder.
    val inline map<'Key, 'Value> :
      values: IDictionary<'Key, 'Value> * encoder: MapEntryEncoder<'Key, 'Value> -> XmlNode seq
