namespace JDeck.Xml.Tests

open System
open Microsoft.VisualStudio.TestTools.UnitTesting

open CloudNimble.Text.Xml
open JDeck.Xml

[<TestClass>]
type DecodeBuilderTests() =

  [<TestMethod>]
  member _.``decode can use bind and return a result``() =
    let work = decode {
      use doc = XmlDocument.Parse("""<v><i>10</i></v>""")
      let el = doc.RootElement
      let! value = Required.Element.get ("i", Required.int) el
      return value
    }

    match work with
    | Ok value -> Assert.AreEqual<int>(10, value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decode can be used within a decoder``() =
    let personDecoder element = decode {
      let! name = element |> Required.Element.get("name", Required.string)
      let! age = element |> Required.Element.get("age", Required.int)
      let! email = Optional.Element.get ("email", Required.string) element

      return {|
        name = name
        age = age
        email = email
      |}
    }

    match
      Decoding.fromString(
        """<person><name>Ada</name><age>36</age></person>""",
        personDecoder
      )
    with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.name)
      Assert.AreEqual<int>(36, person.age)
      Assert.AreEqual<string option>(None, person.email)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``decode can use and-bang bindings``() =
    let personDecoder element = decode {
      let! name = Required.Element.get ("name", Required.string) element
      and! age = Required.Element.get ("age", Required.int) element
      and! email = Optional.Element.get ("email", Required.string) element
      and! city = Optional.Element.get ("city", Required.string) element
      and! street = Optional.Element.get ("street", Required.string) element

      return {|
        name = name
        age = age
        email = email
        city = city
        street = street
      |}
    }

    match
      Decoding.fromString(
        """<person><name>Ada</name><age>36</age><street>123 Main St</street></person>""",
        personDecoder
      )
    with
    | Ok person ->
      Assert.AreEqual<string>("Ada", person.name)
      Assert.AreEqual<int>(36, person.age)
      Assert.AreEqual<string option>(None, person.email)
      Assert.AreEqual<string option>(None, person.city)
      Assert.AreEqual<string>("123 Main St", person.street.Value)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes with the decode builder``() =
    use doc = XmlDocument.Parse("""<person name="Ada"><age>36</age></person>""")
    let root = doc.RootElement

    let result = decode {
      let! name = Required.Attribute.get ("name", Required.string) root
      let! age = Required.Element.get ("age", Required.int) root
      return (name, age)
    }

    match result with
    | Ok(name, age) ->
      Assert.AreEqual<string>("Ada", name)
      Assert.AreEqual<int>(36, age)
    | Error err -> Assert.Fail(err.message)

  [<TestMethod>]
  member _.``JDeck.Xml decodes with and-bang bindings``() =
    use doc =
      XmlDocument.Parse(
        """<person name="Ada"><age>36</age><city>Paris</city></person>"""
      )

    let root = doc.RootElement

    let result = decode {
      let! name = Required.Attribute.get ("name", Required.string) root
      and! age = Required.Element.get ("age", Required.int) root
      and! city = Required.Element.get ("city", Required.string) root
      return (name, age, city)
    }

    match result with
    | Ok("Ada", 36, "Paris") -> ()
    | Ok _ -> Assert.Fail("Expecting (Ada, 36, Paris).")
    | Error err -> Assert.Fail(err.message)
