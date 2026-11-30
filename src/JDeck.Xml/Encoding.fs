namespace JDeck.Xml

open System
open System.Collections.Generic
open System.Globalization
open CloudNimble.Text.Xml.Nodes

type Encoder<'T> = 'T -> XmlNode
type MapEntryEncoder<'Key, 'Value> = 'Key * 'Value -> string * XmlNode

[<AutoOpen>]
module Encoding =

  module Encode =
    let inline Null () : XmlNode = XmlTextNode("") :> XmlNode

    let inline string (value: string) : XmlNode = XmlTextNode(value) :> XmlNode

    let inline boolean (value: bool) : XmlNode =
      XmlTextNode(if value then "true" else "false") :> XmlNode

    let inline char (value: char) : XmlNode =
      XmlTextNode(value.ToString()) :> XmlNode

    let inline guid (value: Guid) : XmlNode =
      XmlTextNode(value.ToString()) :> XmlNode

    let inline byte (value: byte) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline int (value: int) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline int64 (value: int64) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline float (value: float) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline single (value: single) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline int16 (value: int16) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline uint16 (value: uint16) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline uint32 (value: uint32) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline uint64 (value: uint64) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline sbyte (value: sbyte) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline decimal (value: decimal) : XmlNode =
      XmlTextNode(value.ToString(CultureInfo.InvariantCulture)) :> XmlNode

    let inline dateTime (value: DateTime) : XmlNode =
      XmlTextNode(value.ToString("o", CultureInfo.InvariantCulture)) :> XmlNode

    let inline dateTimeOffset (value: DateTimeOffset) : XmlNode =
      XmlTextNode(value.ToString("o", CultureInfo.InvariantCulture)) :> XmlNode

    let inline timeSpan (value: TimeSpan) : XmlNode =
      XmlTextNode(value.ToString("c", CultureInfo.InvariantCulture)) :> XmlNode

    let inline dateTimeExact (format: string) (value: DateTime) : XmlNode =
      XmlTextNode(value.ToString(format, CultureInfo.InvariantCulture))
      :> XmlNode

    let inline dateTimeOffsetExact
      (format: string)
      (value: DateTimeOffset)
      : XmlNode =
      XmlTextNode(value.ToString(format, CultureInfo.InvariantCulture))
      :> XmlNode

    let inline timeSpanExact (format: string) (value: TimeSpan) : XmlNode =
      XmlTextNode(value.ToString(format, CultureInfo.InvariantCulture))
      :> XmlNode

    let inline dateTimeExactWith
      (format: string)
      (provider: IFormatProvider)
      (value: DateTime)
      : XmlNode =
      XmlTextNode(value.ToString(format, provider)) :> XmlNode

    let inline dateTimeOffsetExactWith
      (format: string)
      (provider: IFormatProvider)
      (value: DateTimeOffset)
      : XmlNode =
      XmlTextNode(value.ToString(format, provider)) :> XmlNode

    let inline timeSpanExactWith
      (format: string)
      (provider: IFormatProvider)
      (value: TimeSpan)
      : XmlNode =
      XmlTextNode(value.ToString(format, provider)) :> XmlNode

    let inline element (name: string) (children: XmlNode seq) : XmlNode =
      let node = XmlElementNode(name)

      for child in children do
        node.Children.Add(child)

      node :> XmlNode

    let inline textElement (name: string) (value: XmlNode) : XmlNode =
      element name [ value ]

    /// Builds an element node in one namespace. The prefix can be an
    /// empty string, which writes the namespace as the default namespace.
    let inline elementNS
      (namespaceUri: string, prefix: string, name: string)
      (children: XmlNode seq)
      : XmlNode =
      let node = XmlElementNode(name, namespaceUri, prefix)

      for child in children do
        node.Children.Add(child)

      node :> XmlNode

    /// Builds an element node in one namespace holding a single value node.
    let inline textElementNS
      (namespaceUri: string, prefix: string, name: string)
      (value: XmlNode)
      : XmlNode =
      elementNS (namespaceUri, prefix, name) [ value ]

    /// Sets a namespaced attribute on an element node and returns the node.
    /// An empty prefix with a non-empty namespace lets the writer choose
    /// a prefix. An empty namespace URI is a plain attribute.
    let inline attributeNS
      (namespaceUri: string, prefix: string, name: string, value: string)
      (node: XmlNode)
      : XmlNode =
      match node with
      | :? XmlElementNode as element ->
        element.Attributes.Add(
          XmlAttributeNode(name, value, namespaceUri, prefix)
        )

        node
      | _ ->
        raise
        <| ArgumentException(
          $"Cannot set attribute '{name}' on a non-element node.",
          nameof node
        )

    /// Declares one namespace prefix on an element node and returns it.
    /// Use this on a root element so child prefixes have one declaration.
    let inline namespaceDeclaration
      (prefix: string, namespaceUri: string)
      (node: XmlNode)
      : XmlNode =
      match node with
      | :? XmlElementNode as element ->
        let declaration =
          if String.IsNullOrEmpty prefix then
            XmlAttributeNode("xmlns", namespaceUri)
          else
            XmlAttributeNode(prefix, namespaceUri, "", "xmlns")

        element.Attributes.Add(declaration)
        node
      | _ ->
        raise
        <| ArgumentException(
          "Cannot declare a namespace on a non-element node.",
          nameof node
        )

    let inline attribute
      (name: string, value: string)
      (node: XmlNode)
      : XmlNode =
      match node with
      | :? XmlElementNode as element ->
        element.SetAttribute(name, value) |> ignore
        node
      | _ ->
        raise
        <| ArgumentException(
          $"Cannot set attribute '{name}' on a non-element node.",
          nameof node
        )

    let inline sequence (values: 'T seq, encoder: Encoder<'T>) : XmlNode seq =
      values |> Seq.map encoder

    let inline map<'Key, 'Value>
      (values: IDictionary<'Key, 'Value>, encoder: MapEntryEncoder<'Key, 'Value>) : XmlNode seq =
      seq {
        for KeyValue(key, value) in values do
          let name, content = encoder(key, value)
          yield element name [ content ]
      }
