(**
---
title: Using with FsToolkit.ErrorHandling
category: XML
categoryindex: 2
index: 4
---
*)

(**
# Using with FsToolkit.ErrorHandling

JDeck.Xml returns `Result` values, so the FsToolkit computation expressions
work as drop-in replacements for the built-in `decode {}` builder.
Use `result {}` for first-error decoding and `validation {}` when decoding
must collect every error.
*)

(***hide***)
#r "../../src/JDeck.Xml/bin/Release/net10.0/JDeck.Xml.dll"
#r "nuget: XmlEssentials, 1.0.0"
#r "nuget: FsToolkit.ErrorHandling, 5.2.0"

open CloudNimble.Text.Xml
open FsToolkit.ErrorHandling
open JDeck.Xml
(***show***)

let builtInDecoder =
  fun el -> decode {
    let! value = Required.int el
    return {| value = value |}
  }

let resultDecoder =
  fun el -> result {
    let! value = Required.int el
    return {| value = value |}
  }

(**
## Validations

Collect-errors decoders return `Result<'T, DecodeError list>`.
The functions with the `Col` suffix produce those decoders, and they pair
with `validation {}`.
*)

let collectResult =
  Decoding.fromStringCol(
    "<items><i>1</i><i>x</i><i>y</i></items>",
    Decode.sequenceCol(fun _ el ->
      Required.int el |> Result.mapError List.singleton
    )
  )

match collectResult with
| Ok values -> printfn $"Values: %A{values}"
| Error errors -> printfn $"Errors: %A{(errors |> List.map _.message)}"

(**
The XML example collects two errors, one per bad child element.
Single-error decoding would stop at the first bad child.
*)
