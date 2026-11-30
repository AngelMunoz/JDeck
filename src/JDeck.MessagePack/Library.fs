namespace JDeck.MessagePack

open System
open System.Buffers
open System.Buffers.Binary
open System.Collections.Generic
open Nerdbank.MessagePack

type DecodeError = {
  value: MessagePackValue
  kind: MessagePackValueKind
  targetType: Type
  message: string
  exn: exn option
  index: int option
  property: string option
}

module DecodeError =
  let inline ofError<'TResult>
    (value: MessagePackValue, message: string)
    : DecodeError =
    {
      value = value
      kind = value.Kind
      targetType = typeof<'TResult>
      message = message
      exn = None
      index = None
      property = None
    }

  let inline ofIndexed<'TResult>
    (value: MessagePackValue, index: int, message: string)
    : DecodeError =
    {
      value = value
      kind = value.Kind
      targetType = typeof<'TResult>
      message = message
      exn = None
      index = Some index
      property = None
    }

  let withIndex i (error: DecodeError) = { error with index = Some i }

  let withProperty name (error: DecodeError) = {
    error with
        property = Some name
  }

  let withException ex (error: DecodeError) = {
    error with
        exn = Some ex
        message = ex.Message
  }

  let withMessage message (error: DecodeError) = {
    error with
        message = message
  }

type Decoder<'TResult> = MessagePackValue -> Result<'TResult, DecodeError>

type IndexedDecoder<'TResult> =
  int -> MessagePackValue -> Result<'TResult, DecodeError>

type IndexedMapDecoder<'TValue> =
  string -> MessagePackValue -> Result<'TValue, DecodeError>

type CollectErrorsDecoder<'TResult> =
  MessagePackValue -> Result<'TResult, DecodeError list>

type IndexedCollectErrorsDecoder<'TResult> =
  int -> MessagePackValue -> Result<'TResult, DecodeError list>

type IndexedMapCollectErrorsDecoder<'TValue> =
  string -> MessagePackValue -> Result<'TValue, DecodeError list>

module DecodeHelpers =
  let inline shell
    (expected: string)
    (isOk: MessagePackValueKind -> bool)
    ([<InlineIfLambda>] decoder:
      MessagePackValue -> Result<'TResult, DecodeError>)
    (value: MessagePackValue)
    : Result<'TResult, DecodeError> =
    try
      match value.Kind with
      | kind when isOk kind -> decoder value
      | kind ->
        DecodeError.ofError(value, $"Expected '{expected}' but got `{kind}`")
        |> Error
    with ex ->
      DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

  let isIntegerKind kind =
    kind = MessagePackValueKind.SignedInteger
    || kind = MessagePackValueKind.UnsignedInteger

  let isFloatKind kind =
    isIntegerKind kind
    || kind = MessagePackValueKind.Single
    || kind = MessagePackValueKind.Double

  /// Direct map lookup by string key. The map keys stay MessagePackValue so
  /// callers must only pass Map values; the Kind check happens in Decode.
  let inline tryFindKey (key: string) (value: MessagePackValue) =
    let mutable found = MessagePackValue.Nil

    if value.ValueAsMap.TryGetValue(MessagePackValue(key), &found) then
      Some found
    else
      None

  let inline arrayElement
    (index: int)
    (value: MessagePackValue)
    : Result<MessagePackValue, DecodeError> =
    try
      match value.Kind with
      | MessagePackValueKind.Array ->
        let items = value.ValueAsArray

        if index >= 0 && index < items.Length then
          Ok items.Span.[index]
        else
          DecodeError.ofError(value, $"Index {index} not found")
          |> DecodeError.withIndex index
          |> Error
      | kind ->
        DecodeError.ofError(value, $"Expected 'Array' but got `{kind}`")
        |> Error
    with ex ->
      DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

  /// Collect-errors read of one named map entry.
  /// Missing keys and non-map parents become single-element error lists.
  let inline mapEntryCol
    (key: string)
    ([<InlineIfLambda>] decoder: CollectErrorsDecoder<'TResult>)
    (value: MessagePackValue)
    : Result<'TResult, DecodeError list> =
    try
      match value.Kind with
      | MessagePackValueKind.Map ->
        match tryFindKey key value with
        | Some entry -> decoder entry
        | None ->
          [
            DecodeError.ofError(value, $"Property '{key}' not found")
            |> DecodeError.withProperty key
          ]
          |> Error
      | kind ->
        [ DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`") ]
        |> Error
    with ex ->
      [ DecodeError.ofError(value, "") |> DecodeError.withException ex ]
      |> Error

  /// Collect-errors read of one array element by index.
  let inline arrayElementCol
    (index: int)
    ([<InlineIfLambda>] decoder: CollectErrorsDecoder<'TResult>)
    (value: MessagePackValue)
    : Result<'TResult, DecodeError list> =
    match arrayElement index value with
    | Ok entry -> decoder entry
    | Error err -> Error [ err ]

  /// First-error loop over map entries into a pre-sized Dictionary.
  /// Dict reuses this pass directly; Map converts the result afterwards.
  let inline collectMapEntries
    ([<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue>)
    (value: MessagePackValue)
    (source: IReadOnlyDictionary<MessagePackValue, MessagePackValue>)
    : Result<Dictionary<string, 'TValue>, DecodeError> =
    let collected = Dictionary<string, 'TValue>(source.Count)
    let mutable error = None
    use enumerator = source.GetEnumerator()

    while error.IsNone && enumerator.MoveNext() do
      let pair = enumerator.Current

      if pair.Key.Kind <> MessagePackValueKind.String then
        error <-
          Some(
            DecodeError.ofError(
              value,
              $"Expected a string map key but got `{pair.Key.Kind}`"
            )
          )
      else
        let key = pair.Key.ValueAsString

        match decoder key pair.Value with
        | Ok decoded -> collected.Add(key, decoded)
        | Error err -> error <- Some(err |> DecodeError.withProperty key)

    match error with
    | Some err -> Error err
    | None -> Ok collected

  /// Collect-errors loop over map entries into a pre-sized Dictionary.
  let inline collectMapEntriesCol
    ([<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue>)
    (value: MessagePackValue)
    (source: IReadOnlyDictionary<MessagePackValue, MessagePackValue>)
    : Result<Dictionary<string, 'TValue>, DecodeError list> =
    let collected = Dictionary<string, 'TValue>(source.Count)
    let errors = ResizeArray<DecodeError>()
    use enumerator = source.GetEnumerator()

    while enumerator.MoveNext() do
      let pair = enumerator.Current

      if pair.Key.Kind <> MessagePackValueKind.String then
        errors.Add(
          DecodeError.ofError(
            value,
            $"Expected a string map key but got `{pair.Key.Kind}`"
          )
        )
      else
        let key = pair.Key.ValueAsString

        match decoder key pair.Value with
        | Ok decoded -> collected.Add(key, decoded)
        | Error errs ->
          errors.AddRange(errs |> List.map(DecodeError.withProperty key))

    if errors.Count > 0 then
      Error(errors |> List.ofSeq)
    else
      Ok collected

/// Native wire forms shared by the manual decoders and encoders. These
/// mirror the automatic `MessagePackSerializer` converters so manual and
/// automatic payloads decode both ways.
module NativeWire =
  /// Default extension type code for Guid values. Manual interop assumes
  /// the default serializer codes: remapping `LibraryExtensionTypeCodes`
  /// on a serializer breaks manual guid and decimal interop with it.
  let GuidTypeCode = 2y

  /// Default extension type code for decimal values. See GuidTypeCode.
  let DecimalTypeCode = 4y

  /// Official msgpack timestamp extension type code for DateTime values.
  let DateTimeTypeCode = -1y

  let unixEpoch = DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)

  let bclSecondsAtUnixEpoch = 62135596800L

  /// Copies one extension payload, which can span several segments.
  /// Stream-decoded values can hold sliced sequences where
  /// ReadOnlySequence.ToArray fails, so copy into one exact array.
  let inline extensionBytes (value: MessagePackValue) : byte[] =
    let data = value.ValueAsExtension.Data
    let bytes = Array.zeroCreate<byte>(int data.Length)
    data.CopyTo(bytes.AsSpan())
    bytes

  /// 16 big-endian bytes for one Guid (automatic writer layout).
  let guidToBytes (value: Guid) : byte[] =
    let little = value.ToByteArray()
    let big = Array.zeroCreate<byte> 16
    big.[0] <- little.[3]
    big.[1] <- little.[2]
    big.[2] <- little.[1]
    big.[3] <- little.[0]
    big.[4] <- little.[5]
    big.[5] <- little.[4]
    big.[6] <- little.[7]
    big.[7] <- little.[6]
    Array.blit little 8 big 8 8
    big

  /// Parses 16 big-endian bytes into one Guid.
  let guidFromBytes (bytes: byte[]) : Guid =
    if bytes.Length <> 16 then
      invalidArg (nameof bytes) "Guid extension data must hold 16 bytes."

    let little = Array.zeroCreate<byte> 16
    little.[0] <- bytes.[3]
    little.[1] <- bytes.[2]
    little.[2] <- bytes.[1]
    little.[3] <- bytes.[0]
    little.[4] <- bytes.[5]
    little.[5] <- bytes.[4]
    little.[6] <- bytes.[7]
    little.[7] <- bytes.[6]
    Array.blit bytes 8 little 8 8
    Guid(little)

  /// 16 DECIMAL bytes for one decimal (automatic writer layout: flags,
  /// hi, lo, mid; note `Decimal.GetBits` returns lo, mid, hi, flags, so
  /// the fields map across). Little-endian, per field, like the writer.
  let decimalToBytes (value: decimal) : byte[] =
    let bits = Decimal.GetBits value
    let bytes = Array.zeroCreate<byte> 16
    let fields = [| bits.[3]; bits.[2]; bits.[0]; bits.[1] |]

    for i = 0 to 3 do
      let span = bytes.AsSpan(i * 4, 4)

      if BitConverter.IsLittleEndian then
        BinaryPrimitives.WriteInt32LittleEndian(span, fields.[i])
      else
        BinaryPrimitives.WriteInt32BigEndian(span, fields.[i])

    bytes

  /// Parses 16 DECIMAL bytes into one decimal. The `decimal` constructor
  /// validates scale and range, so invalid flag bits surface as
  /// exceptions that decoders report as DecodeError.
  let decimalFromBytes (bytes: byte[]) : decimal =
    if bytes.Length <> 16 then
      invalidArg (nameof bytes) "Decimal data must hold 16 bytes."

    let readField offset =
      let span = ReadOnlySpan<byte>(bytes, offset, 4)

      if BitConverter.IsLittleEndian then
        BinaryPrimitives.ReadInt32LittleEndian(span)
      else
        BinaryPrimitives.ReadInt32BigEndian(span)

    let flags = readField 0
    let hi = readField 4
    let lo = readField 8
    let mid = readField 12

    if (flags &&& ~~~(0x80000000 ||| 0x00FF0000)) <> 0 then
      invalidArg (nameof bytes) "Decimal flags hold unexpected bits."

    Decimal(
      lo,
      mid,
      hi,
      (flags &&& 0x80000000) <> 0,
      byte((flags >>> 16) &&& 0xFF)
    )

  /// Timestamp extension data for one DateTime, using the same 4/8/12
  /// byte choice as the automatic writer: 4 bytes when the instant fits
  /// whole seconds in 32 bits, else 8 bytes, else 12 bytes for instants
  /// outside the 1970-2514 range. Local values convert to UTC;
  /// Unspecified values raise, like the automatic writer.
  let dateTimeToBytes (value: DateTime) : byte[] =
    let utc =
      match value.Kind with
      | DateTimeKind.Local -> value.ToUniversalTime()
      | DateTimeKind.Unspecified ->
        raise(
          ArgumentException
            "DateTime.Kind must be specified before serialization, but was Unspecified."
        )
      | _ -> value

    let seconds = utc.Ticks / TimeSpan.TicksPerSecond - bclSecondsAtUnixEpoch
    let nanoseconds = (utc.Ticks % TimeSpan.TicksPerSecond) * 100L

    if (seconds >>> 34) = 0L then
      let data = uint64((nanoseconds <<< 34) ||| seconds)

      if data <= 0xFFFFFFFFUL then
        let bytes = Array.zeroCreate<byte> 4
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(), uint32 data)
        bytes
      else
        let bytes = Array.zeroCreate<byte> 8
        BinaryPrimitives.WriteUInt64BigEndian(bytes.AsSpan(), data)
        bytes
    else
      let bytes = Array.zeroCreate<byte> 12
      BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(), uint32 nanoseconds)
      BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(4), seconds)
      bytes

  /// Parses 4, 8, or 12 timestamp extension bytes into one UTC DateTime.
  /// Out-of-range instants raise, like the automatic reader.
  let dateTimeFromBytes (bytes: byte[]) : DateTime =
    let toDateTime (seconds: int64) (nanoseconds: int64) =
      unixEpoch.AddSeconds(float seconds).AddTicks(nanoseconds / 100L)

    match bytes.Length with
    | 4 ->
      let seconds =
        BinaryPrimitives.ReadUInt32BigEndian(ReadOnlySpan<byte>(bytes))

      toDateTime (int64 seconds) 0L
    | 8 ->
      let data = BinaryPrimitives.ReadUInt64BigEndian(ReadOnlySpan<byte>(bytes))
      toDateTime (int64(data &&& 0x00000003FFFFFFFFUL)) (int64(data >>> 34))
    | 12 ->
      let nanoseconds =
        BinaryPrimitives.ReadUInt32BigEndian(ReadOnlySpan<byte>(bytes))

      let seconds =
        BinaryPrimitives.ReadInt64BigEndian(ReadOnlySpan<byte>(bytes, 4, 8))

      toDateTime seconds (int64 nanoseconds)
    | length ->
      invalidArg (nameof bytes) $"Invalid timestamp extension length: {length}"

[<AutoOpen>]
module Decode =
  module Decode =
    let inline array
      ([<InlineIfLambda>] decoder: IndexedDecoder<'TResult>)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Array ->
          let items = value.ValueAsArray
          let results = Array.zeroCreate<'TResult> items.Length
          let mutable error = None
          let mutable i = 0

          while error.IsNone && i < items.Length do
            match decoder i items.Span.[i] with
            | Ok element -> results.[i] <- element
            | Error err -> error <- Some(err |> DecodeError.withIndex i)

            i <- i + 1

          match error with
          | Some err -> Error err
          | None -> Ok results
        | kind ->
          DecodeError.ofError(value, $"Expected 'Array' but got `{kind}`")
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let inline sequence
      ([<InlineIfLambda>] decoder: IndexedDecoder<'TResult>)
      (value: MessagePackValue)
      =
      array decoder value |> Result.map(fun items -> items :> seq<'TResult>)

    let inline sequenceCol
      ([<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult>)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Array ->
          let items = value.ValueAsArray
          let results = ResizeArray<'TResult>(items.Length)
          let errors = ResizeArray<DecodeError>()

          for i = 0 to items.Length - 1 do
            match decoder i items.Span.[i] with
            | Ok element -> results.Add element
            | Error errs ->
              errors.AddRange(errs |> List.map(DecodeError.withIndex i))

          if errors.Count > 0 then
            Error(errors |> List.ofSeq)
          else
            Ok(results :> seq<'TResult>)
        | kind ->
          [ DecodeError.ofError(value, $"Expected 'Array' but got `{kind}`") ]
          |> Error
      with ex ->
        [ DecodeError.ofError(value, "") |> DecodeError.withException ex ]
        |> Error

    let inline list
      ([<InlineIfLambda>] decoder: IndexedDecoder<'TResult>)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Array ->
          let items = value.ValueAsArray
          let results = ResizeArray<'TResult>(items.Length)
          let mutable error = None
          let mutable i = 0

          while error.IsNone && i < items.Length do
            match decoder i items.Span.[i] with
            | Ok element -> results.Add element
            | Error err -> error <- Some(err |> DecodeError.withIndex i)

            i <- i + 1

          match error with
          | Some err -> Error err
          | None -> Ok(results |> List.ofSeq)
        | kind ->
          DecodeError.ofError(value, $"Expected 'Array' but got `{kind}`")
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let inline map
      ([<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue>)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Map ->
          DecodeHelpers.collectMapEntries decoder value value.ValueAsMap
          |> Result.map(fun collected ->
            collected
            |> Seq.map(fun (KeyValue(key, entry)) -> key, entry)
            |> Map.ofSeq
          )
        | kind ->
          DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let inline mapCol
      ([<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue>)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Map ->
          DecodeHelpers.collectMapEntriesCol decoder value value.ValueAsMap
          |> Result.map(fun collected ->
            collected
            |> Seq.map(fun (KeyValue(key, entry)) -> key, entry)
            |> Map.ofSeq
          )
        | kind ->
          [ DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`") ]
          |> Error
      with ex ->
        [ DecodeError.ofError(value, "") |> DecodeError.withException ex ]
        |> Error

    let inline dict
      ([<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue>)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Map ->
          DecodeHelpers.collectMapEntries decoder value value.ValueAsMap
        | kind ->
          DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let inline dictCol
      ([<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue>)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Map ->
          DecodeHelpers.collectMapEntriesCol decoder value value.ValueAsMap
        | kind ->
          [ DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`") ]
          |> Error
      with ex ->
        [ DecodeError.ofError(value, "") |> DecodeError.withException ex ]
        |> Error

    let oneOf (decoders: Decoder<_> seq) value =
      let mutable resolvedValue = None
      let mutable error = None
      use enumerator = decoders.GetEnumerator()

      while resolvedValue.IsNone && enumerator.MoveNext() do
        match enumerator.Current value with
        | Ok decoded -> resolvedValue <- Some decoded
        | Error err -> error <- Some err

      match resolvedValue, error with
      | Some decoded, _ -> Ok decoded
      | _, Some err -> Error err
      | None, None -> failwith "No decoders were provided to oneOf."

    let collectOneOf (decoders: Decoder<'TResult> seq) value =
      let mutable resolvedValue = None
      let errors = ResizeArray<DecodeError>()
      use enumerator = decoders.GetEnumerator()

      while resolvedValue.IsNone && enumerator.MoveNext() do
        match enumerator.Current value with
        | Ok decoded -> resolvedValue <- Some decoded
        | Error err -> errors.Add err

      match resolvedValue with
      | Some decoded -> Ok decoded
      | None -> Error(errors |> List.ofSeq)

    let inline decodeAt
      ([<InlineIfLambda>] decoder: Decoder<_>)
      index
      (value: MessagePackValue)
      =
      DecodeHelpers.arrayElement index value |> Result.bind decoder

    let inline tryDecodeAt
      ([<InlineIfLambda>] decoder: Decoder<_>)
      index
      (value: MessagePackValue)
      =
      match value.Kind with
      | MessagePackValueKind.Array ->
        let items = value.ValueAsArray

        if index >= 0 && index < items.Length then
          decoder items.Span.[index] |> Result.map Some
        else
          Ok None
      | MessagePackValueKind.Nil -> Ok None
      | kind ->
        DecodeError.ofError(value, $"Expected 'Array' but got `{kind}`")
        |> Error

    let inline decodeAtKey
      ([<InlineIfLambda>] decoder: Decoder<_>)
      (key: string)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Map ->
          match DecodeHelpers.tryFindKey key value with
          | Some entry -> decoder entry
          | None ->
            DecodeError.ofError(value, $"Property '{key}' not found")
            |> DecodeError.withProperty key
            |> Error
        | kind ->
          DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let inline tryDecodeAtKey
      ([<InlineIfLambda>] decoder: Decoder<_>)
      (key: string)
      (value: MessagePackValue)
      =
      try
        match value.Kind with
        | MessagePackValueKind.Map ->
          match DecodeHelpers.tryFindKey key value with
          | Some entry -> decoder entry |> Result.map Some
          | None -> Ok None
        | MessagePackValueKind.Nil -> Ok None
        | kind ->
          DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

  module Required =
    open DecodeHelpers

    let string: Decoder<string> =
      shell
        "String"
        ((=) MessagePackValueKind.String)
        (fun value -> Ok value.ValueAsString)

    let boolean: Decoder<bool> =
      fun (value: MessagePackValue) ->
        try
          match value.Kind with
          | MessagePackValueKind.Boolean -> Ok value.ValueAsBoolean
          | kind ->
            DecodeError.ofError(value, $"Expected 'Boolean' but got `{kind}`")
            |> Error
        with ex ->
          DecodeError.ofError(value, "")
          |> DecodeError.withException ex
          |> Error

    // Char values use the unsigned 16-bit integer form so every char value,
    // including surrogate halves, survives the round trip exactly.
    let char: Decoder<char> =
      shell
        "Integer"
        isIntegerKind
        (fun value -> Ok(value.ValueAsUInt16 |> int |> char))

    // Guid values use extension type 2 with 16 big-endian bytes, the
    // automatic writer layout. The String form still parses, so text
    // payloads from other encoders still decode.
    let guid: Decoder<Guid> =
      fun (value: MessagePackValue) ->
        try
          match value.Kind with
          | MessagePackValueKind.Extension ->
            let ext = value.ValueAsExtension

            if ext.TypeCode = NativeWire.GuidTypeCode then
              Ok(NativeWire.guidFromBytes(NativeWire.extensionBytes value))
            else
              DecodeError.ofError(
                value,
                $"Expected a Guid extension (type code {NativeWire.GuidTypeCode}) but got type code {ext.TypeCode}"
              )
              |> Error
          | MessagePackValueKind.String ->
            match Guid.TryParse value.ValueAsString with
            | true, parsed -> Ok parsed
            | false, _ ->
              DecodeError.ofError(
                value,
                "Unable to decode a Guid from the current value"
              )
              |> Error
          | kind ->
            DecodeError.ofError(
              value,
              $"Expected 'Extension' or 'String' but got `{kind}`"
            )
            |> Error
        with ex ->
          DecodeError.ofError(value, "")
          |> DecodeError.withException ex
          |> Error

    let binary: Decoder<byte array> =
      shell
        "Binary"
        ((=) MessagePackValueKind.Binary)
        (fun value -> Ok(value.ValueAsBinary.ToArray()))

    let unit: Decoder<unit> =
      shell "Nil" ((=) MessagePackValueKind.Nil) (fun _ -> Ok())

    let byte: Decoder<byte> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsByte)

    let int: Decoder<int> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt32)

    let int64: Decoder<int64> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt64)

    let float: Decoder<float> =
      shell "Float" isFloatKind (fun value -> Ok value.ValueAsDouble)

    let single: Decoder<single> =
      shell "Float" isFloatKind (fun value -> Ok value.ValueAsSingle)

    let int16: Decoder<int16> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt16)

    let uint16: Decoder<uint16> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt16)

    let uint32: Decoder<uint32> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt32)

    let uint64: Decoder<uint64> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt64)

    let sbyte: Decoder<sbyte> =
      shell "Integer" isIntegerKind (fun value -> Ok value.ValueAsSByte)

    // Decimal values use extension type 4 with 16 little-endian DECIMAL
    // bytes, the automatic writer layout. A 16-byte Binary value holds
    // the same layout, and the invariant-culture String form still parses.
    let decimal: Decoder<decimal> =
      fun (value: MessagePackValue) ->
        try
          match value.Kind with
          | MessagePackValueKind.Extension ->
            let ext = value.ValueAsExtension

            if ext.TypeCode = NativeWire.DecimalTypeCode then
              Ok(NativeWire.decimalFromBytes(NativeWire.extensionBytes value))
            else
              DecodeError.ofError(
                value,
                $"Expected a decimal extension (type code {NativeWire.DecimalTypeCode}) but got type code {ext.TypeCode}"
              )
              |> Error
          | MessagePackValueKind.Binary ->
            Ok(NativeWire.decimalFromBytes(value.ValueAsBinary.ToArray()))
          | MessagePackValueKind.String ->
            match
              Decimal.TryParse(
                value.ValueAsString,
                Globalization.NumberStyles.Number,
                Globalization.CultureInfo.InvariantCulture
              )
            with
            | true, parsed -> Ok parsed
            | false, _ ->
              DecodeError.ofError(
                value,
                "Unable to decode a decimal from the current value"
              )
              |> Error
          | kind ->
            DecodeError.ofError(
              value,
              $"Expected 'Extension', 'Binary' or 'String' but got `{kind}`"
            )
            |> Error
        with ex ->
          DecodeError.ofError(value, "")
          |> DecodeError.withException ex
          |> Error

    // DateTime values use the timestamp extension (type code -1) in its
    // 4, 8, or 12 byte form, the automatic writer layout. The DateTime
    // kind reads too, as does the String form, so in-memory values and
    // ISO-8601 payloads from other encoders still decode.
    let dateTime: Decoder<DateTime> =
      fun (value: MessagePackValue) ->
        try
          match value.Kind with
          | MessagePackValueKind.DateTime -> Ok value.ValueAsDateTime
          | MessagePackValueKind.Extension ->
            let ext = value.ValueAsExtension

            if ext.TypeCode = NativeWire.DateTimeTypeCode then
              Ok(NativeWire.dateTimeFromBytes(NativeWire.extensionBytes value))
            else
              DecodeError.ofError(
                value,
                $"Expected a timestamp extension (type code {NativeWire.DateTimeTypeCode}) but got type code {ext.TypeCode}"
              )
              |> Error
          | MessagePackValueKind.String ->
            match
              DateTime.TryParse(
                value.ValueAsString,
                Globalization.CultureInfo.InvariantCulture,
                Globalization.DateTimeStyles.RoundtripKind
              )
            with
            | true, parsed -> Ok parsed
            | false, _ ->
              DecodeError.ofError(
                value,
                "Unable to decode a DateTime from the current value"
              )
              |> Error
          | kind ->
            DecodeError.ofError(
              value,
              $"Expected 'DateTime', 'Extension' or 'String' but got `{kind}`"
            )
            |> Error
        with ex ->
          DecodeError.ofError(value, "")
          |> DecodeError.withException ex
          |> Error

    // DateTimeOffset values use a two-item Array of the timestamp
    // extension of the UTC instant and the offset in whole minutes, the
    // automatic writer layout. The String round-trip ("o") form still
    // parses, so text payloads from other encoders still decode.
    let dateTimeOffset: Decoder<DateTimeOffset> =
      fun (value: MessagePackValue) ->
        try
          match value.Kind with
          | MessagePackValueKind.Array ->
            let items = value.ValueAsArray

            if items.Length <> 2 then
              DecodeError.ofError(
                value,
                $"Expected an Array of length 2 but got length {items.Length}"
              )
              |> Error
            else
              match dateTime items.Span.[0] with
              | Error err -> Error(DecodeError.withIndex 0 err)
              | Ok utc ->
                try
                  let minutes = items.Span.[1].ValueAsInt16

                  Ok(
                    DateTimeOffset(utc)
                      .ToOffset(TimeSpan.FromMinutes(double minutes))
                  )
                with ex ->
                  DecodeError.ofError(value, "")
                  |> DecodeError.withException ex
                  |> DecodeError.withIndex 1
                  |> Error
          | MessagePackValueKind.String ->
            match
              DateTimeOffset.TryParse(
                value.ValueAsString,
                Globalization.CultureInfo.InvariantCulture,
                Globalization.DateTimeStyles.RoundtripKind
              )
            with
            | true, parsed -> Ok parsed
            | false, _ ->
              DecodeError.ofError(
                value,
                "Unable to decode a DateTimeOffset from the current value"
              )
              |> Error
          | kind ->
            DecodeError.ofError(
              value,
              $"Expected 'Array' or 'String' but got `{kind}`"
            )
            |> Error
        with ex ->
          DecodeError.ofError(value, "")
          |> DecodeError.withException ex
          |> Error

    // TimeSpan values use the integer ticks form. The String form parses
    // too, so payloads produced by text-oriented encoders still decode.
    let timeSpan: Decoder<TimeSpan> =
      fun (value: MessagePackValue) ->
        try
          match value.Kind with
          | kind when isIntegerKind kind ->
            Ok(TimeSpan.FromTicks value.ValueAsInt64)
          | MessagePackValueKind.String ->
            match TimeSpan.TryParse(value.ValueAsString) with
            | true, parsed -> Ok parsed
            | false, _ ->
              DecodeError.ofError(
                value,
                "Unable to decode a TimeSpan from the current value"
              )
              |> Error
          | kind ->
            DecodeError.ofError(
              value,
              $"Expected 'Integer' or 'String' but got `{kind}`"
            )
            |> Error
        with ex ->
          DecodeError.ofError(value, "")
          |> DecodeError.withException ex
          |> Error

    let map<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<Map<string, 'TValue>> =
      Decode.map(fun _ entry -> decoder entry)

    let dict<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<Dictionary<string, 'TValue>> =
      Decode.dict(fun _ entry -> decoder entry)

    [<Class>]
    type Map =
      static member get
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult> =
        Decode.decodeAtKey decoder key

      static member get
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult, DecodeError list> =
        DecodeHelpers.mapEntryCol key decoder

      static member seq
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult seq> =
        fun value ->
          Decode.decodeAtKey
            (Decode.sequence(fun _ entry -> decoder entry))
            key
            value

      static member seq
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult seq, DecodeError list> =
        fun value ->
          DecodeHelpers.mapEntryCol
            key
            (Decode.sequenceCol(fun _ entry -> decoder entry))
            value

      static member list
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult list> =
        fun value ->
          Decode.decodeAtKey
            (Decode.list(fun _ entry -> decoder entry))
            key
            value

      static member list
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult list, DecodeError list> =
        fun value ->
          DecodeHelpers.mapEntryCol
            key
            (fun entry ->
              Decode.sequenceCol (fun _ item -> decoder item) entry
              |> Result.map List.ofSeq
            )
            value

      static member array
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult array> =
        fun value ->
          Decode.decodeAtKey
            (Decode.array(fun _ entry -> decoder entry))
            key
            value

      static member array
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult array, DecodeError list> =
        fun value ->
          DecodeHelpers.mapEntryCol
            key
            (fun entry ->
              Decode.sequenceCol (fun _ item -> decoder item) entry
              |> Result.map Array.ofSeq
            )
            value

      static member map
        (key: string, decoder: Decoder<'TValue>)
        : Decoder<Map<string, 'TValue>> =
        fun value ->
          Decode.decodeAtKey
            (Decode.map(fun _ entry -> decoder entry))
            key
            value

      static member map
        (key: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        : MessagePackValue -> Result<Map<string, 'TValue>, DecodeError list> =
        fun value -> DecodeHelpers.mapEntryCol key (Decode.mapCol decoder) value

      static member dict
        (key: string, decoder: Decoder<'TValue>)
        : Decoder<Dictionary<string, 'TValue>> =
        fun value ->
          Decode.decodeAtKey
            (Decode.dict(fun _ entry -> decoder entry))
            key
            value

      static member dict
        (key: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        : MessagePackValue
            -> Result<Dictionary<string, 'TValue>, DecodeError list>
        =
        fun value ->
          DecodeHelpers.mapEntryCol key (Decode.dictCol decoder) value

    [<Class>]
    type Array =
      static member at
        (index: int, decoder: Decoder<'TResult>)
        : Decoder<'TResult> =
        Decode.decodeAt decoder index

      static member tryAt
        (index: int, decoder: Decoder<'TResult>)
        : Decoder<'TResult option> =
        Decode.tryDecodeAt decoder index

      static member at
        (index: int, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult, DecodeError list> =
        DecodeHelpers.arrayElementCol index decoder

  module Optional =
    open DecodeHelpers

    let inline private optional
      (expected: string)
      (isOk: MessagePackValueKind -> bool)
      ([<InlineIfLambda>] decoder:
        MessagePackValue -> Result<'TResult, DecodeError>)
      (value: MessagePackValue)
      : Result<'TResult option, DecodeError> =
      try
        match value.Kind with
        | kind when isOk kind -> decoder value |> Result.map Some
        | MessagePackValueKind.Nil -> Ok None
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected '{expected}' or 'Nil' but got `{kind}`"
          )
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let string: Decoder<string option> =
      optional
        "String"
        ((=) MessagePackValueKind.String)
        (fun value -> Ok value.ValueAsString)

    let boolean (value: MessagePackValue) =
      try
        match value.Kind with
        | MessagePackValueKind.Boolean -> Ok(Some value.ValueAsBoolean)
        | MessagePackValueKind.Nil -> Ok None
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected 'Boolean' or 'Nil' but got `{kind}`"
          )
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let char: Decoder<char option> =
      optional
        "Integer"
        isIntegerKind
        (fun value -> Ok(value.ValueAsUInt16 |> int |> char))

    let guid: Decoder<Guid option> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok None
        | _ -> Required.guid value |> Result.map Some

    let binary: Decoder<byte array option> =
      optional
        "Binary"
        ((=) MessagePackValueKind.Binary)
        (fun value -> Ok(value.ValueAsBinary.ToArray()))

    let unit: Decoder<unit option> =
      fun value -> Required.unit value |> Result.map Some

    let byte: Decoder<byte option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsByte)

    let int: Decoder<int option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt32)

    let int64: Decoder<int64 option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt64)

    let float: Decoder<float option> =
      optional "Float" isFloatKind (fun value -> Ok value.ValueAsDouble)

    let single: Decoder<single option> =
      optional "Float" isFloatKind (fun value -> Ok value.ValueAsSingle)

    let int16: Decoder<int16 option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt16)

    let uint16: Decoder<uint16 option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt16)

    let uint32: Decoder<uint32 option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt32)

    let uint64: Decoder<uint64 option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt64)

    let sbyte: Decoder<sbyte option> =
      optional "Integer" isIntegerKind (fun value -> Ok value.ValueAsSByte)

    let decimal: Decoder<decimal option> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok None
        | _ -> Required.decimal value |> Result.map Some

    let dateTime: Decoder<DateTime option> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok None
        | _ -> Required.dateTime value |> Result.map Some

    let dateTimeOffset: Decoder<DateTimeOffset option> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok None
        | _ -> Required.dateTimeOffset value |> Result.map Some

    let timeSpan: Decoder<TimeSpan option> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok None
        | _ -> Required.timeSpan value |> Result.map Some

    let map<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<Map<string, 'TValue> option> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Map ->
          Decode.map (fun _ entry -> decoder entry) value |> Result.map Some
        | MessagePackValueKind.Nil -> Ok None
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected 'Map' or 'Nil' but got `{kind}`"
          )
          |> Error

    let dict<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<Dictionary<string, 'TValue> option> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Map ->
          Decode.dict (fun _ entry -> decoder entry) value |> Result.map Some
        | MessagePackValueKind.Nil -> Ok None
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected 'Map' or 'Nil' but got `{kind}`"
          )
          |> Error

    [<Class>]
    type Map =
      static member get
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult option> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ -> decoder entry |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
            |> Error

      static member get
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult option, DecodeError list> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ -> decoder entry |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            [ DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`") ]
            |> Error

      static member seq
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult seq option> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ ->
                Decode.sequence (fun _ item -> decoder item) entry
                |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
            |> Error

      static member seq
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult seq option, DecodeError list> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ ->
                Decode.sequenceCol (fun _ item -> decoder item) entry
                |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            [ DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`") ]
            |> Error

      static member list
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult list option> =
        fun value ->
          match Map.seq (key, decoder) value with
          | Ok(Some items) -> Ok(Some(items |> List.ofSeq))
          | Ok None -> Ok None
          | Error err -> Error err

      static member list
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult list option, DecodeError list> =
        fun value ->
          match Map.seq (key, decoder) value with
          | Ok(Some items) -> Ok(Some(items |> List.ofSeq))
          | Ok None -> Ok None
          | Error errs -> Error errs

      static member array
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult array option> =
        fun value ->
          match Map.seq (key, decoder) value with
          | Ok(Some items) -> Ok(Some(items |> Array.ofSeq))
          | Ok None -> Ok None
          | Error err -> Error err

      static member array
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult array option, DecodeError list> =
        fun value ->
          match Map.seq (key, decoder) value with
          | Ok(Some items) -> Ok(Some(items |> Array.ofSeq))
          | Ok None -> Ok None
          | Error errs -> Error errs

      static member map
        (key: string, decoder: Decoder<'TValue>)
        : Decoder<Map<string, 'TValue> option> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ ->
                Decode.map (fun _ item -> decoder item) entry |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
            |> Error

      static member map
        (key: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        : MessagePackValue
            -> Result<Map<string, 'TValue> option, DecodeError list>
        =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ -> Decode.mapCol decoder entry |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            [ DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`") ]
            |> Error

      static member dict
        (key: string, decoder: Decoder<'TValue>)
        : Decoder<Dictionary<string, 'TValue> option> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ ->
                Decode.dict (fun _ item -> decoder item) entry
                |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`")
            |> Error

      static member dict
        (key: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        : MessagePackValue
            -> Result<Dictionary<string, 'TValue> option, DecodeError list>
        =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Map ->
            match tryFindKey key value with
            | Some entry ->
              match entry.Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ -> Decode.dictCol decoder entry |> Result.map Some
            | None -> Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            [ DecodeError.ofError(value, $"Expected 'Map' but got `{kind}`") ]
            |> Error

    [<Class>]
    type Array =
      static member at
        (index: int, decoder: Decoder<'TResult>)
        : Decoder<'TResult option> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Array ->
            let items = value.ValueAsArray

            if index >= 0 && index < items.Length then
              match items.Span.[index].Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ -> decoder items.Span.[index] |> Result.map Some
            else
              Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            DecodeError.ofError(value, $"Expected 'Array' but got `{kind}`")
            |> Error

      static member at
        (index: int, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult option, DecodeError list> =
        fun value ->
          match value.Kind with
          | MessagePackValueKind.Array ->
            let items = value.ValueAsArray

            if index >= 0 && index < items.Length then
              match items.Span.[index].Kind with
              | MessagePackValueKind.Nil -> Ok None
              | _ -> decoder items.Span.[index] |> Result.map Some
            else
              Ok None
          | MessagePackValueKind.Nil -> Ok None
          | kind ->
            [ DecodeError.ofError(value, $"Expected 'Array' but got `{kind}`") ]
            |> Error

  module VOptional =
    open DecodeHelpers

    let inline private voptional
      (expected: string)
      (isOk: MessagePackValueKind -> bool)
      ([<InlineIfLambda>] decoder:
        MessagePackValue -> Result<'TResult, DecodeError>)
      (value: MessagePackValue)
      : Result<'TResult voption, DecodeError> =
      try
        match value.Kind with
        | kind when isOk kind -> decoder value |> Result.map ValueSome
        | MessagePackValueKind.Nil -> Ok ValueNone
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected '{expected}' or 'Nil' but got `{kind}`"
          )
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let string: Decoder<string voption> =
      voptional
        "String"
        ((=) MessagePackValueKind.String)
        (fun value -> Ok value.ValueAsString)

    let boolean (value: MessagePackValue) =
      try
        match value.Kind with
        | MessagePackValueKind.Boolean -> Ok(ValueSome value.ValueAsBoolean)
        | MessagePackValueKind.Nil -> Ok ValueNone
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected 'Boolean' or 'Nil' but got `{kind}`"
          )
          |> Error
      with ex ->
        DecodeError.ofError(value, "") |> DecodeError.withException ex |> Error

    let char: Decoder<char voption> =
      voptional
        "Integer"
        isIntegerKind
        (fun value -> Ok(value.ValueAsUInt16 |> int |> char))

    let guid: Decoder<Guid voption> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok ValueNone
        | _ -> Required.guid value |> Result.map ValueSome

    let binary: Decoder<byte array voption> =
      voptional
        "Binary"
        ((=) MessagePackValueKind.Binary)
        (fun value -> Ok(value.ValueAsBinary.ToArray()))

    let unit: Decoder<unit voption> =
      fun value -> Required.unit value |> Result.map ValueSome

    let byte: Decoder<byte voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsByte)

    let int: Decoder<int voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt32)

    let int64: Decoder<int64 voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt64)

    let float: Decoder<float voption> =
      voptional "Float" isFloatKind (fun value -> Ok value.ValueAsDouble)

    let single: Decoder<single voption> =
      voptional "Float" isFloatKind (fun value -> Ok value.ValueAsSingle)

    let int16: Decoder<int16 voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsInt16)

    let uint16: Decoder<uint16 voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt16)

    let uint32: Decoder<uint32 voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt32)

    let uint64: Decoder<uint64 voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsUInt64)

    let sbyte: Decoder<sbyte voption> =
      voptional "Integer" isIntegerKind (fun value -> Ok value.ValueAsSByte)

    let decimal: Decoder<decimal voption> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok ValueNone
        | _ -> Required.decimal value |> Result.map ValueSome

    let dateTime: Decoder<DateTime voption> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok ValueNone
        | _ -> Required.dateTime value |> Result.map ValueSome

    let dateTimeOffset: Decoder<DateTimeOffset voption> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok ValueNone
        | _ -> Required.dateTimeOffset value |> Result.map ValueSome

    let timeSpan: Decoder<TimeSpan voption> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Nil -> Ok ValueNone
        | _ -> Required.timeSpan value |> Result.map ValueSome

    let map<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<Map<string, 'TValue> voption> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Map ->
          Decode.map (fun _ entry -> decoder entry) value
          |> Result.map ValueSome
        | MessagePackValueKind.Nil -> Ok ValueNone
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected 'Map' or 'Nil' but got `{kind}`"
          )
          |> Error

    let dict<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<Dictionary<string, 'TValue> voption> =
      fun value ->
        match value.Kind with
        | MessagePackValueKind.Map ->
          Decode.dict (fun _ entry -> decoder entry) value
          |> Result.map ValueSome
        | MessagePackValueKind.Nil -> Ok ValueNone
        | kind ->
          DecodeError.ofError(
            value,
            $"Expected 'Map' or 'Nil' but got `{kind}`"
          )
          |> Error

    [<Class>]
    type Map =
      static member get
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult voption> =
        fun value ->
          match Optional.Map.get (key, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error err -> Error err

      static member get
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult voption, DecodeError list> =
        fun value ->
          match Optional.Map.get (key, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error errs -> Error errs

      static member seq
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult seq voption> =
        fun value ->
          match Optional.Map.seq (key, decoder) value with
          | Ok(Some items) -> Ok(ValueSome items)
          | Ok None -> Ok ValueNone
          | Error err -> Error err

      static member seq
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult seq voption, DecodeError list> =
        fun value ->
          match Optional.Map.seq (key, decoder) value with
          | Ok(Some items) -> Ok(ValueSome items)
          | Ok None -> Ok ValueNone
          | Error errs -> Error errs

      static member list
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult list voption> =
        fun value ->
          match Optional.Map.list (key, decoder) value with
          | Ok(Some items) -> Ok(ValueSome items)
          | Ok None -> Ok ValueNone
          | Error err -> Error err

      static member list
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult list voption, DecodeError list> =
        fun value ->
          match Optional.Map.list (key, decoder) value with
          | Ok(Some items) -> Ok(ValueSome items)
          | Ok None -> Ok ValueNone
          | Error errs -> Error errs

      static member array
        (key: string, decoder: Decoder<'TResult>)
        : Decoder<'TResult array voption> =
        fun value ->
          match Optional.Map.array (key, decoder) value with
          | Ok(Some items) -> Ok(ValueSome items)
          | Ok None -> Ok ValueNone
          | Error err -> Error err

      static member array
        (key: string, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult array voption, DecodeError list> =
        fun value ->
          match Optional.Map.array (key, decoder) value with
          | Ok(Some items) -> Ok(ValueSome items)
          | Ok None -> Ok ValueNone
          | Error errs -> Error errs

      static member map
        (key: string, decoder: Decoder<'TValue>)
        : Decoder<Map<string, 'TValue> voption> =
        fun value ->
          match Optional.Map.map (key, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error err -> Error err

      static member map
        (key: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        : MessagePackValue
            -> Result<Map<string, 'TValue> voption, DecodeError list>
        =
        fun value ->
          match Optional.Map.map (key, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error errs -> Error errs

      static member dict
        (key: string, decoder: Decoder<'TValue>)
        : Decoder<Dictionary<string, 'TValue> voption> =
        fun value ->
          match Optional.Map.dict (key, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error err -> Error err

      static member dict
        (key: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        : MessagePackValue
            -> Result<Dictionary<string, 'TValue> voption, DecodeError list>
        =
        fun value ->
          match Optional.Map.dict (key, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error errs -> Error errs

    [<Class>]
    type Array =
      static member at
        (index: int, decoder: Decoder<'TResult>)
        : Decoder<'TResult voption> =
        fun value ->
          match Optional.Array.at (index, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error err -> Error err

      static member at
        (index: int, decoder: CollectErrorsDecoder<'TResult>)
        : MessagePackValue -> Result<'TResult voption, DecodeError list> =
        fun value ->
          match Optional.Array.at (index, decoder) value with
          | Ok(Some decoded) -> Ok(ValueSome decoded)
          | Ok None -> Ok ValueNone
          | Error errs -> Error errs

[<AutoOpen>]
module Builders =
  [<Class>]
  type DecodeBuilder() =

    member inline _.Bind
      (
        value: Result<'TValue, DecodeError>,
        [<InlineIfLambda>] f: 'TValue -> Result<'TResult, DecodeError>
      ) =
      match value with
      | Ok value -> f value
      | Error error -> Error error

    member inline _.Source(result: Result<'TValue, DecodeError>) = result

    member inline _.Return(value: 'TValue) : Result<'TValue, DecodeError> =
      Ok value

    member inline _.ReturnFrom(value: Result<'TValue, DecodeError>) = value

    member inline _.BindReturn
      (
        value: Result<'TValue, DecodeError>,
        [<InlineIfLambda>] f: 'TValue -> 'TResult
      ) =
      Result.map f value

    member inline _.Zero() : Result<unit, DecodeError> = Ok()

    member inline _.Delay
      ([<InlineIfLambda>] generator)
      : unit -> Result<'TValue, DecodeError> =
      generator

    member inline _.Run
      ([<InlineIfLambda>] generator: unit -> Result<'TValue, DecodeError>)
      =
      generator()

    member inline this.Combine
      (value, [<InlineIfLambda>] f: 'TValue -> Result<'TResult, DecodeError>)
      =
      this.Bind(value, f)

    member inline this.TryFinally
      (
        [<InlineIfLambda>] generator: unit -> Result<'TValue, DecodeError>,
        [<InlineIfLambda>] compensation: unit -> unit
      ) =
      try
        this.Run generator
      finally
        compensation()

    member inline this.Using
      (
        resource: 'disposable :> IDisposable,
        [<InlineIfLambda>] binder: 'disposable -> Result<'TResult, DecodeError>
      ) =
      this.TryFinally(
        (fun () -> binder resource),
        (fun () ->
          if not(obj.ReferenceEquals(resource, null)) then
            resource.Dispose()
        )
      )

    member inline _.MergeSources(r1, r2) =
      match r1, r2 with
      | Ok v1, Ok v2 -> Ok(v1, v2)
      | Error e1, _ -> Error e1
      | _, Error e2 -> Error e2

    member inline _.MergeSources3(r1, r2, r3) =
      match r1, r2, r3 with
      | Ok v1, Ok v2, Ok v3 -> Ok(v1, v2, v3)
      | Error e1, _, _ -> Error e1
      | _, Error e2, _ -> Error e2
      | _, _, Error e3 -> Error e3

    member inline _.MergeSources4(r1, r2, r3, r4) =
      match r1, r2, r3, r4 with
      | Ok v1, Ok v2, Ok v3, Ok v4 -> Ok(v1, v2, v3, v4)
      | Error e1, _, _, _ -> Error e1
      | _, Error e2, _, _ -> Error e2
      | _, _, Error e3, _ -> Error e3
      | _, _, _, Error e4 -> Error e4

    member inline _.MergeSources5(r1, r2, r3, r4, r5) =
      match r1, r2, r3, r4, r5 with
      | Ok v1, Ok v2, Ok v3, Ok v4, Ok v5 -> Ok(v1, v2, v3, v4, v5)
      | Error e1, _, _, _, _ -> Error e1
      | _, Error e2, _, _, _ -> Error e2
      | _, _, Error e3, _, _ -> Error e3
      | _, _, _, Error e4, _ -> Error e4
      | _, _, _, _, Error e5 -> Error e5

  let decode = DecodeBuilder()
