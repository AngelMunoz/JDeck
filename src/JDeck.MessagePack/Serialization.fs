namespace JDeck.MessagePack

open System
open System.Buffers
open System.IO
open Nerdbank.MessagePack
open PolyType
open PolyType.ReflectionProvider

exception DecodingException of DecodeError

/// Bridges JDeck encoders/decoders and MessagePackSerializer. The converter
/// writes exactly one MessagePack structure per Write/Read call by
/// delegating the value itself to the built-in MessagePackValue converter
/// obtained from the active context, and honors DepthStep before delegating.
type private JDeckConverter<'T>
  (
    ?encoder: Encoder<'T>,
    ?decoder: Decoder<'T>,
    ?encoderFactory: SerializationContext -> Encoder<'T>,
    ?decoderFactory: SerializationContext -> Decoder<'T>
  ) =
  inherit MessagePackConverter<'T>()

  let valueShape =
    ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

  override _.Write
    (
      writer: byref<MessagePackWriter>,
      value: inref<'T>,
      context: SerializationContext
    ) =
    let mutable active = context

    let activeEncoder =
      match encoderFactory with
      | Some factory -> Some(factory active)
      | None -> encoder

    match activeEncoder with
    | Some encode ->
      active.DepthStep()
      let mutable encoded = encode value
      let converter = active.GetConverter<MessagePackValue>(valueShape)
      converter.Write(&writer, &encoded, active)
    | None ->
      raise(NotSupportedException("No encoder was registered for this type."))

  override _.Read
    (reader: byref<MessagePackReader>, context: SerializationContext)
    : 'T =
    let mutable active = context

    let activeDecoder =
      match decoderFactory with
      | Some factory -> Some(factory active)
      | None -> decoder

    match activeDecoder with
    | Some decodeValue ->
      active.DepthStep()
      let converter = active.GetConverter<MessagePackValue>(valueShape)
      let value = converter.Read(&reader, active)

      match decodeValue value with
      | Ok decoded -> decoded
      | Error err -> raise(DecodingException err)
    | None ->
      raise(NotSupportedException("No decoder was registered for this type."))

module Codec =
  // MessagePackSerializer is an immutable C# record, and F# has no `with`
  // syntax for it, so Codec builds a fresh instance: it installs the
  // combined converter collection (new converter first), then copies the
  // remaining public init settings from the input serializer.
  let private withConverter
    (serializer: MessagePackSerializer)
    (converter: MessagePackConverter)
    =
    let existing = serializer.Converters |> Seq.toArray
    let combined = Array.append [| converter |] existing

    let collection =
      ConverterCollection.Create(ReadOnlySpan<MessagePackConverter>(combined))

    let fresh = MessagePackSerializer()

    for property in typeof<MessagePackSerializer>.GetProperties() do
      let setter = property.SetMethod

      if setter <> null && setter.IsPublic && property.CanRead then
        let value =
          if property.Name = "Converters" then
            box collection
          else
            property.GetValue(serializer)

        property.SetValue(fresh, value)

    fresh

  let useEncoder (serializer: MessagePackSerializer) (encoder: Encoder<'T>) =
    withConverter
      serializer
      (JDeckConverter<'T>(encoder = encoder) :> MessagePackConverter)

  let useDecoder (serializer: MessagePackSerializer) (decoder: Decoder<'T>) =
    withConverter
      serializer
      (JDeckConverter<'T>(decoder = decoder) :> MessagePackConverter)

  let useCodec
    (serializer: MessagePackSerializer)
    (encoder: Encoder<'T>, decoder: Decoder<'T>)
    =
    withConverter
      serializer
      (JDeckConverter<'T>(encoder = encoder, decoder = decoder)
      :> MessagePackConverter)

  let useEncoderWithContext
    (serializer: MessagePackSerializer)
    (encoderFactory: SerializationContext -> Encoder<'T>)
    =
    withConverter
      serializer
      (JDeckConverter<'T>(encoderFactory = encoderFactory)
      :> MessagePackConverter)

  let useDecoderWithContext
    (serializer: MessagePackSerializer)
    (decoderFactory: SerializationContext -> Decoder<'T>)
    =
    withConverter
      serializer
      (JDeckConverter<'T>(decoderFactory = decoderFactory)
      :> MessagePackConverter)

  let useCodecWithContext
    (serializer: MessagePackSerializer)
    (
      encoderFactory: SerializationContext -> Encoder<'T>,
      decoderFactory: SerializationContext -> Decoder<'T>
    ) =
    withConverter
      serializer
      (JDeckConverter<'T>(
        encoderFactory = encoderFactory,
        decoderFactory = decoderFactory
      )
      :> MessagePackConverter)

[<Class>]
type Serializing =
  static member private valueShape =
    ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

  static member toBytes(value: 'T, encoder: Encoder<'T>) : byte array =
    Serializing.toBytes(MessagePackSerializer(), value, encoder)

  static member toBytes
    (serializer: MessagePackSerializer, value: 'T, encoder: Encoder<'T>)
    : byte array =
    let mutable encoded = encoder value
    serializer.Serialize(&encoded, Serializing.valueShape)

  static member toStream(stream: Stream, value: 'T, encoder: Encoder<'T>) =
    Serializing.toStream(MessagePackSerializer(), stream, value, encoder)

  static member toStream
    (
      serializer: MessagePackSerializer,
      stream: Stream,
      value: 'T,
      encoder: Encoder<'T>
    ) =
    let mutable encoded = encoder value
    serializer.Serialize(stream, &encoded, Serializing.valueShape)

  static member auto(value: 'T) : byte array =
    Serializing.auto(MessagePackSerializer(), value)

  static member auto
    (serializer: MessagePackSerializer, value: 'T)
    : byte array =
    Serializing.autoWithShape(
      serializer,
      ReflectionTypeShapeProvider.Default.GetTypeShape<'T>(),
      value
    )

  static member autoWithShape(shape: ITypeShape<'T>, value: 'T) : byte array =
    Serializing.autoWithShape(MessagePackSerializer(), shape, value)

  static member autoWithShape
    (serializer: MessagePackSerializer, shape: ITypeShape<'T>, value: 'T)
    : byte array =
    let mutable outgoing = value
    serializer.Serialize(&outgoing, shape)

  static member autoToStream(stream: Stream, value: 'T) =
    Serializing.autoToStream(
      MessagePackSerializer(),
      stream,
      ReflectionTypeShapeProvider.Default.GetTypeShape<'T>(),
      value
    )

  static member autoToStream
    (
      serializer: MessagePackSerializer,
      stream: Stream,
      shape: ITypeShape<'T>,
      value: 'T
    ) =
    let mutable outgoing = value
    serializer.Serialize(stream, &outgoing, shape)

[<Class>]
type Decoding =
  static member fromValue(value: MessagePackValue, decoder: Decoder<'TResult>) =
    decoder value

  static member fromValueCol
    (value: MessagePackValue, decoder: CollectErrorsDecoder<'TResult>)
    =
    decoder value

  static member fromMemory
    (buffer: ReadOnlyMemory<byte>, decoder: Decoder<'TResult>)
    =
    try
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let value = serializer.Deserialize(buffer, shape)
      decoder value
    with ex ->
      DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
      |> DecodeError.withException ex
      |> Error

  static member fromMemoryCol
    (buffer: ReadOnlyMemory<byte>, decoder: CollectErrorsDecoder<'TResult>)
    =
    try
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let value = serializer.Deserialize(buffer, shape)
      decoder value
    with ex ->
      [
        DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
        |> DecodeError.withException ex
      ]
      |> Error

  static member fromSequence
    (buffer: ReadOnlySequence<byte>, decoder: Decoder<'TResult>)
    =
    try
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let mutable sequence = buffer
      let value = serializer.Deserialize(&sequence, shape)
      decoder value
    with ex ->
      DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
      |> DecodeError.withException ex
      |> Error

  static member fromSequenceCol
    (buffer: ReadOnlySequence<byte>, decoder: CollectErrorsDecoder<'TResult>)
    =
    try
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let mutable sequence = buffer
      let value = serializer.Deserialize(&sequence, shape)
      decoder value
    with ex ->
      [
        DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
        |> DecodeError.withException ex
      ]
      |> Error

  static member fromStream(stream: Stream, decoder: Decoder<'TResult>) =
    try
      use buffer = new MemoryStream()
      stream.CopyTo(buffer)
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let value =
        serializer.Deserialize(ReadOnlyMemory(buffer.ToArray()), shape)

      decoder value
    with ex ->
      DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
      |> DecodeError.withException ex
      |> Error

  static member fromStreamCol
    (stream: Stream, decoder: CollectErrorsDecoder<'TResult>)
    =
    try
      use buffer = new MemoryStream()
      stream.CopyTo(buffer)
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let value =
        serializer.Deserialize(ReadOnlyMemory(buffer.ToArray()), shape)

      decoder value
    with ex ->
      [
        DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
        |> DecodeError.withException ex
      ]
      |> Error

  static member fromBytes(bytes: byte array, decoder: Decoder<'TResult>) =
    try
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let value = serializer.Deserialize(ReadOnlyMemory(bytes), shape)

      decoder value
    with ex ->
      DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
      |> DecodeError.withException ex
      |> Error

  static member fromBytesCol
    (bytes: byte array, decoder: CollectErrorsDecoder<'TResult>)
    =
    try
      let serializer = MessagePackSerializer()

      let shape =
        ReflectionTypeShapeProvider.Default.GetTypeShape<MessagePackValue>()

      let value = serializer.Deserialize(ReadOnlyMemory(bytes), shape)

      decoder value
    with ex ->
      [
        DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
        |> DecodeError.withException ex
      ]
      |> Error

  static member auto(bytes: byte array) : Result<'TResult, DecodeError> =
    Decoding.auto(MessagePackSerializer(), bytes)

  static member auto
    (serializer: MessagePackSerializer, bytes: byte array)
    : Result<'TResult, DecodeError> =
    Decoding.autoWithShape(
      serializer,
      ReflectionTypeShapeProvider.Default.GetTypeShape<'TResult>(),
      bytes
    )

  static member auto(stream: Stream) : Result<'TResult, DecodeError> =
    Decoding.auto(MessagePackSerializer(), stream)

  static member auto
    (serializer: MessagePackSerializer, stream: Stream)
    : Result<'TResult, DecodeError> =
    try
      let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<'TResult>()

      Ok(serializer.Deserialize(stream, shape))
    with ex ->
      DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
      |> DecodeError.withException ex
      |> Error

  static member autoFromMemory
    (serializer: MessagePackSerializer, buffer: ReadOnlyMemory<byte>)
    : Result<'TResult, DecodeError> =
    try
      let shape = ReflectionTypeShapeProvider.Default.GetTypeShape<'TResult>()

      Ok(serializer.Deserialize(buffer, shape))
    with ex ->
      DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
      |> DecodeError.withException ex
      |> Error

  static member autoWithShape
    (shape: ITypeShape<'TResult>, bytes: byte array)
    : Result<'TResult, DecodeError> =
    Decoding.autoWithShape(MessagePackSerializer(), shape, bytes)

  static member autoWithShape
    (
      serializer: MessagePackSerializer,
      shape: ITypeShape<'TResult>,
      bytes: byte array
    ) : Result<'TResult, DecodeError> =

    try
      let value = serializer.Deserialize(ReadOnlyMemory(bytes), shape)
      Ok value
    with ex ->
      DecodeError.ofError<'TResult>(MessagePackValue.Nil, "")
      |> DecodeError.withException ex
      |> Error
