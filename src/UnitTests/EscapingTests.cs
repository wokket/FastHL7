using System.Net;
using FastHl7;

namespace UnitTests;

public class EscapingTests
{
    [InlineData("This is fine", false)]
    [InlineData(@"Obstetrician \T\ Gynaecologist", true)]
    [InlineData(@"Cost 99\T\#162;", true)]
    [Theory]
    public void TestDeEscapingRequiredDefaultDelims(string input, bool required)
    {
        // Arrange
        var delimiters =
            new Delimiters(
                "MSH|^~\\&|SendingApp|SendingFac|ReceivingApp|ReceivingFac|202310101010||ADT^A01|1234567890|P|2.3");
        // Assert
        Assert.Equal(required, input.AsSpan().RequiresUnescaping(delimiters));
    }


    [InlineData("No escaping required!", "No escaping required!")]
    [InlineData(@"Obstetrician \T\ Gynaecologist", "Obstetrician & Gynaecologist")]
    [InlineData(@"Pierre DuRho\S\ne \T\ Cie", "Pierre DuRho^ne & Cie")] // insurance company
    [InlineData(@"c:\E\temp\E\file.txt", @"c:\temp\file.txt")]
    [InlineData(@"\ZCustomSequence\ Is Ignored", @"\ZCustomSequence\ Is Ignored")] // custom application escape sequence, not replaced
    [InlineData(@"This is \H\highlighted text\N\ and this isn't", @"This is \H\highlighted text\N\ and this isn't")] // highlighted text is a consuming application problem, so we don't replace it
    [InlineData(@"10\S\9/l", "10^9/l")]
    [InlineData(@"Trailing \E\", @"Trailing \")]
    [InlineData(@"\F\ Leading", @"| Leading")]
    [InlineData(@"T\XC3A4\glich 1 Tablette oral einnehmen\E\day \H\ONLY\N\ if tests > 10\S\9/l. ", @"Täglich 1 Tablette oral einnehmen\day \H\ONLY\N\ if tests > 10^9/l. ")]
    [InlineData(@"Cost 99\T\#162;", "Cost 99¢")] // Embedded Html Encoded char
    [InlineData(@"\X09\", "\t")] //From Hl7V2 #40
    [InlineData(@"a\P\b", @"a\P\b")] // HL V2.3, no trunaction char
    [InlineData(@"A\.sp2\B", @"A\.sp2\B")]
    [InlineData(@"\C2842\ASCII", @"\C2842\ASCII")]
    [InlineData(@"a\\b", @"a\\b")] // empty sequence
    [InlineData(@"alongersequence\ofthingswithaslash", @"alongersequence\ofthingswithaslash")]
    [InlineData(@"Trailing \E", @"Trailing \E")]
    [Theory]
    public void TestDeEscapingDefaultDelims(string input, string expected)
    {
        // Arrange
        var delimiters =
            new Delimiters(
                "MSH|^~\\&|SendingApp|SendingFac|ReceivingApp|ReceivingFac|202310101010||ADT^A01|1234567890|P|2.3");

        // Act
        var result = input.AsSpan().Unescape(delimiters);
        result = WebUtility.HtmlDecode(result.ToString()); // not going to be part of this library, but demonstrating what a caller could do if they have embedded Html encoded chars
        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDeEscapingCustomTruncationCharacter()
    {
        var delimiters = new Delimiters("MSH|!@$%^|SendingApp");

        var result = @"5$P$2 cells".AsSpan().Unescape(delimiters);

        Assert.Equal("5^2 cells", result);
    }

    [Fact]
    public void TestDeEscapingMultilinesCustomDelims()
    {
        // Arrange
        var delimiters = new Delimiters("MSH|^~G&|SendingApp|SendingFac|ReceivingApp|ReceivingFac|202310101010||ADT^A01|1234567890|P|2.3");

        // Act
        var result = "MultiG.brGLine".AsSpan().Unescape(delimiters);

        // Assert
        Assert.Equal($"Multi{Environment.NewLine}Line", result);
    }

    [InlineData("C3A4", "ä")]
    [InlineData("C3A5", "å")]
    [InlineData("A2", "¢")]
    [InlineData("00A2", "¢")]
    [InlineData("E6AF8F", "每")]
    [Theory]
    public void TestHexDecode(string input, string expected)
    {
        var actual = EscapeSequenceExtensions.DecodeHexString(input);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TestIssue57()
    {
        var msg =
            """
            MSH|^~\&|LAB|H|EHR|H|20261210||ORU^R01|1|P|2.5.1
            OBX|1|ST|X||a\P\b
            OBX|2|FT|X||A\.sp2\B
            OBX|3|ST|X||a\\b
            OBX|4|ST|X||\C2842\ASCII
            """;
        var m = new Message(msg);

        var obx15 = m.Query("OBX(1).5").Unescape(m.Delimiters).ToString();
        Assert.Equal("""a\P\b""", obx15);

        var obx25 = m.Query("OBX(2).5").Unescape(m.Delimiters).ToString();
        Assert.Equal("A\\.sp2\\B", obx25);

        var obx35 = m.Query("OBX(3).5").Unescape(m.Delimiters).ToString();
        Assert.Equal("""a\\b""", obx35); // empty sequence left alone

        var obx45 = m.Query("OBX(4).5").Unescape(m.Delimiters).ToString();
        Assert.Equal("""\C2842\ASCII""", obx45); //we don't handle C and M sequences, just leave it alone
    }

    [Fact]
    public void EnsureTruncationCharOnlyReplacedIfProvided()
    {
        var msg =
            """
            MSH|^~\&|LAB|H|EHR|H|20261210||ORU^R01|1|P|2.5.1
            OBX|1|ST|X||a\P\b
            OBX|2|FT|X||A\.sp2\B
            OBX|3|ST|X||a\\b
            OBX|4|ST|X||\C2842\ASCII
            """;
        var m = new Message(msg);

        var obx15 = m.Query("OBX(1).5").Unescape(m.Delimiters).ToString();
        Assert.Equal("""a\P\b""", obx15);


        msg = // newer HL7 version, includes # in MSH2
            """
            MSH|^~\&#|LAB|H|EHR|H|20261210||ORU^R01|1|P|2.8.1
            OBX|1|ST|X||a\P\b
            OBX|2|FT|X||A\.sp2\B
            OBX|3|ST|X||a\\b
            OBX|4|ST|X||\C2842\ASCII
            """;
        m = new Message(msg);

        obx15 = m.Query("OBX(1).5").Unescape(m.Delimiters).ToString();
        Assert.Equal("""a#b""", obx15);
    }
}