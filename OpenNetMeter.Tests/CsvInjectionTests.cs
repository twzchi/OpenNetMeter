using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

public class CsvInjectionTests
{
    [Theory]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]
    [InlineData("+cmd", "'+cmd")]
    [InlineData("-1", "'-1")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("\tcmd", "'\tcmd")]
    [InlineData("\rcmd", "\"'\rcmd\"")]
    [InlineData("\ncmd", "\"'\ncmd\"")]
    [InlineData("Wi-Fi", "Wi-Fi")]
    public void EscapeCsv_NeutralizesSpreadsheetFormulaPrefixes(string value, string expected)
    {
        string escaped = UsageExporter.EscapeCsv(value);

        Assert.Equal(expected, escaped);
    }
}
