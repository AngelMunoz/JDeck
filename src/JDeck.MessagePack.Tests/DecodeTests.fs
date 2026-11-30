namespace JDeck.MessagePack.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open JDeck.MessagePack
open Nerdbank.MessagePack

[<TestClass>]
type DecodeTests() =

  [<TestMethod>]
  member _.``Decode sequence decodes sequences``() =
    let value = Encode.sequence([ 1; 2; 3 ], Encode.int)

    match Decode.sequence (fun _ item -> Required.int item) value with
    | Ok decoded ->
      Assert.AreEqual<int list>([ 1; 2; 3 ], decoded |> List.ofSeq)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode sequence decodes sequences with Nil values``() =
    let value =
      Encode.array [| Encode.int 1; MessagePackValue.Nil; Encode.int 3 |]

    match Decode.sequence (fun _ item -> Optional.int item) value with
    | Ok decoded ->
      Assert.AreEqual<int option list>(
        [ Some 1; None; Some 3 ],
        decoded |> List.ofSeq
      )
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode sequence fails for a non-array value``() =
    match
      Decode.sequence (fun _ item -> Required.int item) (Encode.string "nope")
    with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a string value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Array'"))

  [<TestMethod>]
  member _.``Decode list decodes lists``() =
    let value = Encode.sequence([ 1; 2; 3 ], Encode.int)

    match Decode.list (fun _ item -> Required.int item) value with
    | Ok decoded -> Assert.AreEqual<int list>([ 1; 2; 3 ], decoded)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode list records the failing index``() =
    let value = Encode.array [| Encode.int 1; Encode.string "x"; Encode.int 3 |]

    match Decode.list (fun _ item -> Required.int item) value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a mixed array.")
    | Error err -> Assert.AreEqual<int option>(Some 1, err.index)

  [<TestMethod>]
  member _.``Decode array decodes arrays``() =
    let value = Encode.sequence([ 1; 2; 3; 4; 5 ], Encode.int)

    match Decode.array (fun _ item -> Required.int item) value with
    | Ok decoded ->
      Assert.AreEqual<int>(5, decoded.Length)
      Assert.AreEqual<int>(1, decoded.[0])
      Assert.AreEqual<int>(5, decoded.[4])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode map decodes a simple map``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.int 2 ]

    match Decode.map (fun _ item -> Required.int item) value with
    | Ok decoded ->
      Assert.AreEqual<Map<string, int>>(Map.ofList [ "a", 1; "b", 2 ], decoded)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode map decodes nested maps``() =
    let value =
      Encode.entryMap [ "one", Encode.entryMap [ "a", Encode.string "x" ] ]

    let decoder key entry =
      (Decode.map(fun _ item -> Required.string item)) entry

    match Decode.map decoder value with
    | Ok decoded -> Assert.AreEqual<string>("x", decoded.["one"].["a"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode map fails on a wrong value type``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.string "oops" ]

    match Decode.map (fun _ item -> Required.int item) value with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("Integer"))
      Assert.AreEqual<string option>(Some "b", err.property)

  [<TestMethod>]
  member _.``Decode map decodes empty maps``() =
    match
      Decode.map (fun _ item -> Required.string item) (Encode.entryMap [])
    with
    | Ok decoded -> Assert.AreEqual<int>(0, decoded.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode dict decodes dictionaries``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.int 2 ]

    match Decode.dict (fun _ item -> Required.int item) value with
    | Ok decoded ->
      Assert.AreEqual<int>(2, decoded.Count)
      Assert.AreEqual<int>(1, decoded.["a"])
      Assert.AreEqual<int>(2, decoded.["b"])
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode dict fails on a wrong value type``() =
    let value = Encode.entryMap [ "a", Encode.int 1; "b", Encode.string "oops" ]

    match Decode.dict (fun _ item -> Required.int item) value with
    | Ok _ -> Assert.Fail("Expected error but got success.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("Integer"))
      Assert.AreEqual<string option>(Some "b", err.property)

  [<TestMethod>]
  member _.``Decode dict decodes empty dictionaries``() =
    match
      Decode.dict (fun _ item -> Required.string item) (Encode.entryMap [])
    with
    | Ok decoded -> Assert.AreEqual<int>(0, decoded.Count)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Decode sequenceCol collects an error``() =
    let mixed = Encode.array [| Encode.int 1; Encode.string "x"; Encode.int 3 |]

    match
      Decode.sequenceCol
        (fun _ item -> Required.int item |> Result.mapError List.singleton)
        mixed
    with
    | Ok _ -> Assert.Fail("Expected collected errors for a mixed array.")
    | Error errs -> Assert.AreEqual<int>(1, errs.Length)

  [<TestMethod>]
  member _.``Decode sequenceCol collects multiple errors``() =
    let mixed = Encode.array [| Encode.string "x"; Encode.string "y" |]

    match
      Decode.sequenceCol
        (fun _ item -> Required.int item |> Result.mapError List.singleton)
        mixed
    with
    | Ok _ -> Assert.Fail("Expected collected errors for a mixed array.")
    | Error errs -> Assert.AreEqual<int>(2, errs.Length)

  [<TestMethod>]
  member _.``Decode mapCol collects an error``() =
    let badMap = Encode.entryMap [ "a", Encode.int 1; "b", Encode.string "x" ]

    match
      Decode.mapCol
        (fun _ item -> Required.int item |> Result.mapError List.singleton)
        badMap
    with
    | Ok _ -> Assert.Fail("Expected collected errors for a mixed map.")
    | Error errs -> Assert.AreEqual<int>(1, errs.Length)

  [<TestMethod>]
  member _.``Decode dictCol collects an error``() =
    let badMap = Encode.entryMap [ "a", Encode.int 1; "b", Encode.string "x" ]

    match
      Decode.dictCol
        (fun _ item -> Required.int item |> Result.mapError List.singleton)
        badMap
    with
    | Ok _ -> Assert.Fail("Expected collected errors for a mixed map.")
    | Error errs -> Assert.AreEqual<int>(1, errs.Length)

  [<TestMethod>]
  member _.``oneOf decodes with the first matching decoder``() =
    let decoder =
      Decode.oneOf [
        fun value -> Required.int value |> Result.map(fun n -> $"int:{n}")
        fun value -> Required.string value |> Result.map(fun s -> $"string:{s}")
      ]

    match decoder(Encode.int 4) with
    | Ok decoded -> Assert.AreEqual<string>("int:4", decoded)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``oneOf falls back to a later decoder``() =
    let decoder =
      Decode.oneOf [
        fun value -> Required.int value |> Result.map(fun n -> $"int:{n}")
        fun value -> Required.string value |> Result.map(fun s -> $"string:{s}")
      ]

    match decoder(Encode.string "hi") with
    | Ok decoded -> Assert.AreEqual<string>("string:hi", decoded)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``oneOf returns an error when every decoder fails``() =
    let decoder =
      Decode.oneOf [
        fun value -> Required.int value |> Result.map(fun n -> $"int:{n}")
        fun value -> Required.string value |> Result.map(fun s -> $"string:{s}")
      ]

    match decoder(Encode.boolean true) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a boolean value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Boolean"))

  [<TestMethod>]
  member _.``collectOneOf collects every decoder error``() =
    match
      Decode.collectOneOf
        [
          fun value -> Required.int value
          fun value -> Required.boolean value |> Result.map(fun _ -> 0)
        ]
        (Encode.string "nope")
    with
    | Ok _ -> Assert.Fail("Expected collected errors.")
    | Error errs -> Assert.AreEqual<int>(2, errs.Length)

  [<TestMethod>]
  member _.``decodeAt decodes an array with multiple types``() =
    let decoder value = decode {
      let! number = Decode.decodeAt Required.int 0 value
      let! text = Decode.decodeAt Required.string 1 value
      let! flag = Decode.decodeAt Required.boolean 2 value
      return number, text, flag
    }

    let value =
      Encode.array [|
        Encode.int 1
        Encode.string "string"
        Encode.boolean true
      |]

    match decoder value with
    | Ok(number, text, flag) ->
      Assert.AreEqual<int>(1, number)
      Assert.AreEqual<string>("string", text)
      Assert.IsTrue flag
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decodeAt returns Error for a non-array value``() =
    // decodeAt never throws: a non-array parent becomes an Error.
    let decoder value = decode {
      let! number = Decode.decodeAt Required.int 0 value
      return number
    }

    match decoder(Encode.entryMap [ "age", Encode.int 42 ]) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a map value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Array'"))

  [<TestMethod>]
  member _.``decodeAt records the missing index``() =
    let decoder value = decode {
      let! number = Decode.decodeAt Required.int 3 value
      return number
    }

    match decoder(Encode.sequence([ 1 ], Encode.int)) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a missing index.")
    | Error err -> Assert.AreEqual<int option>(Some 3, err.index)

  [<TestMethod>]
  member _.``decodeAtKey extracts a value by key``() =
    let decoder value = decode {
      let! age = Decode.decodeAtKey Required.int "age" value
      return age
    }

    let value = Encode.entryMap [ "age", Encode.int 42 ]

    match decoder value with
    | Ok age -> Assert.AreEqual<int>(42, age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decodeAtKey returns Error for a missing key``() =
    // MessagePack rule: a missing key is an Error with the key as
    // property. The JSON decoder instead throws KeyNotFoundException.
    let decoder value = decode {
      let! missing = Decode.decodeAtKey Required.int "missing" value
      return missing
    }

    let value = Encode.entryMap [ "age", Encode.int 42 ]

    match decoder value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a missing key.")
    | Error err ->
      Assert.IsTrue(err.message.Contains("Property 'missing' not found"))
      Assert.AreEqual<string option>(Some "missing", err.property)

  [<TestMethod>]
  member _.``decodeAtKey returns Error for a non-map value``() =
    let decoder value = decode {
      let! age = Decode.decodeAtKey Required.int "age" value
      return age
    }

    match decoder(Encode.array [| Encode.int 42 |]) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for an array value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Map'"))

  [<TestMethod>]
  member _.``tryDecodeAt returns Some for a present index``() =
    let decoder value = decode {
      let! age = Decode.tryDecodeAt Required.int 0 value
      return age
    }

    match decoder(Encode.sequence([ 42 ], Encode.int)) with
    | Ok(Some age) -> Assert.AreEqual<int>(42, age)
    | Ok None -> Assert.Fail("Expected Some for a present index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAt returns None for a missing index``() =
    let decoder value = decode {
      let! age = Decode.tryDecodeAt Required.int 5 value
      return age
    }

    match decoder(Encode.sequence([ 42 ], Encode.int)) with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing index.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAt returns None for a Nil value``() =
    let decoder value = decode {
      let! age = Decode.tryDecodeAt Required.int 0 value
      return age
    }

    match decoder MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAt returns Error for a non-array value``() =
    let decoder value = decode {
      let! age = Decode.tryDecodeAt Required.int 0 value
      return age
    }

    match decoder(Encode.entryMap [ "age", Encode.int 42 ]) with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a map value.")
    | Error err -> Assert.IsTrue(err.message.Contains("Expected 'Array'"))

  [<TestMethod>]
  member _.``tryDecodeAtKey returns Some for a present key``() =
    let decoder value = decode {
      let! age = Decode.tryDecodeAtKey Required.int "age" value
      return age
    }

    let value = Encode.entryMap [ "age", Encode.int 42 ]

    match decoder value with
    | Ok(Some age) -> Assert.AreEqual<int>(42, age)
    | Ok None -> Assert.Fail("Expected Some for a present key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAtKey returns None for a missing key``() =
    // MessagePack rule: a missing key is Ok None. The JSON
    // tryDecodeAtKey instead returns Error "Key missing not found".
    let decoder value = decode {
      let! missing = Decode.tryDecodeAtKey Required.int "missing" value
      return missing
    }

    let value = Encode.entryMap [ "age", Encode.int 42 ]

    match decoder value with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a missing key.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAtKey returns None for a Nil value``() =
    let decoder value = decode {
      let! age = Decode.tryDecodeAtKey Required.int "age" value
      return age
    }

    match decoder MessagePackValue.Nil with
    | Ok None -> ()
    | Ok(Some _) -> Assert.Fail("Expected None for a Nil value.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``tryDecodeAtKey returns Error for a wrong value type``() =
    let decoder value = decode {
      let! age = Decode.tryDecodeAtKey Required.int "age" value
      return age
    }

    let value = Encode.entryMap [ "age", Encode.string "old" ]

    match decoder value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a string entry.")
    | Error err -> Assert.IsTrue(err.message.Contains("Integer"))

  [<TestMethod>]
  member _.``Decode errors record the value kind``() =
    match Required.int(Encode.string "nope") with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a string value.")
    | Error err ->
      Assert.AreEqual<MessagePackValueKind>(
        MessagePackValueKind.String,
        err.kind
      )

      Assert.AreEqual<MessagePackValue>(Encode.string "nope", err.value)

  [<TestMethod>]
  member _.``Decode errors record the missing property``() =
    let value = Encode.entryMap [ "name", Encode.string "Ada" ]

    match Required.Map.get ("age", Required.int) value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a missing key.")
    | Error err ->
      Assert.AreEqual<string option>(Some "age", err.property)
      Assert.IsTrue(err.message.Contains("Property 'age' not found"))

  [<TestMethod>]
  member _.``Decode errors record the missing index``() =
    match
      Required.Array.at (3, Required.int) (Encode.sequence([ 1 ], Encode.int))
    with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a missing index.")
    | Error err ->
      Assert.AreEqual<int option>(Some 3, err.index)
      Assert.IsTrue(err.message.Contains("Index 3 not found"))

  [<TestMethod>]
  member _.``fromBytes reports serializer failures as Nil errors``() =
    match Decoding.fromBytes([| 0xC1uy |], Required.int) with
    | Ok _ -> Assert.Fail("Expected garbage bytes to fail.")
    | Error err ->
      Assert.AreEqual<MessagePackValue>(MessagePackValue.Nil, err.value)

  [<TestMethod>]
  member _.``fromBytesCol collects errors from bytes``() =
    let mixed = Encode.array [| Encode.int 1; Encode.string "x" |]

    match
      Decoding.fromBytesCol(
        toBytes mixed,
        Decode.sequenceCol(fun _ item ->
          Required.int item |> Result.mapError List.singleton
        )
      )
    with
    | Ok _ -> Assert.Fail("Expected collected errors.")
    | Error errs -> Assert.AreEqual<int>(1, errs.Length)

type DocCustomer = {
  CustomerName: string
  Email: string option
}

type DocLine = {
  Sku: string
  Qty: int
  Price: decimal
}

type DocOrder = {
  Id: Guid
  Customer: DocCustomer
  Lines: DocLine array
  Note: string option
  Placed: DateTimeOffset
}

module DocOrderCodec =
  let customerDecoder: Decoder<DocCustomer> =
    fun value -> decode {
      let! name = Required.Map.get ("CustomerName", Required.string) value
      and! email = Optional.Map.get ("Email", Required.string) value
      return { CustomerName = name; Email = email }
    }

  let lineDecoder: Decoder<DocLine> =
    fun value -> decode {
      let! sku = Required.Map.get ("Sku", Required.string) value
      and! qty = Required.Map.get ("Qty", Required.int) value
      and! price = Required.Map.get ("Price", Required.decimal) value
      return { Sku = sku; Qty = qty; Price = price }
    }

  let orderDecoder: Decoder<DocOrder> =
    fun value -> decode {
      let! id = Required.Map.get ("Id", Required.guid) value
      and! customer = Required.Map.get ("Customer", customerDecoder) value
      and! lines = Required.Map.array ("Lines", lineDecoder) value
      and! note = Optional.Map.get ("Note", Required.string) value
      and! placed = Required.Map.get ("Placed", Required.dateTimeOffset) value

      return {
        Id = id
        Customer = customer
        Lines = lines
        Note = note
        Placed = placed
      }
    }

  let lineEncoder: Encoder<DocLine> =
    fun line ->
      Encode.entryMap [
        "Sku", Encode.string line.Sku
        "Qty", Encode.int line.Qty
        "Price", Encode.decimal line.Price
      ]

  let customerEncoder: Encoder<DocCustomer> =
    fun customer ->
      Encode.entryMap [
        "CustomerName", Encode.string customer.CustomerName
        "Email",
        match customer.Email with
        | Some email -> Encode.string email
        | None -> Encode.nil()
      ]

  let orderEncoder: Encoder<DocOrder> =
    fun order ->
      Encode.entryMap [
        "Id", Encode.guid order.Id
        "Customer", customerEncoder order.Customer
        "Lines", Encode.sequence(order.Lines, lineEncoder)
        "Note",
        match order.Note with
        | Some note -> Encode.string note
        | None -> Encode.nil()
        "Placed", Encode.dateTimeOffset order.Placed
      ]

  let sample: DocOrder = {
    Id = Guid("3f2504e0-4f89-11d3-9a0c-0305e82c3301")
    Customer = {
      CustomerName = "Ada"
      Email = Some "ada@x.io"
    }
    Lines = [|
      {
        Sku = "KB-1"
        Qty = 2
        Price = 49.90m
      }
      {
        Sku = "MS-2"
        Qty = 1
        Price = 29.90m
      }
    |]
    Note = None
    Placed = DateTimeOffset(2026, 6, 26, 3, 20, 11, TimeSpan.FromHours 2)
  }

[<TestClass>]
type FullDocumentTests() =

  [<TestMethod>]
  member _.``Full document decodes from a MessagePackValue``() =
    match
      Decoding.fromValue(
        DocOrderCodec.orderEncoder DocOrderCodec.sample,
        DocOrderCodec.orderDecoder
      )
    with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Full document decodes from bytes``() =
    let bytes = toBytes(DocOrderCodec.orderEncoder DocOrderCodec.sample)

    match Decoding.fromBytes(bytes, DocOrderCodec.orderDecoder) with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Full document decodes from memory and sequence``() =
    let bytes = toBytes(DocOrderCodec.orderEncoder DocOrderCodec.sample)

    match
      Decoding.fromMemory(
        System.ReadOnlyMemory(bytes),
        DocOrderCodec.orderDecoder
      )
    with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

    match
      Decoding.fromSequence(
        System.Buffers.ReadOnlySequence(bytes),
        DocOrderCodec.orderDecoder
      )
    with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Full document decodes from a stream``() =
    let bytes = toBytes(DocOrderCodec.orderEncoder DocOrderCodec.sample)
    use stream = new System.IO.MemoryStream(bytes)

    match Decoding.fromStream(stream, DocOrderCodec.orderDecoder) with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``Full document fromValueCol and fromStreamCol decode``() =
    let decoder value =
      DocOrderCodec.orderDecoder value |> Result.mapError List.singleton

    match
      Decoding.fromValueCol(
        DocOrderCodec.orderEncoder DocOrderCodec.sample,
        decoder
      )
    with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error errs -> Assert.Fail(errs[0].message)

    let bytes = toBytes(DocOrderCodec.orderEncoder DocOrderCodec.sample)
    use stream = new System.IO.MemoryStream(bytes)

    match Decoding.fromStreamCol(stream, decoder) with
    | Ok order -> Assert.AreEqual<DocOrder>(DocOrderCodec.sample, order)
    | Error errs -> Assert.Fail(errs[0].message)
