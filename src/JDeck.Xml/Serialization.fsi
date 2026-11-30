namespace JDeck.Xml

open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Serialization

exception DecodingException of DecodeError

module Codec =
  val useEncoder: encoder: Encoder<'T> -> options: XmlSerializerOptions -> XmlSerializerOptions
  val useDecoder: decoder: Decoder<'T> -> options: XmlSerializerOptions -> XmlSerializerOptions
  val useCodec: encoder: Encoder<'T> * decoder: Decoder<'T> -> options: XmlSerializerOptions -> XmlSerializerOptions

  val useDecoderWithOptions:
    decoderFactory: (XmlSerializerOptions -> Decoder<'T>) -> options: XmlSerializerOptions -> XmlSerializerOptions

  val useEncoderWithOptions:
    encoderFactory: (XmlSerializerOptions -> Encoder<'T>) -> options: XmlSerializerOptions -> XmlSerializerOptions

  val useCodecWithOptions:
    encoderFactory: (XmlSerializerOptions -> Encoder<'T>) * decoderFactory: (XmlSerializerOptions -> Decoder<'T>) ->
      options: XmlSerializerOptions ->
        XmlSerializerOptions
