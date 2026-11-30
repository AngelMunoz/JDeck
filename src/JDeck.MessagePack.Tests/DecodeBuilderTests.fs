namespace JDeck.MessagePack.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open JDeck.MessagePack
open Nerdbank.MessagePack

[<TestClass>]
type DecodeBuilderTests() =

  [<TestMethod>]
  member _.``decode can bind and return a value``() =
    let work = decode {
      let! value = Required.int(Encode.int 10)
      return value
    }

    match work with
    | Ok value -> Assert.AreEqual<int>(10, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decode can use a disposable resource``() =
    let mutable disposed = false

    let tracker =
      { new IDisposable with
          member _.Dispose() = disposed <- true
      }

    let work = decode {
      use _ = tracker
      let! value = Required.int(Encode.int 10)
      return value
    }

    match work with
    | Ok value ->
      Assert.AreEqual<int>(10, value)
      Assert.IsTrue disposed
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decode can be used within a decoder``() =
    let personDecoder value = decode {
      let! name = Required.Map.get ("name", Required.string) value
      let! age = Required.Map.get ("age", Required.int) value
      let! email = Optional.Map.get ("email", Required.string) value

      return {|
        name = name
        age = age
        email = email
      |}
    }

    let value =
      Encode.entryMap [ "name", Encode.string "Ada"; "age", Encode.int 36 ]

    match personDecoder value with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.name)
      Assert.AreEqual<int>(36, person.age)
      Assert.AreEqual<string option>(None, person.email)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decode can use and-bang in a decoder``() =
    let personDecoder value = decode {
      let! name = Required.Map.get ("name", Required.string) value
      and! age = Required.Map.get ("age", Required.int) value
      return name, age
    }

    let value =
      Encode.entryMap [ "name", Encode.string "Ada"; "age", Encode.int 36 ]

    match personDecoder value with
    | Ok("Ada", 36) -> ()
    | Ok _ -> Assert.Fail("Unexpected decoded person.")
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decode and-bang collects optional fields``() =
    let personDecoder value = decode {
      let! name = Required.Map.get ("name", Required.string) value
      and! age = Required.Map.get ("age", Required.int) value
      and! email = Optional.Map.get ("email", Required.string) value
      and! city = Optional.Map.get ("city", Required.string) value

      return {|
        name = name
        age = age
        email = email
        city = city
      |}
    }

    let value =
      Encode.entryMap [
        "name", Encode.string "Ada"
        "age", Encode.int 36
        "city", Encode.string "London"
      ]

    match personDecoder value with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.name)
      Assert.AreEqual<int>(36, person.age)
      Assert.AreEqual<string option>(None, person.email)
      Assert.AreEqual<string option>(Some "London", person.city)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decode short-circuits on the first error``() =
    let personDecoder value = decode {
      let! name = Required.Map.get ("name", Required.string) value
      and! age = Required.Map.get ("age", Required.int) value
      return name, age
    }

    let value = Encode.entryMap [ "name", Encode.string "Ada" ]

    match personDecoder value with
    | Ok _ -> Assert.Fail("Expected decoding to fail for a missing key.")
    | Error err -> Assert.AreEqual<string option>(Some "age", err.property)
