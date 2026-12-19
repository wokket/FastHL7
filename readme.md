# Fast HL7 Library

[![CI Build](https://github.com/wokket/FastHL7/actions/workflows/ci.yml/badge.svg)](https://github.com/wokket/FastHL7/actions/workflows/ci.yml) [![NuGet version (FastHl7)](https://img.shields.io/nuget/v/FastHl7.svg?style=flat-square)](https://www.nuget.org/packages/FastHl7/) [![OpenSSF Scorecard](https://api.scorecard.dev/projects/github.com/wokket/FastHL7/badge)](https://scorecard.dev/viewer/?uri=github.com/wokket/FastHL7)

There are (at least) two other .Net HL7 libraries that are well known in the community:
- [NHapi](https://github.com/nHapiNET/nHapi) is ridiculously fully featured, use it and love it if you want strongly typed spec compliant messages.
- [HL7-V2](https://github.com/Efferent-Health/HL7-V2) has a nice design ethos and is much lighter than NHapi, but has many years of legacy code and forked history, _interesting_ coding standards and `netstandard2.0` back compat to worry about.  As a previous contributor to this library you may see similarities :)

These are both fantastic libraries, with different trade-offs, and I've used both successfully in production in the past.

This library aims for the simplicity of HL7-V2, while being strictly modern .Net, and as lean as we can make it!  It is not intended to be the one HL7 library to rule them all!

It is currently focused on _reading_ messages, not building/writing them, and it makes no attempt to validate messages against the spec.

It aims provides a set of tools for your toolkit, rather than being a fully integrated all-in-one framework, and rewards sparse access
to the message structure.  If you need _every single field_ in the message, one of the other libraries may be a better fit, or maybe not.
 
## How fast is it?

There's a set of benchmarks in the [Benchmarks](./src/Benchmarks) directory, but the TL;DR is that it's _very_ fast, and _very_ low allocation:

To parse a fully featured message and query some data: 
```
| Method           | Mean         | Ratio  | Allocated | Alloc Ratio |
|----------------- |-------------:|-------:|----------:|------------:|
| FastHl7          |     569.0 ns |   1.00 |         - |          NA |
| Hl7V2            |  25,230.7 ns |  44.34 |   93200 B |          NA |
| NHapi_Parser     | 158,556.5 ns | 278.65 |  516763 B |          NA |
```

As noted over there it's difficult to do a truly apples-apples comparisons of some features, but if you think a benchmark is unfair/misleading then 
please submit a PR to make it better!

## Conformance

It's easy to be fast if you can be wrong.  FastHL7 has been [tested for conformance with the spec by @FrostByrne](https://frostbyrne.github.io/hl7v2-conformance/) with very good results compared to other libraries.

## Installation and Getting Started

Pretty simple:
- Add a reference to the [FastHl7 Nuget package](https://www.nuget.org/packages/FastHl7/)
- Create a message from a string (or other `ReadOnlySpan<char>`:
  - ```csharp
    using FastHl7;
    var message = new Message(hl7MessageString);
    ```
    
- Query segments, fields etc:
  - ```csharp
      var patientFirstName = message.Query("PID.5.2");
      ```

- There are helpers for date time conversions/de-escaping special chars:
  - ```csharp
      var dobText = message.Query("PID.7");
      var dobAsDate = dobText.AsDate();
     ```
  - ```csharp
    var noteText = message.Query("NTE.3");
    var unescapedNote = noteText.Unescape();
    ```

# Samples
There's an example of a high-performance MLLP listener (server) in the [samples](./src/samples/) directory.

# Things to do (in no particular order)

- [x] Create a message
- [x] Support for Components (`^`)
- [x] and Sub-Components (`&`)
- [x] Support for Repeating fields (`~`)
- [ ] [Support for `ADD` segments](https://www.hl7.eu/HL7v2x/v24/std24/ch02.htm#Heading374) (I've never seen these in the wild)

- Querying
  - [x] Allow fetch of segments by index
  - [x] Allow fetch of segments by name/ordinal (`message.GetSegment("PID")`)
    - [x] Allow fetch of segments by name/ordinal with index (`message.GetSegment("PID(2)")`) for repeating segments
    - [x] Allow fetch of segments by name/ordinal with index and field (`message.QueryValue("PID(2).4")`?)  We don't know whether to return a Field, Segment, Component etc, so just the `ReadOnlySpan<char>` ?....
  - [x] Allow fetch of fields by index (`pid.GetField(4)`)
  - [x] Query by path (`message.Query("NK1(2).4.1")` or similar)


- Samples: 
  - [x] MLLP listener that actually consumes and processes messages to prove out API 
- [x] Low-alloc DateTime conversion helpers

- [ ] Support MEL.ILogger for places we swallow exceptions etc??
- [x] [Nuget library](https://www.nuget.org/packages/FastHl7))
 
- [x] Escape sequences for delimiter chars (https://docs.intersystems.com/latest/csp/docbook/DocBook.UI.Page.cls?KEY=EHL72_escape_sequences)
  - [x] Hex char support via Hex Encoding (0xA2) (https://web.archive.org/web/20160422163547/https://corepointhealth.com/resource-center/hl7-resources/hl7-escape-sequences)
  - [ ] Unicode char support via Html Encoding (`&#162;`) (https://hl7.org.au/archive/hl7v2wg/1278287.html#Appendix1ParsingHL7v2(Informative)-8Unicodecharacters) 
    - (Leaving for the caller for now, just use `WebUtility.HtmlDecode`)

- [ ] Support for efficiently _building_ messages (maybe)
