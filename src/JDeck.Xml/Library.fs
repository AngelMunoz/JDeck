namespace JDeck.Xml

open System
open System.Globalization
open System.IO
open CloudNimble.Text.Xml
open CloudNimble.Text.Xml.Nodes
open CloudNimble.Text.Xml.Serialization

type DecodeError = {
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
  let inline private rawOf (el: XmlElement) =
    try
      el.GetInnerText()
    with _ ->
      ""

  let inline ofError<'TResult> (el: XmlElement, message: string) = {
    value = el
    kind = el.ValueKind
    rawValue = rawOf el
    targetType = typeof<'TResult>
    message = message
    exn = None
    index = None
    property = None
    attribute = None
  }

  let withIndex i (error: DecodeError) = { error with index = Some i }

  let withProperty name (error: DecodeError) = {
    error with
        property = Some name
  }

  let withAttribute name (error: DecodeError) = {
    error with
        attribute = Some name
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

type Decoder<'TResult> = XmlElement -> Result<'TResult, DecodeError>

type IndexedDecoder<'TResult> =
  int -> XmlElement -> Result<'TResult, DecodeError>

type IndexedMapDecoder<'TValue> =
  string -> XmlElement -> Result<'TValue, DecodeError>

type CollectErrorsDecoder<'TResult> =
  XmlElement -> Result<'TResult, DecodeError list>

type IndexedCollectErrorsDecoder<'TResult> =
  int -> XmlElement -> Result<'TResult, DecodeError list>

type IndexedMapCollectErrorsDecoder<'TValue> =
  string -> XmlElement -> Result<'TValue, DecodeError list>

module private Impl =
  let inline hasChildren (el: XmlElement) =
    let mutable enumerator = el.EnumerateChildren()
    enumerator.MoveNext()

  let inline innerText (el: XmlElement) =
    try
      el.GetInnerText()
    with _ ->
      ""

  let inline textOf (el: XmlElement) =
    try
      match el.GetString() with
      | null -> ""
      | value -> value
    with _ ->
      ""

  let inline childCount (el: XmlElement) =
    let mutable count = 0

    for _child in el.EnumerateChildren() do
      count <- count + 1

    count

  let inline nilError<'TResult> (el: XmlElement) =
    DecodeError.ofError<'TResult>(el, "Expecting a value but got xsi:nil.")

  /// Finds one direct child by local name and namespace URI.
  /// An empty namespace URI matches an element in no namespace.
  let inline tryGetChildNS
    (namespaceUri: string)
    (name: string)
    (el: XmlElement)
    =
    let mutable child = XmlElement()

    if el.TryGetChild(name, namespaceUri, &child) then
      Some child
    else
      None

  /// Finds one attribute by local name and namespace URI.
  /// An unprefixed attribute is in no namespace, so callers pass an
  /// empty namespace URI for it. A prefixed attribute carries the
  /// namespace URI its prefix binds to.
  let inline tryGetAttributeNS
    (namespaceUri: string)
    (name: string)
    (el: XmlElement)
    =
    let mutable found = None
    let mutable enumerator = el.EnumerateAttributes()

    while found.IsNone && enumerator.MoveNext() do
      let attribute = enumerator.Current

      if
        attribute.LocalName = name && attribute.NamespaceUri = namespaceUri
      then
        found <- Some attribute

    found

[<AutoOpen>]
module Decode =

  module Decode =
    let inline sequence
      ([<InlineIfLambda>] decoder: IndexedDecoder<'TResult>)
      (el: XmlElement)
      =
      let values: 'TResult array = Array.zeroCreate(Impl.childCount el)

      let mutable index = 0
      let mutable firstError = None

      for child in el.EnumerateChildren() do
        if firstError.IsNone then
          match decoder index child with
          | Ok value -> values[index] <- value
          | Error error -> firstError <- Some(DecodeError.withIndex index error)

        index <- index + 1

      match firstError with
      | Some error -> Error error
      | None -> Ok(values :> seq<'TResult>)

    let inline sequenceCol
      ([<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult>)
      (el: XmlElement)
      =
      let values = ResizeArray<'TResult>()
      let errors = ResizeArray<DecodeError>()
      let mutable index = 0

      for child in el.EnumerateChildren() do
        match decoder index child with
        | Ok value -> values.Add value
        | Error error ->
          for err in error do
            errors.Add(DecodeError.withIndex index err)

        index <- index + 1

      if errors.Count > 0 then
        Error(errors |> List.ofSeq)
      else
        Ok(values :> seq<'TResult>)

    let inline list
      ([<InlineIfLambda>] decoder: IndexedDecoder<'TResult>)
      (el: XmlElement)
      =
      match sequence decoder el with
      | Ok values -> Ok(List.ofSeq values)
      | Error error -> Error error

    let inline listCol
      ([<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult>)
      (el: XmlElement)
      =
      match sequenceCol decoder el with
      | Ok values -> Ok(List.ofSeq values)
      | Error errors -> Error errors

    let inline array
      ([<InlineIfLambda>] decoder: IndexedDecoder<'TResult>)
      (el: XmlElement)
      =
      let count = Impl.childCount el
      let values: 'TResult array = Array.zeroCreate count
      let mutable index = 0
      let mutable firstError = None

      for child in el.EnumerateChildren() do
        if firstError.IsNone then
          match decoder index child with
          | Ok value -> values[index] <- value
          | Error error -> firstError <- Some(DecodeError.withIndex index error)

        index <- index + 1

      match firstError with
      | Some error -> Error error
      | None -> Ok values

    let inline arrayCol
      ([<InlineIfLambda>] decoder: IndexedCollectErrorsDecoder<'TResult>)
      (el: XmlElement)
      =
      let values = ResizeArray<'TResult>()
      let errors = ResizeArray<DecodeError>()
      let mutable index = 0

      for child in el.EnumerateChildren() do
        match decoder index child with
        | Ok value -> values.Add value
        | Error error ->
          for err in error do
            errors.Add(DecodeError.withIndex index err)

        index <- index + 1

      if errors.Count > 0 then
        Error(errors |> List.ofSeq)
      else
        Ok(values.ToArray())

    let inline private requireEntries (el: XmlElement) =
      if Impl.hasChildren el then
        Ok()
      elif String.IsNullOrWhiteSpace(Impl.innerText el) then
        Ok()
      else
        DecodeError.ofError(
          el,
          "Expecting child elements but the element holds text."
        )
        |> Error

    let inline map
      ([<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue>)
      (el: XmlElement)
      =
      match requireEntries el with
      | Error error -> Error error
      | Ok() ->
        let collected = ResizeArray<string * 'TValue>()
        let mutable firstError = None

        for child in el.EnumerateChildren() do
          if firstError.IsNone then
            let key = child.LocalName

            match decoder key child with
            | Ok value -> collected.Add(key, value)
            | Error error ->
              firstError <- Some(DecodeError.withProperty key error)

        match firstError with
        | Some error -> Error error
        | None ->
          try
            Ok(Map.ofSeq collected)
          with ex ->
            DecodeError.ofError(el, "") |> DecodeError.withException ex |> Error

    let inline mapCol
      ([<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue>)
      (el: XmlElement)
      =
      match requireEntries el with
      | Error error -> Error [ error ]
      | Ok() ->
        let collected = ResizeArray<string * 'TValue>()
        let errors = ResizeArray<DecodeError>()

        for child in el.EnumerateChildren() do
          let key = child.LocalName

          match decoder key child with
          | Ok value -> collected.Add(key, value)
          | Error error ->
            for err in error do
              errors.Add(DecodeError.withProperty key err)

        if errors.Count > 0 then
          Error(errors |> List.ofSeq)
        else
          Ok(Map.ofSeq collected)

    let inline dict
      ([<InlineIfLambda>] decoder: IndexedMapDecoder<'TValue>)
      (el: XmlElement)
      =
      match requireEntries el with
      | Error error -> Error error
      | Ok() ->
        let collected = ResizeArray<string * 'TValue>()
        let mutable firstError = None

        for child in el.EnumerateChildren() do
          if firstError.IsNone then
            let key = child.LocalName

            match decoder key child with
            | Ok value -> collected.Add(key, value)
            | Error error ->
              firstError <- Some(DecodeError.withProperty key error)

        match firstError with
        | Some error -> Error error
        | None ->
          try
            let result =
              System.Collections.Generic.Dictionary<string, 'TValue>()

            for key, value in collected do
              result.Add(key, value)

            Ok result
          with ex ->
            DecodeError.ofError(el, "") |> DecodeError.withException ex |> Error

    let inline dictCol
      ([<InlineIfLambda>] decoder: IndexedMapCollectErrorsDecoder<'TValue>)
      (el: XmlElement)
      =
      match requireEntries el with
      | Error error -> Error [ error ]
      | Ok() ->
        let collected = ResizeArray<string * 'TValue>()
        let errors = ResizeArray<DecodeError>()

        for child in el.EnumerateChildren() do
          let key = child.LocalName

          match decoder key child with
          | Ok value -> collected.Add(key, value)
          | Error error ->
            for err in error do
              errors.Add(DecodeError.withProperty key err)

        if errors.Count > 0 then
          Error(errors |> List.ofSeq)
        else
          let result = System.Collections.Generic.Dictionary<string, 'TValue>()

          for key, value in collected do
            result.Add(key, value)

          Ok result

    let oneOf (decoders: Decoder<_> seq) element =
      let mutable resolvedValue = None
      let mutable error = None

      use enumerator = decoders.GetEnumerator()

      while resolvedValue.IsNone && enumerator.MoveNext() do
        match enumerator.Current element with
        | Ok value -> resolvedValue <- Some value
        | Error err -> error <- Some err

      match resolvedValue, error with
      | Some value, _ -> Ok value
      | _, Some error -> Error error
      | _, None -> failwith "todo"

    let collectOneOf (decoders: Decoder<'TResult> seq) element =
      let mutable resolvedValue = None
      let errors = ResizeArray<DecodeError>()

      use enumerator = decoders.GetEnumerator()

      while resolvedValue.IsNone && errors.Count = 0 && enumerator.MoveNext() do
        match enumerator.Current element with
        | Ok value -> resolvedValue <- Some value
        | Error err -> errors.Add err

      if errors.Count > 0 then
        Error(errors |> List.ofSeq)
      else
        Ok resolvedValue.Value

    let inline decodeAt
      ([<InlineIfLambda>] decoder: Decoder<'TResult>)
      index
      (el: XmlElement)
      =
      let mutable current = 0
      let mutable found = None

      for child in el.EnumerateChildren() do
        if current = index then
          found <- Some child

        current <- current + 1

      match found with
      | Some child ->
        match decoder child with
        | Ok value -> Ok value
        | Error error -> Error(DecodeError.withIndex index error)
      | None ->
        DecodeError.ofError<'TResult>(el, $"Index {index} not found.")
        |> DecodeError.withIndex index
        |> Error

    let inline tryDecodeAt
      ([<InlineIfLambda>] decoder: Decoder<'TResult>)
      index
      (el: XmlElement)
      =
      let mutable current = 0
      let mutable found = None

      for child in el.EnumerateChildren() do
        if current = index then
          found <- Some child

        current <- current + 1

      match found with
      | Some child ->
        match decoder child with
        | Ok value -> Ok(Some value)
        | Error error -> Error(DecodeError.withIndex index error)
      | None -> Ok None

    let inline decodeAtKey
      ([<InlineIfLambda>] decoder: Decoder<'TResult>)
      (key: string)
      (el: XmlElement)
      =
      let mutable child = XmlElement()

      if el.TryGetChild(key, &child) then
        match decoder child with
        | Ok value -> Ok value
        | Error error -> Error(DecodeError.withProperty key error)
      else
        Error(
          DecodeError.ofError<'TResult>(el, $"Missing child element '{key}'.")
          |> DecodeError.withProperty key
        )

    let inline tryDecodeAtKey
      ([<InlineIfLambda>] decoder: Decoder<'TResult>)
      (key: string)
      (el: XmlElement)
      =
      let mutable child = XmlElement()

      if el.TryGetChild(key, &child) then
        match decoder child with
        | Ok value -> Ok(Some value)
        | Error error -> Error(DecodeError.withProperty key error)
      else
        Ok None

    let inline decodeAtChild
      ([<InlineIfLambda>] decoder: Decoder<'TResult>)
      (name: string)
      (el: XmlElement)
      =
      decodeAtKey decoder name el

    /// Decodes the child element with the given local name and namespace
    /// URI. An empty namespace URI matches an element in no namespace.
    let inline decodeAtKeyInNamespace
      ([<InlineIfLambda>] decoder: Decoder<'TResult>)
      (namespaceUri: string)
      (key: string)
      (el: XmlElement)
      =
      match Impl.tryGetChildNS namespaceUri key el with
      | Some child ->
        match decoder child with
        | Ok value -> Ok value
        | Error error -> Error(DecodeError.withProperty key error)
      | None ->
        Error(
          DecodeError.ofError<'TResult>(
            el,
            $"Missing child element '{key}' in namespace '{namespaceUri}'."
          )
          |> DecodeError.withProperty key
        )

    /// Decodes the child element with the given local name and namespace
    /// URI, returning None when the child is missing.
    let inline tryDecodeAtKeyInNamespace
      ([<InlineIfLambda>] decoder: Decoder<'TResult>)
      (namespaceUri: string)
      (key: string)
      (el: XmlElement)
      =
      match Impl.tryGetChildNS namespaceUri key el with
      | Some child ->
        match decoder child with
        | Ok value -> Ok(Some value)
        | Error error -> Error(DecodeError.withProperty key error)
      | None -> Ok None

    let inline auto<'TResult> (el: XmlElement) =
      try
        XmlSerializer.Deserialize<'TResult>(el.GetRawXml()) |> Ok
      with ex ->
        DecodeError.ofError<'TResult>(el, "")
        |> DecodeError.withException ex
        |> Error

    let inline autoWithOptions<'TResult>
      (options: XmlSerializerOptions)
      (el: XmlElement)
      =
      try
        XmlSerializer.Deserialize<'TResult>(el.GetRawXml(), options) |> Ok
      with ex ->
        DecodeError.ofError<'TResult>(el, "")
        |> DecodeError.withException ex
        |> Error

  module Required =
    let inline private decFail (el: XmlElement) (message: string) =
      DecodeError.ofError(el, message) |> Error

    let inline private getter<'TResult>
      (message: string)
      ([<InlineIfLambda>] read: XmlElement -> 'TResult)
      (el: XmlElement)
      : Result<'TResult, DecodeError> =
      if el.IsNil then
        Error(Impl.nilError el)
      else
        try
          Ok(read el)
        with ex ->
          DecodeError.ofError<'TResult>(el, message)
          |> DecodeError.withException ex
          |> Error

    let inline private text<'TResult>
      (message: string)
      ([<InlineIfLambda>] parse:
        string -> XmlElement -> Result<'TResult, DecodeError>)
      (el: XmlElement)
      : Result<'TResult, DecodeError> =
      if el.IsNil then
        Error(Impl.nilError el)
      else
        parse (Impl.textOf el) el

    let string: Decoder<string> =
      getter
        "Expecting a string."
        (fun el ->
          match el.GetString() with
          | null ->
            raise
            <| InvalidOperationException("Expecting a string but got no text.")
          | value -> value
        )

    let boolean: Decoder<bool> =
      text
        "Expecting a boolean."
        (fun raw el ->
          match raw.Trim() with
          | "true"
          | "1" -> Ok true
          | "false"
          | "0" -> Ok false
          | trimmed ->
            match Boolean.TryParse(trimmed) with
            | true, value -> Ok value
            | _ -> decFail el "Expecting a boolean."
        )

    let char: Decoder<char> =
      text
        "Expecting a char."
        (fun raw el ->
          if raw.Length = 1 then
            Ok raw[0]
          else
            DecodeError.ofError<char>(
              el,
              $"Expecting a char but got a string of size: %i{raw.Length}"
            )
            |> Error
        )

    let guid: Decoder<Guid> =
      getter "Expecting a guid." (fun el -> el.GetGuid())

    let unit: Decoder<unit> =
      fun (el: XmlElement) ->
        if el.IsNil then
          Ok()
        elif
          String.IsNullOrWhiteSpace(Impl.textOf el) && not(Impl.hasChildren el)
        then
          Ok()
        else
          decFail el "Expecting unit (xsi:nil or empty content)."

    let byte: Decoder<byte> =
      getter "Expecting a byte." (fun el -> el.GetByte())

    let int: Decoder<int> = getter "Expecting an int." (fun el -> el.GetInt32())

    let int64: Decoder<int64> =
      getter "Expecting an int64." (fun el -> el.GetInt64())

    let float: Decoder<float> =
      getter "Expecting a float." (fun el -> el.GetDouble())

    let single: Decoder<single> =
      getter "Expecting a single." (fun el -> el.GetSingle())

    let int16: Decoder<int16> =
      getter "Expecting an int16." (fun el -> el.GetInt16())

    let uint16: Decoder<uint16> =
      getter "Expecting a uint16." (fun el -> el.GetUInt16())

    let uint32: Decoder<uint32> =
      getter "Expecting a uint32." (fun el -> el.GetUInt32())

    let uint64: Decoder<uint64> =
      getter "Expecting a uint64." (fun el -> el.GetUInt64())

    let sbyte: Decoder<sbyte> =
      getter "Expecting a sbyte." (fun el -> el.GetSByte())

    let decimal: Decoder<decimal> =
      getter "Expecting a decimal." (fun el -> el.GetDecimal())

    let dateTime: Decoder<DateTime> =
      getter "Expecting a dateTime." (fun el -> el.GetDateTime())

    let dateTimeOffset: Decoder<DateTimeOffset> =
      getter "Expecting a dateTimeOffset." (fun el -> el.GetDateTimeOffset())

    let timeSpan: Decoder<TimeSpan> =
      text
        "Expecting a timeSpan."
        (fun raw el ->
          match
            TimeSpan.TryParse(raw.Trim(), CultureInfo.InvariantCulture)
          with
          | true, value -> Ok value
          | _ -> decFail el "Unable to get a TimeSpan from the current value."
        )

    let dateTimeExact (format: string) : Decoder<DateTime> =
      text
        "Expecting a dateTime."
        (fun raw el ->
          match
            DateTime.TryParseExact(
              raw.Trim(),
              format,
              CultureInfo.InvariantCulture,
              DateTimeStyles.None
            )
          with
          | true, value -> Ok value
          | _ ->
            decFail
              el
              $"Unable to get a DateTime from the current value using format '{format}'."
        )

    let dateTimeOffsetExact (format: string) : Decoder<DateTimeOffset> =
      text
        "Expecting a dateTimeOffset."
        (fun raw el ->
          match
            DateTimeOffset.TryParseExact(
              raw.Trim(),
              format,
              CultureInfo.InvariantCulture,
              DateTimeStyles.None
            )
          with
          | true, value -> Ok value
          | _ ->
            decFail
              el
              $"Unable to get a DateTimeOffset from the current value using format '{format}'."
        )

    let timeSpanExact (format: string) : Decoder<TimeSpan> =
      text
        "Expecting a timeSpan."
        (fun raw el ->
          match
            TimeSpan.TryParseExact(
              raw.Trim(),
              format,
              CultureInfo.InvariantCulture
            )
          with
          | true, value -> Ok value
          | _ ->
            decFail
              el
              $"Unable to get a TimeSpan from the current value using format '{format}'."
        )

    let dateTimeExactWith
      (format: string)
      (provider: IFormatProvider)
      (style: DateTimeStyles)
      : Decoder<DateTime> =
      text
        "Expecting a dateTime."
        (fun raw el ->
          match
            DateTime.TryParseExact(raw.Trim(), format, provider, style)
          with
          | true, value -> Ok value
          | _ ->
            decFail
              el
              $"Unable to get a DateTime from the current value using format '{format}'."
        )

    let dateTimeOffsetExactWith
      (format: string)
      (provider: IFormatProvider)
      (style: DateTimeStyles)
      : Decoder<DateTimeOffset> =
      text
        "Expecting a dateTimeOffset."
        (fun raw el ->
          match
            DateTimeOffset.TryParseExact(raw.Trim(), format, provider, style)
          with
          | true, value -> Ok value
          | _ ->
            decFail
              el
              $"Unable to get a DateTimeOffset from the current value using format '{format}'."
        )

    let timeSpanExactWith
      (format: string)
      (provider: IFormatProvider)
      (style: TimeSpanStyles)
      : Decoder<TimeSpan> =
      text
        "Expecting a timeSpan."
        (fun raw el ->
          match
            TimeSpan.TryParseExact(raw.Trim(), format, provider, style)
          with
          | true, value -> Ok value
          | _ ->
            decFail
              el
              $"Unable to get a TimeSpan from the current value using format '{format}'."
        )

    let map<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<Map<string, 'TValue>> =
      fun el -> Decode.map (fun _ el -> decoder el) el

    let dict<'TValue>
      (decoder: Decoder<'TValue>)
      : Decoder<System.Collections.Generic.Dictionary<string, 'TValue>> =
      fun el -> Decode.dict (fun _ el -> decoder el) el

    [<Class>]
    type Element =
      static member inline get(name: string, decoder: Decoder<'TResult>) =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            match decoder child with
            | Ok value -> Ok value
            | Error error -> Error(DecodeError.withProperty name error)
          else
            Error(
              DecodeError.ofError<'TResult>(
                el,
                $"Missing child element '{name}'."
              )
              |> DecodeError.withProperty name
            )

      static member inline get
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            match decoder child with
            | Ok value -> Ok value
            | Error errors ->
              errors |> List.map(DecodeError.withProperty name) |> Error
          else
            Error(
              [
                DecodeError.ofError<'TResult>(
                  el,
                  $"Missing child element '{name}'."
                )
                |> DecodeError.withProperty name
              ]
            )

      static member inline get
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            match decoder child with
            | Ok value -> Ok value
            | Error error -> Error(DecodeError.withProperty name error)
          | None ->
            Error(
              DecodeError.ofError<'TResult>(
                el,
                $"Missing child element '{name}' in namespace '{namespaceUri}'."
              )
              |> DecodeError.withProperty name
            )

      static member inline get
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            match decoder child with
            | Ok value -> Ok value
            | Error errors ->
              errors |> List.map(DecodeError.withProperty name) |> Error
          | None ->
            Error(
              [
                DecodeError.ofError<'TResult>(
                  el,
                  $"Missing child element '{name}' in namespace '{namespaceUri}'."
                )
                |> DecodeError.withProperty name
              ]
            )

      static member inline private required
        (name: string)
        ([<InlineIfLambda>] run: XmlElement -> Result<'TResult, DecodeError>)
        =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            if child.IsNil then
              Error(
                DecodeError.ofError<'TResult>(
                  child,
                  "Expecting a value but got xsi:nil."
                )
                |> DecodeError.withProperty name
              )
            else
              match run child with
              | Ok value -> Ok value
              | Error error -> Error(DecodeError.withProperty name error)
          else
            Error(
              DecodeError.ofError<'TResult>(
                el,
                $"Missing child element '{name}'."
              )
              |> DecodeError.withProperty name
            )

      static member inline private requiredNS
        (namespaceUri: string)
        (name: string)
        ([<InlineIfLambda>] run: XmlElement -> Result<'TResult, DecodeError>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            if child.IsNil then
              Error(
                DecodeError.ofError<'TResult>(
                  child,
                  "Expecting a value but got xsi:nil."
                )
                |> DecodeError.withProperty name
              )
            else
              match run child with
              | Ok value -> Ok value
              | Error error -> Error(DecodeError.withProperty name error)
          | None ->
            Error(
              DecodeError.ofError<'TResult>(
                el,
                $"Missing child element '{name}' in namespace '{namespaceUri}'."
              )
              |> DecodeError.withProperty name
            )

      static member inline private requiredColNS
        (namespaceUri: string)
        (name: string)
        ([<InlineIfLambda>] run:
          XmlElement -> Result<'TResult, DecodeError list>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            if child.IsNil then
              Error(
                [
                  DecodeError.ofError<'TResult>(
                    child,
                    "Expecting a value but got xsi:nil."
                  )
                  |> DecodeError.withProperty name
                ]
              )
            else
              match run child with
              | Ok value -> Ok value
              | Error errors ->
                errors |> List.map(DecodeError.withProperty name) |> Error
          | None ->
            Error(
              [
                DecodeError.ofError<'TResult>(
                  el,
                  $"Missing child element '{name}' in namespace '{namespaceUri}'."
                )
                |> DecodeError.withProperty name
              ]
            )

      static member inline private requiredCol
        (name: string)
        ([<InlineIfLambda>] run:
          XmlElement -> Result<'TResult, DecodeError list>)
        =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            if child.IsNil then
              Error(
                [
                  DecodeError.ofError<'TResult>(
                    child,
                    "Expecting a value but got xsi:nil."
                  )
                  |> DecodeError.withProperty name
                ]
              )
            else
              match run child with
              | Ok value -> Ok value
              | Error errors ->
                errors |> List.map(DecodeError.withProperty name) |> Error
          else
            Error(
              [
                DecodeError.ofError<'TResult>(
                  el,
                  $"Missing child element '{name}'."
                )
                |> DecodeError.withProperty name
              ]
            )

      static member inline seq(name: string, decoder: Decoder<'TResult>) =
        Element.required name (Decode.sequence(fun _ -> decoder))

      static member inline seq
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.requiredCol name (Decode.sequenceCol(fun _ -> decoder))

      static member inline list(name: string, decoder: Decoder<'TResult>) =
        Element.required name (Decode.list(fun _ -> decoder))

      static member inline list
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.requiredCol name (Decode.listCol(fun _ -> decoder))

      static member inline array(name: string, decoder: Decoder<'TResult>) =
        Element.required name (Decode.array(fun _ -> decoder))

      static member inline array
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.requiredCol name (Decode.arrayCol(fun _ -> decoder))

      static member inline map(name: string, decoder: Decoder<'TValue>) =
        Element.required name (Decode.map(fun _ -> decoder))

      static member inline map
        (name: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        =
        Element.requiredCol name (Decode.mapCol decoder)

      static member inline dict(name: string, decoder: Decoder<'TValue>) =
        Element.required name (Decode.dict(fun _ -> decoder))

      static member inline dict
        (name: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        =
        Element.requiredCol name (Decode.dictCol decoder)

      static member inline seq
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.requiredNS namespaceUri name (Decode.sequence(fun _ -> decoder))

      static member inline seq
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.requiredColNS
          namespaceUri
          name
          (Decode.sequenceCol(fun _ -> decoder))

      static member inline list
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.requiredNS namespaceUri name (Decode.list(fun _ -> decoder))

      static member inline list
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.requiredColNS
          namespaceUri
          name
          (Decode.listCol(fun _ -> decoder))

      static member inline array
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.requiredNS namespaceUri name (Decode.array(fun _ -> decoder))

      static member inline array
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.requiredColNS
          namespaceUri
          name
          (Decode.arrayCol(fun _ -> decoder))

      static member inline map
        (namespaceUri: string, name: string, decoder: Decoder<'TValue>)
        =
        Element.requiredNS namespaceUri name (Decode.map(fun _ -> decoder))

      static member inline map
        (
          namespaceUri: string,
          name: string,
          decoder: IndexedMapCollectErrorsDecoder<'TValue>
        ) =
        Element.requiredColNS namespaceUri name (Decode.mapCol decoder)

      static member inline dict
        (namespaceUri: string, name: string, decoder: Decoder<'TValue>)
        =
        Element.requiredNS namespaceUri name (Decode.dict(fun _ -> decoder))

      static member inline dict
        (
          namespaceUri: string,
          name: string,
          decoder: IndexedMapCollectErrorsDecoder<'TValue>
        ) =
        Element.requiredColNS namespaceUri name (Decode.dictCol decoder)

    [<Class>]
    type Attribute =
      static member inline get(name: string, decoder: Decoder<'TResult>) =
        fun (el: XmlElement) ->
          let mutable attr = XmlElement()

          if el.TryGetAttribute(name, &attr) then
            match decoder attr with
            | Ok value -> Ok value
            | Error error -> Error(DecodeError.withAttribute name error)
          else
            Error(
              DecodeError.ofError<'TResult>(el, $"Missing attribute '{name}'.")
              |> DecodeError.withAttribute name
            )

      static member inline get
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetAttributeNS namespaceUri name el with
          | Some attr ->
            match decoder attr with
            | Ok value -> Ok value
            | Error error -> Error(DecodeError.withAttribute name error)
          | None ->
            Error(
              DecodeError.ofError<'TResult>(
                el,
                $"Missing attribute '{name}' in namespace '{namespaceUri}'."
              )
              |> DecodeError.withAttribute name
            )

      static member inline get
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        fun (el: XmlElement) ->
          match Impl.tryGetAttributeNS namespaceUri name el with
          | Some attr ->
            match decoder attr with
            | Ok value -> Ok value
            | Error errors ->
              errors |> List.map(DecodeError.withAttribute name) |> Error
          | None ->
            Error(
              [
                DecodeError.ofError<'TResult>(
                  el,
                  $"Missing attribute '{name}' in namespace '{namespaceUri}'."
                )
                |> DecodeError.withAttribute name
              ]
            )

      static member inline get
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        fun (el: XmlElement) ->
          let mutable attr = XmlElement()

          if el.TryGetAttribute(name, &attr) then
            match decoder attr with
            | Ok value -> Ok value
            | Error errors ->
              errors |> List.map(DecodeError.withAttribute name) |> Error
          else
            Error(
              [
                DecodeError.ofError<'TResult>(
                  el,
                  $"Missing attribute '{name}'."
                )
                |> DecodeError.withAttribute name
              ]
            )

  module VOptional =
    let inline private lift
      (decoder: Decoder<'TResult>)
      : Decoder<'TResult voption> =
      fun (el: XmlElement) ->
        if el.IsNil || el.ValueKind = XmlValueKind.Undefined then
          Ok ValueNone
        else
          decoder el |> Result.map ValueSome

    let string = lift Required.string
    let boolean = lift Required.boolean
    let char = lift Required.char
    let guid = lift Required.guid
    let unit = lift Required.unit
    let byte = lift Required.byte
    let int = lift Required.int
    let int64 = lift Required.int64
    let float = lift Required.float
    let single = lift Required.single
    let int16 = lift Required.int16
    let uint16 = lift Required.uint16
    let uint32 = lift Required.uint32
    let uint64 = lift Required.uint64
    let sbyte = lift Required.sbyte
    let decimal = lift Required.decimal
    let dateTime = lift Required.dateTime
    let dateTimeOffset = lift Required.dateTimeOffset
    let timeSpan = lift Required.timeSpan
    let dateTimeExact format = lift(Required.dateTimeExact format)

    let dateTimeOffsetExact format =
      lift(Required.dateTimeOffsetExact format)

    let timeSpanExact format = lift(Required.timeSpanExact format)

    let dateTimeExactWith format provider style =
      lift(Required.dateTimeExactWith format provider style)

    let dateTimeOffsetExactWith format provider style =
      lift(Required.dateTimeOffsetExactWith format provider style)

    let timeSpanExactWith format provider style =
      lift(Required.timeSpanExactWith format provider style)

    let map<'TValue> (decoder: Decoder<'TValue>) = lift(Required.map decoder)

    let dict<'TValue> (decoder: Decoder<'TValue>) = lift(Required.dict decoder)

    [<Class>]
    type Element =
      static member inline private optional
        (name: string)
        ([<InlineIfLambda>] run: XmlElement -> Result<'TResult, DecodeError>)
        =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            if child.IsNil then
              Ok ValueNone
            else
              match run child with
              | Ok value -> Ok(ValueSome value)
              | Error error -> Error(DecodeError.withProperty name error)
          else
            Ok ValueNone

      static member inline private optionalCol
        (name: string)
        ([<InlineIfLambda>] run:
          XmlElement -> Result<'TResult, DecodeError list>)
        =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            if child.IsNil then
              Ok ValueNone
            else
              match run child with
              | Ok value -> Ok(ValueSome value)
              | Error errors ->
                errors |> List.map(DecodeError.withProperty name) |> Error
          else
            Ok ValueNone

      static member inline private optionalNS
        (namespaceUri: string)
        (name: string)
        ([<InlineIfLambda>] run: XmlElement -> Result<'TResult, DecodeError>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            if child.IsNil then
              Ok ValueNone
            else
              match run child with
              | Ok value -> Ok(ValueSome value)
              | Error error -> Error(DecodeError.withProperty name error)
          | None -> Ok ValueNone

      static member inline private optionalColNS
        (namespaceUri: string)
        (name: string)
        ([<InlineIfLambda>] run:
          XmlElement -> Result<'TResult, DecodeError list>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            if child.IsNil then
              Ok ValueNone
            else
              match run child with
              | Ok value -> Ok(ValueSome value)
              | Error errors ->
                errors |> List.map(DecodeError.withProperty name) |> Error
          | None -> Ok ValueNone

      static member inline get
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name decoder

      static member inline get
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS namespaceUri name decoder

      static member inline get(name: string, decoder: Decoder<'TResult>) =
        Element.optional name decoder

      static member inline get
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name decoder

      static member inline seq(name: string, decoder: Decoder<'TResult>) =
        Element.optional name (Decode.sequence(fun _ -> decoder))

      static member inline seq
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name (Decode.sequenceCol(fun _ -> decoder))

      static member inline list(name: string, decoder: Decoder<'TResult>) =
        Element.optional name (Decode.list(fun _ -> decoder))

      static member inline list
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name (Decode.listCol(fun _ -> decoder))

      static member inline array(name: string, decoder: Decoder<'TResult>) =
        Element.optional name (Decode.array(fun _ -> decoder))

      static member inline array
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name (Decode.arrayCol(fun _ -> decoder))

      static member inline map(name: string, decoder: Decoder<'TValue>) =
        Element.optional name (Decode.map(fun _ -> decoder))

      static member inline map
        (name: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        =
        Element.optionalCol name (Decode.mapCol decoder)

      static member inline dict(name: string, decoder: Decoder<'TValue>) =
        Element.optional name (Decode.dict(fun _ -> decoder))

      static member inline dict
        (name: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        =
        Element.optionalCol name (Decode.dictCol decoder)

      static member inline seq
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name (Decode.sequence(fun _ -> decoder))

      static member inline seq
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS
          namespaceUri
          name
          (Decode.sequenceCol(fun _ -> decoder))

      static member inline list
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name (Decode.list(fun _ -> decoder))

      static member inline list
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS
          namespaceUri
          name
          (Decode.listCol(fun _ -> decoder))

      static member inline array
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name (Decode.array(fun _ -> decoder))

      static member inline array
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS
          namespaceUri
          name
          (Decode.arrayCol(fun _ -> decoder))

      static member inline map
        (namespaceUri: string, name: string, decoder: Decoder<'TValue>)
        =
        Element.optionalNS namespaceUri name (Decode.map(fun _ -> decoder))

      static member inline map
        (
          namespaceUri: string,
          name: string,
          decoder: IndexedMapCollectErrorsDecoder<'TValue>
        ) =
        Element.optionalColNS namespaceUri name (Decode.mapCol decoder)

      static member inline dict
        (namespaceUri: string, name: string, decoder: Decoder<'TValue>)
        =
        Element.optionalNS namespaceUri name (Decode.dict(fun _ -> decoder))

      static member inline dict
        (
          namespaceUri: string,
          name: string,
          decoder: IndexedMapCollectErrorsDecoder<'TValue>
        ) =
        Element.optionalColNS namespaceUri name (Decode.dictCol decoder)

    [<Class>]
    type Attribute =
      static member inline get
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetAttributeNS namespaceUri name el with
          | Some attr ->
            match decoder attr with
            | Ok value -> Ok(ValueSome value)
            | Error error -> Error(DecodeError.withAttribute name error)
          | None -> Ok ValueNone

      static member inline get
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        fun (el: XmlElement) ->
          match Impl.tryGetAttributeNS namespaceUri name el with
          | Some attr ->
            match decoder attr with
            | Ok value -> Ok(ValueSome value)
            | Error errors ->
              errors |> List.map(DecodeError.withAttribute name) |> Error
          | None -> Ok ValueNone

      static member inline get(name: string, decoder: Decoder<'TResult>) =
        fun (el: XmlElement) ->
          let mutable attr = XmlElement()

          if el.TryGetAttribute(name, &attr) then
            if attr.IsNil then
              Ok ValueNone
            else
              match decoder attr with
              | Ok value -> Ok(ValueSome value)
              | Error error -> Error(DecodeError.withAttribute name error)
          else
            Ok ValueNone

      static member inline get
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        fun (el: XmlElement) ->
          let mutable attr = XmlElement()

          if el.TryGetAttribute(name, &attr) then
            if attr.IsNil then
              Ok ValueNone
            else
              match decoder attr with
              | Ok value -> Ok(ValueSome value)
              | Error errors ->
                errors |> List.map(DecodeError.withAttribute name) |> Error
          else
            Ok ValueNone

  module Optional =
    let inline private lift
      (decoder: Decoder<'TResult>)
      : Decoder<'TResult option> =
      fun (el: XmlElement) ->
        if el.IsNil || el.ValueKind = XmlValueKind.Undefined then
          Ok None
        else
          decoder el |> Result.map Some

    let string = lift Required.string
    let boolean = lift Required.boolean
    let char = lift Required.char
    let guid = lift Required.guid
    let unit = lift Required.unit
    let byte = lift Required.byte
    let int = lift Required.int
    let int64 = lift Required.int64
    let float = lift Required.float
    let single = lift Required.single
    let int16 = lift Required.int16
    let uint16 = lift Required.uint16
    let uint32 = lift Required.uint32
    let uint64 = lift Required.uint64
    let sbyte = lift Required.sbyte
    let decimal = lift Required.decimal
    let dateTime = lift Required.dateTime
    let dateTimeOffset = lift Required.dateTimeOffset
    let timeSpan = lift Required.timeSpan
    let dateTimeExact format = lift(Required.dateTimeExact format)

    let dateTimeOffsetExact format =
      lift(Required.dateTimeOffsetExact format)

    let timeSpanExact format = lift(Required.timeSpanExact format)

    let dateTimeExactWith format provider style =
      lift(Required.dateTimeExactWith format provider style)

    let dateTimeOffsetExactWith format provider style =
      lift(Required.dateTimeOffsetExactWith format provider style)

    let timeSpanExactWith format provider style =
      lift(Required.timeSpanExactWith format provider style)

    let map<'TValue> (decoder: Decoder<'TValue>) = lift(Required.map decoder)

    let dict<'TValue> (decoder: Decoder<'TValue>) = lift(Required.dict decoder)

    [<Class>]
    type Element =
      static member inline private optional
        (name: string)
        ([<InlineIfLambda>] run: XmlElement -> Result<'TResult, DecodeError>)
        =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            if child.IsNil then
              Ok None
            else
              match run child with
              | Ok value -> Ok(Some value)
              | Error error -> Error(DecodeError.withProperty name error)
          else
            Ok None

      static member inline private optionalCol
        (name: string)
        ([<InlineIfLambda>] run:
          XmlElement -> Result<'TResult, DecodeError list>)
        =
        fun (el: XmlElement) ->
          let mutable child = XmlElement()

          if el.TryGetChild(name, &child) then
            if child.IsNil then
              Ok None
            else
              match run child with
              | Ok value -> Ok(Some value)
              | Error errors ->
                errors |> List.map(DecodeError.withProperty name) |> Error
          else
            Ok None

      static member inline private optionalNS
        (namespaceUri: string)
        (name: string)
        ([<InlineIfLambda>] run: XmlElement -> Result<'TResult, DecodeError>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            if child.IsNil then
              Ok None
            else
              match run child with
              | Ok value -> Ok(Some value)
              | Error error -> Error(DecodeError.withProperty name error)
          | None -> Ok None

      static member inline private optionalColNS
        (namespaceUri: string)
        (name: string)
        ([<InlineIfLambda>] run:
          XmlElement -> Result<'TResult, DecodeError list>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetChildNS namespaceUri name el with
          | Some child ->
            if child.IsNil then
              Ok None
            else
              match run child with
              | Ok value -> Ok(Some value)
              | Error errors ->
                errors |> List.map(DecodeError.withProperty name) |> Error
          | None -> Ok None

      static member inline get
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name decoder

      static member inline get
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS namespaceUri name decoder

      static member inline seq
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name (Decode.sequence(fun _ -> decoder))

      static member inline seq
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS
          namespaceUri
          name
          (Decode.sequenceCol(fun _ -> decoder))

      static member inline list
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name (Decode.list(fun _ -> decoder))

      static member inline list
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS
          namespaceUri
          name
          (Decode.listCol(fun _ -> decoder))

      static member inline array
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        Element.optionalNS namespaceUri name (Decode.array(fun _ -> decoder))

      static member inline array
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        Element.optionalColNS
          namespaceUri
          name
          (Decode.arrayCol(fun _ -> decoder))

      static member inline map
        (namespaceUri: string, name: string, decoder: Decoder<'TValue>)
        =
        Element.optionalNS namespaceUri name (Decode.map(fun _ -> decoder))

      static member inline map
        (
          namespaceUri: string,
          name: string,
          decoder: IndexedMapCollectErrorsDecoder<'TValue>
        ) =
        Element.optionalColNS namespaceUri name (Decode.mapCol decoder)

      static member inline dict
        (namespaceUri: string, name: string, decoder: Decoder<'TValue>)
        =
        Element.optionalNS namespaceUri name (Decode.dict(fun _ -> decoder))

      static member inline dict
        (
          namespaceUri: string,
          name: string,
          decoder: IndexedMapCollectErrorsDecoder<'TValue>
        ) =
        Element.optionalColNS namespaceUri name (Decode.dictCol decoder)

      static member inline get(name: string, decoder: Decoder<'TResult>) =
        Element.optional name decoder

      static member inline get
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name decoder

      static member inline seq(name: string, decoder: Decoder<'TResult>) =
        Element.optional name (Decode.sequence(fun _ -> decoder))

      static member inline seq
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name (Decode.sequenceCol(fun _ -> decoder))

      static member inline list(name: string, decoder: Decoder<'TResult>) =
        Element.optional name (Decode.list(fun _ -> decoder))

      static member inline list
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name (Decode.listCol(fun _ -> decoder))

      static member inline array(name: string, decoder: Decoder<'TResult>) =
        Element.optional name (Decode.array(fun _ -> decoder))

      static member inline array
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        Element.optionalCol name (Decode.arrayCol(fun _ -> decoder))

      static member inline map(name: string, decoder: Decoder<'TValue>) =
        Element.optional name (Decode.map(fun _ -> decoder))

      static member inline map
        (name: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        =
        Element.optionalCol name (Decode.mapCol decoder)

      static member inline dict(name: string, decoder: Decoder<'TValue>) =
        Element.optional name (Decode.dict(fun _ -> decoder))

      static member inline dict
        (name: string, decoder: IndexedMapCollectErrorsDecoder<'TValue>)
        =
        Element.optionalCol name (Decode.dictCol decoder)

    [<Class>]
    type Attribute =
      static member inline get
        (namespaceUri: string, name: string, decoder: Decoder<'TResult>)
        =
        fun (el: XmlElement) ->
          match Impl.tryGetAttributeNS namespaceUri name el with
          | Some attr ->
            match decoder attr with
            | Ok value -> Ok(Some value)
            | Error error -> Error(DecodeError.withAttribute name error)
          | None -> Ok None

      static member inline get
        (
          namespaceUri: string,
          name: string,
          decoder: CollectErrorsDecoder<'TResult>
        ) =
        fun (el: XmlElement) ->
          match Impl.tryGetAttributeNS namespaceUri name el with
          | Some attr ->
            match decoder attr with
            | Ok value -> Ok(Some value)
            | Error errors ->
              errors |> List.map(DecodeError.withAttribute name) |> Error
          | None -> Ok None

      static member inline get(name: string, decoder: Decoder<'TResult>) =
        fun (el: XmlElement) ->
          let mutable attr = XmlElement()

          if el.TryGetAttribute(name, &attr) then
            if attr.IsNil then
              Ok None
            else
              match decoder attr with
              | Ok value -> Ok(Some value)
              | Error error -> Error(DecodeError.withAttribute name error)
          else
            Ok None

      static member inline get
        (name: string, decoder: CollectErrorsDecoder<'TResult>)
        =
        fun (el: XmlElement) ->
          let mutable attr = XmlElement()

          if el.TryGetAttribute(name, &attr) then
            if attr.IsNil then
              Ok None
            else
              match decoder attr with
              | Ok value -> Ok(Some value)
              | Error errors ->
                errors |> List.map(DecodeError.withAttribute name) |> Error
          else
            Ok None

[<AutoOpen>]
module Builders =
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

    member inline this.Zero() = this.Return()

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

  type Decoding =
    static member inline private failed<'TResult>
      (rawValue: string)
      (ex: exn)
      : DecodeError =
      {
        DecodeError.ofError<'TResult>(XmlElement(), ex.Message) with
            rawValue = rawValue
            exn = Some ex
      }

    static member inline fromString(value: string, decoder: Decoder<'TResult>) =
      try
        use doc = XmlDocument.Parse(value)
        decoder doc.RootElement
      with ex ->
        Error(Decoding.failed<'TResult> value ex)

    static member inline fromBytes
      (value: byte array, decoder: Decoder<'TResult>)
      =
      try
        use doc = XmlDocument.Parse(ReadOnlySpan<byte>(value))
        decoder doc.RootElement
      with ex ->
        Error(Decoding.failed<'TResult> (Convert.ToBase64String value) ex)

    static member inline fromStream(value: Stream, decoder: Decoder<'TResult>) = task {
      try
        use! doc = XmlDocument.ParseAsync(value)
        return decoder doc.RootElement
      with ex ->
        return Error(Decoding.failed<'TResult> "" ex)
    }

    static member inline fromElement
      (element: XmlElement, decoder: Decoder<'TResult>)
      =
      decoder element

    static member inline fromStringCol
      (value: string, decoder: CollectErrorsDecoder<'TResult>)
      =
      try
        use doc = XmlDocument.Parse(value)
        decoder doc.RootElement
      with ex ->
        Error([ Decoding.failed<'TResult> value ex ])

    static member inline fromBytesCol
      (value: byte array, decoder: CollectErrorsDecoder<'TResult>)
      =
      try
        use doc = XmlDocument.Parse(ReadOnlySpan<byte>(value))
        decoder doc.RootElement
      with ex ->
        Error([ Decoding.failed<'TResult> (Convert.ToBase64String value) ex ])

    static member inline fromStreamCol
      (value: Stream, decoder: CollectErrorsDecoder<'TResult>)
      =
      task {
        try
          use! doc = XmlDocument.ParseAsync(value)
          return decoder doc.RootElement
        with ex ->
          return Error([ Decoding.failed<'TResult> "" ex ])
      }

    static member inline auto(value: string) =
      try
        XmlSerializer.Deserialize<'TResult>(value) |> Ok
      with ex ->
        Error(Decoding.failed<'TResult> value ex)

    static member inline auto(value: byte array) =
      try
        XmlSerializer.Deserialize<'TResult>(ReadOnlySpan<byte>(value)) |> Ok
      with ex ->
        Error(Decoding.failed<'TResult> (Convert.ToBase64String value) ex)

    static member inline auto(value: Stream) = task {
      try
        let! result = XmlSerializer.DeserializeAsync<'TResult>(value)
        return Ok result
      with ex ->
        return Error(Decoding.failed<'TResult> "" ex)
    }

    static member inline autoWithOptions
      (value: string, options: XmlSerializerOptions)
      =
      try
        XmlSerializer.Deserialize<'TResult>(value, options) |> Ok
      with ex ->
        Error(Decoding.failed<'TResult> value ex)

    static member inline autoWithOptions
      (value: byte array, options: XmlSerializerOptions)
      =
      try
        XmlSerializer.Deserialize<'TResult>(ReadOnlySpan<byte>(value), options)
        |> Ok
      with ex ->
        Error(Decoding.failed<'TResult> (Convert.ToBase64String value) ex)

    static member inline autoWithOptions
      (value: Stream, options: XmlSerializerOptions)
      =
      task {
        try
          let! result = XmlSerializer.DeserializeAsync<'TResult>(value, options)
          return Ok result
        with ex ->
          return Error(Decoding.failed<'TResult> "" ex)
      }
