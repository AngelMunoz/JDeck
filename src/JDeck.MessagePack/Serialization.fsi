namespace JDeck.MessagePack

open System
open Nerdbank.MessagePack
open PolyType

exception DecodingException of DecodeError

module Codec =
  /// Registers an encoder and returns a new serializer. The input
  /// serializer keeps its other settings: only the converter collection
  /// changes, with the new converter first.
  val useEncoder: serializer: MessagePackSerializer -> encoder: Encoder<'T> -> MessagePackSerializer

  /// Registers a decoder and returns a new serializer. The input
  /// serializer keeps its other settings: only the converter collection
  /// changes, with the new converter first. Decoder failures raise
  /// DecodingException, which MessagePackSerializer wraps in
  /// MessagePackSerializationException.
  val useDecoder: serializer: MessagePackSerializer -> decoder: Decoder<'T> -> MessagePackSerializer

  /// Registers an encoder and a decoder and returns a new serializer. The
  /// input serializer keeps its other settings: only the converter
  /// collection changes, with the new converter first. Decoder failures
  /// raise DecodingException, which MessagePackSerializer wraps in
  /// MessagePackSerializationException.
  val useCodec:
    serializer: MessagePackSerializer -> encoder: Encoder<'T> * decoder: Decoder<'T> -> MessagePackSerializer

  /// Registers an encoder factory that receives the active serialization
  /// context on each operation, and returns a new serializer.
  val useEncoderWithContext:
    serializer: MessagePackSerializer -> encoderFactory: (SerializationContext -> Encoder<'T>) -> MessagePackSerializer

  /// Registers a decoder factory that receives the active serialization
  /// context on each operation, and returns a new serializer. Decoder
  /// failures raise DecodingException, which MessagePackSerializer wraps in
  /// MessagePackSerializationException.
  val useDecoderWithContext:
    serializer: MessagePackSerializer -> decoderFactory: (SerializationContext -> Decoder<'T>) -> MessagePackSerializer

  /// Registers encoder and decoder factories that receive the active
  /// serialization context on each operation, and returns a new serializer.
  /// Decoder failures raise DecodingException, which MessagePackSerializer
  /// wraps in MessagePackSerializationException.
  val useCodecWithContext:
    serializer: MessagePackSerializer ->
    encoderFactory: (SerializationContext -> Encoder<'T>) * decoderFactory: (SerializationContext -> Decoder<'T>) ->
      MessagePackSerializer

/// Serializes F# values and manual encoder output to MessagePack bytes.
/// Automatic members use a PolyType shape. Manual members run one encoder
/// to a MessagePackValue, then write that value with the serializer.
[<Class>]
type Serializing =
  /// Encodes one value with the encoder, then serializes the resulting
  /// MessagePackValue with a default serializer.
  static member toBytes: value: 'T * encoder: Encoder<'T> -> byte array

  /// Encodes one value with the encoder, then serializes the resulting
  /// MessagePackValue with the given serializer.
  static member toBytes: serializer: MessagePackSerializer * value: 'T * encoder: Encoder<'T> -> byte array

  /// Encodes one value with the encoder, then writes it to the stream.
  static member toStream: stream: IO.Stream * value: 'T * encoder: Encoder<'T> -> unit

  /// Encodes one value with the encoder, then writes it to the stream
  /// with the given serializer.
  static member toStream:
    serializer: MessagePackSerializer * stream: IO.Stream * value: 'T * encoder: Encoder<'T> -> unit

  /// Serializes one value with the reflection shape provider.
  static member auto: value: 'T -> byte array

  /// Serializes one value with the given serializer and the reflection shape.
  static member auto: serializer: MessagePackSerializer * value: 'T -> byte array

  /// Serializes one value with the given shape.
  static member autoWithShape: shape: ITypeShape<'T> * value: 'T -> byte array

  /// Serializes one value with the given serializer and shape.
  static member autoWithShape: serializer: MessagePackSerializer * shape: ITypeShape<'T> * value: 'T -> byte array

  /// Serializes one value to a stream with the reflection shape provider.
  static member autoToStream: stream: IO.Stream * value: 'T -> unit

  /// Serializes one value to a stream with the given serializer and shape.
  static member autoToStream:
    serializer: MessagePackSerializer * stream: IO.Stream * shape: ITypeShape<'T> * value: 'T -> unit

/// Decodes MessagePack payloads with JDeck decoders or automatic shapes.
/// There is no fromString: MessagePack is a binary format.
[<Class>]
type Decoding =
  /// Runs the decoder on one already decoded MessagePackValue.
  /// This is the full-document entry point for values held in memory.
  static member fromValue: value: MessagePackValue * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>

  /// Runs the collect-errors decoder on one already decoded value.
  static member fromValueCol:
    value: MessagePackValue * decoder: CollectErrorsDecoder<'TResult> -> Result<'TResult, DecodeError list>

  /// Deserializes one MessagePackValue from the bytes, then runs the
  /// decoder on it. Serializer failures become DecodeError values whose
  /// value is Nil, since no value was decoded.
  static member fromBytes: bytes: byte array * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>

  /// Deserializes one MessagePackValue from the memory, then runs the decoder.
  static member fromMemory: buffer: ReadOnlyMemory<byte> * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>

  /// Deserializes one MessagePackValue from the memory, then runs the collect-errors decoder.
  static member fromMemoryCol:
    buffer: ReadOnlyMemory<byte> * decoder: CollectErrorsDecoder<'TResult> -> Result<'TResult, DecodeError list>

  /// Deserializes one MessagePackValue from the byte sequence, then runs the decoder.
  static member fromSequence:
    buffer: Buffers.ReadOnlySequence<byte> * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>

  /// Deserializes one MessagePackValue from the byte sequence, then runs the collect-errors decoder.
  static member fromSequenceCol:
    buffer: Buffers.ReadOnlySequence<byte> * decoder: CollectErrorsDecoder<'TResult> ->
      Result<'TResult, DecodeError list>

  /// Reads one MessagePackValue from the stream, then runs the decoder.
  /// The serializer buffers the stream content before reading.
  static member fromStream: stream: IO.Stream * decoder: Decoder<'TResult> -> Result<'TResult, DecodeError>

  /// Reads one MessagePackValue from the stream, then runs the collect-errors decoder.
  static member fromStreamCol:
    stream: IO.Stream * decoder: CollectErrorsDecoder<'TResult> -> Result<'TResult, DecodeError list>

  /// Deserializes one MessagePackValue from the bytes, then runs the
  /// collect-errors decoder on it. Serializer failures become a
  /// single-element DecodeError list whose value is Nil.
  static member fromBytesCol:
    bytes: byte array * decoder: CollectErrorsDecoder<'TResult> -> Result<'TResult, DecodeError list>

  /// Deserializes the bytes directly into 'TResult with the reflection
  /// shape provider. Serializer failures become DecodeError values whose
  /// value is Nil.
  static member auto: bytes: byte array -> Result<'TResult, DecodeError>

  /// Deserializes the bytes directly into 'TResult with the given
  /// serializer and the reflection shape provider, so codecs registered
  /// with Codec drive automatic decoding. Serializer failures become
  /// DecodeError values whose value is Nil.
  static member auto: serializer: MessagePackSerializer * bytes: byte array -> Result<'TResult, DecodeError>

  /// Deserializes one value directly from the stream into 'TResult with
  /// the reflection shape provider.
  static member auto: stream: IO.Stream -> Result<'TResult, DecodeError>

  /// Deserializes one value directly from the stream into 'TResult with
  /// the given serializer and the reflection shape provider.
  static member auto: serializer: MessagePackSerializer * stream: IO.Stream -> Result<'TResult, DecodeError>

  /// Deserializes one value directly from the memory into 'TResult with
  /// the given serializer and the reflection shape provider.
  static member autoFromMemory:
    serializer: MessagePackSerializer * buffer: ReadOnlyMemory<byte> -> Result<'TResult, DecodeError>

  /// Deserializes the bytes directly into 'TResult with the given shape.
  /// Serializer failures become DecodeError values whose value is Nil.
  static member autoWithShape: shape: ITypeShape<'TResult> * bytes: byte array -> Result<'TResult, DecodeError>

  /// Deserializes the bytes directly into 'TResult with the given
  /// serializer and shape. Serializer failures become DecodeError values
  /// whose value is Nil.
  static member autoWithShape:
    serializer: MessagePackSerializer * shape: ITypeShape<'TResult> * bytes: byte array -> Result<'TResult, DecodeError>
