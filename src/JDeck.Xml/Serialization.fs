namespace JDeck.Xml

open System
open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Serialization

exception DecodingException of DecodeError

type private JDeckConverter<'T>
  (
    ?encoder: Encoder<'T>,
    ?decoder: Decoder<'T>,
    ?encoderFactory: XmlSerializerOptions -> Encoder<'T>,
    ?decoderFactory: XmlSerializerOptions -> Decoder<'T>
  ) =
  inherit XmlConverter<'T>()

  override _.Read
    (reader: byref<Utf8XmlReader>, _: Type, options: XmlSerializerOptions)
    =
    let activeDecoder =
      match decoderFactory with
      | Some factory -> Some(factory options)
      | None -> decoder

    match activeDecoder with
    | Some decode ->
      use doc = XmlDocument.ParseValue(&reader)

      match decode doc.RootElement with
      | Ok value -> value
      | Error err -> raise(DecodingException err)
    | None -> XmlSerializer.Deserialize<'T>(&reader, options)

  override _.Write
    (writer: Utf8XmlWriter, value: 'T, options: XmlSerializerOptions)
    =
    let activeEncoder =
      match encoderFactory with
      | Some factory -> Some(factory options)
      | None -> encoder

    match activeEncoder with
    | Some encode -> (encode value).WriteTo(writer)
    | None -> XmlSerializer.Serialize(writer, value, options)

module Codec =
  let useEncoder (encoder: Encoder<'T>) (options: XmlSerializerOptions) =
    options.Converters.Insert(0, JDeckConverter<'T>(encoder = encoder))
    options

  let useDecoder (decoder: Decoder<'T>) (options: XmlSerializerOptions) =
    options.Converters.Insert(0, JDeckConverter<'T>(decoder = decoder))
    options

  let useCodec
    (encoder: Encoder<'T>, decoder: Decoder<'T>)
    (options: XmlSerializerOptions)
    =
    options.Converters.Insert(
      0,
      JDeckConverter<'T>(encoder = encoder, decoder = decoder)
    )

    options

  let useDecoderWithOptions
    (decoderFactory: XmlSerializerOptions -> Decoder<'T>)
    (options: XmlSerializerOptions)
    =
    options.Converters.Insert(
      0,
      JDeckConverter<'T>(decoderFactory = decoderFactory)
    )

    options

  let useEncoderWithOptions
    (encoderFactory: XmlSerializerOptions -> Encoder<'T>)
    (options: XmlSerializerOptions)
    =
    options.Converters.Insert(
      0,
      JDeckConverter<'T>(encoderFactory = encoderFactory)
    )

    options

  let useCodecWithOptions
    (
      encoderFactory: XmlSerializerOptions -> Encoder<'T>,
      decoderFactory: XmlSerializerOptions -> Decoder<'T>
    )
    (options: XmlSerializerOptions)
    =
    options.Converters.Insert(
      0,
      JDeckConverter<'T>(
        encoderFactory = encoderFactory,
        decoderFactory = decoderFactory
      )
    )

    options
