(**
---
title: Using with FsToolkit.ErrorHandling
category: MessagePack
categoryindex: 3
index: 4
---
*)

(**
# Using with FsToolkit.ErrorHandling

JDeck.MessagePack returns `Result` values, so the FsToolkit computation
expressions work as drop-in replacements for the built-in `decode {}` builder.
Use `result {}` for first-error decoding and `validation {}` when decoding
must collect every error.
*)

(***hide***)
#r "../../src/JDeck.MessagePack/bin/Release/net10.0/JDeck.MessagePack.dll"
#r "nuget: Nerdbank.MessagePack, 1.4.104"
#r "nuget: FsToolkit.ErrorHandling, 5.2.0"

open FsToolkit.ErrorHandling
open JDeck.MessagePack
(***show***)

let builtInDecoder =
  fun value -> decode {
    let! number = Required.int value
    return {| value = number |}
  }

let resultDecoder =
  fun value -> result {
    let! number = Required.int value
    return {| value = number |}
  }

(**
## Validations

Collect-errors decoders return `Result<'T, DecodeError list>`.
The functions with the `Col` suffix produce those decoders, and they pair
with `validation {}`.
*)

let values = Encode.sequence([ 1; 2 ], Encode.int)

let decoded =
  Decode.sequenceCol
    (fun i value ->
      Required.int value
      |> Result.mapError(fun err -> [ DecodeError.withIndex i err ]))
    values

match decoded with
| Ok numbers -> printfn $"Values: %A{numbers}"
| Error errors -> printfn $"Errors: %A{(errors |> List.map _.message)}"

(**
`sequenceCol`, `mapCol`, and `dictCol` pair with `validation {}`.
Each collect decoder returns one `DecodeError list` per value.
*)
